# Design

## Context

- **Source:** Implementations and specs on `origin/finalproject-SVL` (C08 profile entity, C09 enrichment pipeline, C27/C28 review UI patterns).
- **Target:** `master` — single EC2 prod container today; no `ai-service` in repo yet.
- **Constraint:** Existing sales, inventory, auth, and deploy path must keep working when `AiGateway:Enabled` is `false`.

### Boundary (unchanged from SVL)

```text
.NET (jpv-api)  = persist Product, ProductAiProfile, review decisions, auth
jpv-ai          = extract only; never SQL to public
```

```mermaid
sequenceDiagram
  participant Admin
  participant API as jpv-api
  participant AI as jpv-ai
  participant LLM as xAI Grok

  Admin->>API: POST /api/ai/catalog/enrich-batch
  API->>AI: POST /v1/enrich/products (JWT)
  loop Each product (semaphore)
    AI->>AI: size regex (rule)
    AI->>LLM: LiteLLM acompletion temp=0 schema
    LLM-->>AI: EnrichmentExtraction JSON
    AI->>AI: vocab + confidence
  end
  AI-->>API: ProposedProfile[]
  API->>API: hybrid review route + upsert profile
  Admin->>API: profile review queue / approve
```

## Goals / Non-Goals

**Goals**

- Ship enrich-batch + profile review + minimal `jpv-ai` on prod with phased enablement.
- Use **`CATALOGENRICHMENT_LLM_MODEL=xai/grok-4.7`** and **`CATALOGENRICHMENT_LLM_API_KEY`**.
- Docker network **`jpv-net`**, containers **`jpv-api`** + **`jpv-ai`** (no published port on AI).
- Dev: `backend/docker-compose.yml` gains `jpv-ai` service; local API via `dotnet run` or optional API container.

**Non-Goals**

- Schema `ai`, pgvector, `AddIndexFeed`, agent/assist/retrieval routes in prod configuration.
- Family grouping UI/API.
- Renaming Python package `jbg_ai` (only container/image name `jpv-ai`).

## Decisions

### 1 · Port source, not merge

**Decision:** Cherry-pick / copy bounded directories from SVL with explicit file list in tasks; reconcile with `master` Program.cs manually (do **not** copy SVL `AddIndexFeed` / `AddAgentAssist`).

**Why:** 432 commits divergence; `master` has 11 unique commits; merge risk > controlled port.

### 2 · Environment naming

| SVL | This change |
|-----|-------------|
| `JPV_RAG_LLM_API_KEY` | `CATALOGENRICHMENT_LLM_API_KEY` |
| `JPV_RAG_LLM_MODEL` | `CATALOGENRICHMENT_LLM_MODEL` |
| `JPV_RAG_LLM_CONCURRENCY` | `CATALOGENRICHMENT_LLM_CONCURRENCY` |
| `JPV_RAG_LLM_BASE_URL` | `CATALOGENRICHMENT_LLM_BASE_URL` |

Pydantic fields: `catalog_enrichment_llm_*`. **No** fallback to old `JPV_RAG_*` in new code.

Assist/agent modules **not registered** in minimal `create_app` / router list for slice B (or left unreachable).

### 3 · LLM invocation (Grok)

**Decision:** Keep `LiteLlmEnrichClient` pattern:

- `model`: `xai/grok-4.7` (configurable).
- `temperature`: `0` (fixed).
- `response_format`: Pydantic `EnrichmentExtraction`.
- `num_retries`: `0` on LiteLLM; app-level 429/5xx backoff unchanged.
- **Do not** set high `reasoning_effort` for enrichment.
- Optional `max_tokens` ~512 if spike shows bloated completions.

**Risk:** Grok must support JSON schema via LiteLLM; validate in integration tests + small prod smoke before full enable.

### 4 · Feature flag and startup

**Decision:** `AiGateway:Enabled=false` → no `IAiGatewayClient` registration, no startup validation of `BaseUrl`/`JwtSecret`. API starts as today.

Enrich endpoints return **503** or **501 with clear message** when gateway disabled (prefer explicit configuration error).

**Alternative rejected:** Always register gateway — would break prod without AI SSM params.

### 5 · Database

**Decision:** Single migration adding `ProductAiProfile` (+ enums) in `public` only. No Alembic/pgvector bootstrap.

### 6 · Production topology

```text
Internet → nginx:443 → jpv-api:8080 (published)
                jpv-api ──http://jpv-ai:8000──► jpv-ai (internal only)
```

**SSM (see tasks):** shared secret `AiGateway__JwtSecret` = `JWT_SECRET` on `jpv-ai`.

**Deploy script:** If `AiGateway__Enabled` ≠ `true`, run **legacy** single-container path only.

**Critical ops note:** Terraform `user_data` uses `lifecycle.ignore_changes` on `user_data`; updating `jpv-deploy.sh` requires **SSM patch on live EC2** or documented runbook.

### 7 · ECR and CI

**Decision:** New repository `jpv-ai` (Terraform resource). Workflow builds both images with **same tag** (`sha-*`). GitHub OIDC policy extended to push `jpv-ai`.

**Alternative rejected:** Bundle Python inside `jpv-backend` image — violates separation and complicates .NET release cycle.

### 8 · Frontend scope

Port:

- `pages/admin/profile-review.tsx` (+ tests, hooks, services, types).
- Catalog admin enrich actions (from SVL `catalog.tsx` deltas or dedicated controls).

Do **not** port `family-review.tsx`.

### 9 · nginx / timeouts

Enrich-batch may run up to **120s**; nginx `proxy_read_timeout` already 120s on location `/`. Document that only admin enrich path needs this; no change required if unchanged.

## Trade-offs

| Option | Pros | Cons |
|--------|------|------|
| Full SVL merge | One-shot completeness | High conflict, IndexFeed startup risk |
| .NET calls xAI directly | One container | Lose validated Python pipeline + vocab |
| Minimal ai-service | Clear boundary, STUB_MODE CI | Second image to operate |
| `Enabled=false` first deploy | Zero user impact | Two-step prod rollout |

## Risks and mitigations

| Risk | Mitigation |
|------|------------|
| API won't start (SVL-style IndexFeed validation) | Do not port `AddIndexFeed` |
| jpv-deploy not updated on EC2 | Runbook + SSM script update before enabling AI |
| Grok schema failures | STUB_MODE CI; spike batch; optional `enable_json_schema_validation` |
| EC2 memory | `t3.small` if OOM; `mem_limit` on `jpv-ai` (~512m) |
| Secret drift JWT .NET ↔ AI | Single SSM parameter read twice in deploy script |

## Validation strategy

- Backend: unit tests for review policy, gateway client, enrich-batch; integration tests with stub AI or TestServer fake.
- AI: `tests/enrichment/*` green with `STUB_MODE=true` in CI.
- Frontend: Vitest on profile-review; optional Playwright admin flow.
- Prod phases: `Enabled=false` → deploy `jpv-ai` stub → `STUB_MODE` smoke → Grok key → `Enabled=true`.