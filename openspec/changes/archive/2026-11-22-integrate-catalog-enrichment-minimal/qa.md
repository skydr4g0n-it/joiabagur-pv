# QA — integrate-catalog-enrichment-minimal

## Grok catalog enrichment spike (task 8.1)

**Date:** 2026-11-18  
**Environment:** Local dev (`jpv-api` on `http://localhost:5056`, `jpv-ai` on `http://localhost:8001`)  
**Model:** `xai/grok-4.7` via LiteLLM (`STUB_MODE=false`)

### Configuration (gitignored)

- `backend/src/JoiabagurPV.API/appsettings.Development.json` — `AiGateway:Enabled=true`, `BaseUrl=http://localhost:8001`, shared `JwtSecret`
- `backend/docker-compose.override.yml` — `jpv-ai` env: `CATALOGENRICHMENT_LLM_*`, `STUB_MODE=false`
- DB: `joiabagur_pv` on `localhost:5433`

### Batch

- **Products:** 20 ring SKUs from catalog page 1 (IDs in enrich request payload used for spike)
- **Endpoint:** `POST /api/ai/catalog/enrich-batch`, `reviewMode: Routed`, `force: false`
- **Duration:** ~104 s wall clock for the HTTP call

### Results

| Metric | Value |
|--------|------:|
| Requested | 20 |
| Enriched | 20 |
| Failed | 0 |
| Skipped (unchanged / concurrent) | 0 |
| **Parse / persist success rate** | **100%** (20/20 returned `reviewStatus` and profile rows) |

All enriched profiles routed to **Pending** with expected sensitive fields in `fieldsPendingReview` (piece_type, materials, tags; stone_type where names imply a stone).

### Task 8.2

No schema or LiteLLM JSON validation failures observed; no code change required for this spike.

## Automated checks (tasks 10.1 / enrichment scope)

Use this section for regression before `/opsx-sync` and `/opsx-archive`. Task **10.1** requires the **full** suites ([results](#full-suite-task-101)); the **scoped** commands below are a fast enrichment-focused subset.

### Prerequisites

| Service | Command | Notes |
|---------|---------|--------|
| PostgreSQL | `docker compose up -d` from `backend/` | Integration tests use the test factory; Grok spike needs `joiabagur_pv` on port **5433** per dev config |
| `jpv-ai` (stub) | `docker compose up -d jpv-ai` | Optional for manual smoke; not required for `dotnet test` (fake gateway) |
| Local API | — | **Stop** `dotnet run` on port **5056** before `dotnet test`, or the build fails with DLL file-lock (`JoiabagurPV.API`) |

### Backend (.NET)

From repo root:

```bash
dotnet test backend/src/JoiabagurPV.Tests/JoiabagurPV.Tests.csproj \
  --filter "FullyQualifiedName~AiCatalog|FullyQualifiedName~AiGateway|FullyQualifiedName~ProductAiProfile|FullyQualifiedName~ProfileReview|FullyQualifiedName~ExposesAiProfileReviewStatus" \
  --verbosity minimal
```

**Expected:** ~97 tests, 0 failed (~45 s after build). Use `--no-build` only if the test project was built recently and the API is not locking output DLLs.

**Includes:** `AiCatalogControllerTests`, `ProfileReviewControllerTests`, `ProductAiProfileSchemaTests`, `AiGatewayEnrichTests`, `AiGatewayRegistrationTests`, `ProductAiProfileServiceTests`, `ProfileReviewPolicyTests`, catalog list badge test on `ProductsControllerTests`.

### Frontend (Vitest)

```bash
cd frontend
npx vitest run \
  src/pages/products/__tests__/catalog-enrich.test.tsx \
  src/pages/admin/__tests__/profile-review.test.tsx \
  src/routing/__tests__/profile-review-route.test.tsx
```

**Expected:** 3 files, **23** tests, 0 failed.

### ai-service (Python)

Minimal slice for this change: `tests/enrichment` + `tests/api` with **`STUB_MODE=true`** (no LLM key, no DB).

**Linux / macOS (uv installed):**

```bash
cd ai-service
STUB_MODE=true uv run pytest tests/enrichment tests/api -q
```

**Windows without `uv` on PATH** — one-time setup:

```powershell
cd ai-service
py -3.14 -m venv .venv          # or any Python >= 3.11
.\.venv\Scripts\python -m pip install -U pip
.\.venv\Scripts\python -m pip install -e . pytest httpx
```

Run (repeat anytime):

```powershell
$env:STUB_MODE = "true"
.\.venv\Scripts\python -m pytest tests/enrichment tests/api -q
```

**Expected:** **54** passed in ~1 s. `.venv/` is gitignored.

See also [`ai-service/README.md`](../../../ai-service/README.md) (full suite via `uv run pytest`).

### OpenSpec

```bash
openspec validate integrate-catalog-enrichment-minimal --strict
```

### Manual smoke (optional)

1. `docker compose up -d jpv-ai` and API with `AiGateway:Enabled=true`, `BaseUrl=http://localhost:8001` (gitignored `appsettings.Development.json`).
2. `POST /api/ai/catalog/enrich-batch` as admin (see spike section above for Grok).

### Full suite (task 10.1)

**Last verified:** 2026-11-18

| Suite | Command | Result |
|-------|---------|--------|
| Backend | `dotnet test backend/src/JoiabagurPV.Tests/JoiabagurPV.Tests.csproj` | **732** passed |
| Frontend | `npm test -- --run` in `frontend/` | **432** passed |

Stop any local API on port **5056** before `dotnet test` to avoid DLL file-lock. Scoped enrichment commands above remain useful for quick CI-style checks.