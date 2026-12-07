# Proposal

## Why

The global product catalog on `master` stores only merchant text (SKU, name, description, price, collection). Operators and admins cannot filter or review structured jewelry attributes (piece type, materials, size, tags) derived from that text. The catalog enrichment work already exists on branch `finalproject-SVL` but is not integrated with current `master` features (gift cards, inventory transfers, batch adjustments). A **minimal, manual port** delivers admin-driven enrichment and human review **without** pulling the full AI/RAG stack or risking production regressions.

## What Changes

- Port a **slice B** from `finalproject-SVL`: structured catalog enrichment, `ProductAiProfile` persistence, hybrid review routing, admin UI for batch enrich and profile review.
- Add **`ai-service`** (Python) as container **`jpv-ai`**, reachable only on Docker network `jpv-net`; .NET remains the public API (`jpv-api`).
- Add **`AiGateway`** in .NET with **`AiGateway:Enabled`** feature flag defaulting safe for production roll-out.
- Rename enrichment LLM configuration from `JPV_RAG_LLM_*` to **`CATALOGENRICHMENT_LLM_*`** in the AI service (catalog enrichment is not RAG).
- Primary extraction model: **`xai/grok-4.7`** via LiteLLM, temperature **0**, structured schema output.
- Extend production deploy: second ECR repo, SSM parameters, multi-container `jpv-deploy.sh` (with legacy single-container path when gateway disabled).
- **No** PostgreSQL schema `ai`, **no** index feeds (`AddIndexFeed`), **no** semantic search, **no** sales agent, **no** family-review / `ProductFamily` automation.

## Capabilities

### New Capabilities

- `catalog-enrichment-pipeline`: Real extraction in `jpv-ai` (`POST /v1/enrich/products`), closed vocabularies, size regex, confidence by evidence, `CATALOGENRICHMENT_LLM_*` settings.
- `product-ai-profile`: Entity, migration, enrich-batch API, hybrid review policy, source hash idempotency.
- `ai-gateway-client`: Typed HttpClient, JWT to `jpv-ai`, enrich timeout/circuit breaker, `Enabled` gate.
- `ai-service-runtime-minimal`: FastAPI enrich + health + auth; no DB requirement for enrich; `STUB_MODE` for CI.
- `catalog-profile-review`: Admin UI for review queue, approve/reject/bulk approve; catalog admin actions to trigger enrich.

### Modified Capabilities

- `product-management`: Admin catalog surfaces enrichment entry points; product APIs may expose review status where needed for list/review UX.
- `frontend`: New admin routes and services for profile review; extend catalog page.
- `backend`: Program registration limited to gateway + profile services (not index feed or agent assist).

## Impact

| Area | Impact |
|------|--------|
| **RDS (`public` only)** | New table(s) for `ProductAiProfile`; no `ai` schema or pgvector. |
| **Backend** | New controllers/services, migration, configuration section `AiGateway`. |
| **Frontend** | Admin pages, types, services, tests (Vitest/Playwright as appropriate). |
| **New tree `ai-service/`** | Port enrichment package from SVL with env rename; slim runtime for slice B. |
| **Terraform** | New ECR repo `jpv-ai`; optional new SSM parameters; possible EC2 instance size bump; **no** inbound SG change. |
| **GitHub Actions** | Build/push `jpv-ai` image; deploy script passes both image URIs/tags. |
| **EC2 ops** | Update `/usr/local/bin/jpv-deploy.sh` on live instance (user_data has `ignore_changes`). |
| **SSM** | `AiGateway__*`, `CATALOGENRICHMENT_LLM_*`, `AI__STUB_MODE`, optional `Ecr__AiRepository`. |
| **Cost** | xAI API usage on admin enrich batches only (not operator sales path). |

## Out of Scope

- Merge of entire `finalproject-SVL` branch.
- `family-review`, family suggestions, orphan detection.
- Index feeds, embeddings index, retrieval, assist, sales agent panel.
- Operator-facing semantic search or recommendations.
- Automatic enrichment on product save (batch + explicit admin action only in v1).

## Decisions (from exploration)

| Decision | Choice |
|----------|--------|
| Integration strategy | Manual port + feature flag, not big-bang merge |
| UI in v1 | Enrich + **profile review** (no family UI) |
| Container name | **`jpv-ai`** (pairing with `jpv-api`) |
| LLM env prefix | **`CATALOGENRICHMENT_LLM_*`** |
| Model | `xai/grok-4.7` |

## Optional improvements (deferred)

| Item | Trade-off |
|------|-----------|
| Backward-compat alias `JPV_RAG_LLM_*` for one release | Easier SVL copy-paste; rejected to keep naming clear |
| Separate GitHub workflow only for `jpv-ai` | Simpler ownership; rejected for synchronized tags with API |
| Async enrich job queue | Better for huge catalogs; rejected for v1 (batch ≤50 synchronous) |