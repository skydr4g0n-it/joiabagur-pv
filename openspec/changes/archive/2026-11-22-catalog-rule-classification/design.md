# Design

## Context

The integrated slice `integrate-catalog-enrichment-minimal` added `ProductAiProfile`, admin review UI, `AiGateway` → `jpv-ai`, and LLM extraction. Production and operators never needed semantic search; admins need **classified catalog data** on `Product` and **component assignments**. See `proposal.md` for motivation.

Current pieces to reuse: review queue UX patterns, `SourceHash` idempotency, closed vocabulary content (today in Python YAML and frontend mirror), catalog multi-select batch action.

## Goals / Non-Goals

**Goals:**

- Deterministic classification in the **.NET Application** layer with a single vocabulary source (DB seeds + synonym table or embedded seed migration).
- Slim **draft** entity (rename optional) holding pending proposals until human accept.
- Accept flow: set `Product.JewelryPieceTypeId`, merge component assignments, optional canonical master creation.
- Admin UX: **Clasificación de catálogo** (catalog + revision under Productos).
- Mark legacy AI catalog paths **[Obsolete]**; **no `jpv-ai` in production deploy**.

**Non-Goals:**

- Remove `ai-service/` tree from repository.
- Size inference, tag inference, LLM fallback.
- Operator access; automatic analyze on save.

## Decisions

### D1 — Classifier location: in-process .NET

**Choice:** `CatalogClassificationService` in Application, no HTTP to Python.

**Alternatives:** Keep `jpv-ai` with rules-only mode — rejected (extra container, duplicated vocab).

**Algorithm** (port from existing Python behavior):

1. Normalize text (casefold, strip accents, collapse punctuation).
2. Match phrases **longest first** per vocabulary group (critical for “baño de oro” vs “oro”).
3. Outputs: optional `JewelryPieceTypeId`, ordered lists of canonical material and stone terms, optional chain/thread for eligible piece types only.
4. Persist proposal JSON + `SourceHash` (SKU, name, description, collection id canonical order).

### D2 — Data model

| Entity | Role |
|--------|------|
| `JewelryPieceType` | Seeded lookup (code, display name, sort order) |
| `CatalogVocabularyTerm` | Canonical term per domain (Material, Stone, Chain, Thread) + display label |
| `CatalogVocabularySynonym` | Folded synonym → term id |
| `ProductCatalogClassification` (working name) | 1:1 draft per product; slim columns; `ReviewStatus` |
| `Product.JewelryPieceTypeId` | Nullable FK; set on accept |
| `ProductComponent.Kind` | Enum: Material, Piedra, Cadena, Hilo |

Drop from draft: `SizeLabel`, tag JSON columns, LLM metadata, hybrid auto-approve fields tied to `inferred` vs `rule`.

**Migration:** Nullable new columns; backfill `JewelryPieceTypeId` from approved drafts where `PieceType` string maps to seed; leave unmapped for manual fix.

### D3 — API surface

Admin-only controller under `/api/products/catalog-classification` (exact paths in tasks):

- `POST .../analyze` — body: product ids (max 50), `force` flag
- `POST .../analyze/{productId}` — single product
- `GET .../review-queue` — paginated pending
- `POST .../reviews` — record decision + corrections
- `POST .../reviews/accept` — promote to product + assignments
- `GET .../vocabulary` — closed lists for UI validators

Deprecate `/api/ai/catalog/*` enrich endpoints; return **410 Gone** or **404** after one release if needed (proposal marks **BREAKING**).

### D4 — Accept / merge semantics

```mermaid
sequenceDiagram
    participant Admin
    participant API
    participant Draft
    participant Product
    participant CompMaster
    participant Assign

    Admin->>API: Accept review (corrected fields)
    API->>Draft: Validate closed vocabulary
    API->>Product: Set JewelryPieceTypeId
    loop Each approved material/stone/chain/thread
        API->>CompMaster: Find by Description+Kind (case-insensitive)
        alt No row
            API->>CompMaster: Insert canonical Description, Kind, null prices
        end
        API->>Assign: Insert if (ProductId, ComponentId) missing
    end
    API->>Draft: ReviewStatus = Approved
```

- **Merge only:** never delete existing assignments.
- Default quantity **1** and prices **0** or master defaults when auto-created — reviewer can fix on product edit (align with existing assignment validation).
- Multiple stones → multiple `Piedra` assignments.

### D5 — Validation rules

| Rule | Enforcement |
|------|-------------|
| Closed vocabulary on review | API rejects unknown codes |
| Cadena only if piece type ∈ {colgante, …} | API 400 |
| Hilo only if piece type ∈ {colgante, pulsera, …} | API 400 |
| Component auto-create | Description = canonical display; Kind from term domain |

### D6 — Frontend structure

- Routes: `/products/catalog` (existing, relabeled actions), `/products/classification-review`
- Remove Config → “Revisión de perfiles”; add Productos submenu **Revisión de clasificación**
- Product edit: **Analizar** button + link if pending
- Vocabulary: fetch from API; delete or gate `materials-vocabulary.ts` mirror tests after migration
- Remove LLM/stratum copy from review page headers

### D7 — Deployment

- **Production:** `docker-compose` / `jpv-deploy.sh` / GitHub workflow — API image only; `AiGateway:Enabled=false`; remove `jpv-ai` service, ECR push for AI optional/skipped.
- **Dev:** `ai-service` folder remains; compose profile `ai-legacy` optional, documented deprecated.
- Attribute `[Obsolete]` on `IAiGatewayClient`, `AiCatalogController` enrich methods, Python enrich route comments.

## Risks / Trade-offs

| Risk | Mitigation |
|------|------------|
| Rule coverage gaps on legacy names | Human review queue; empty proposal fields allowed |
| Breaking admin API clients | Document in Guias; single frontend consumer |
| Duplicate component descriptions differing only by accent | Case-insensitive uniqueness already enforced; canonical labels seeded |
| Long batch analyze blocks HTTP | Keep batch ≤50; synchronous acceptable per discovery |
| Migration loses tag fields on old profiles | Tags out of scope; drop columns with migration note |

## Migration Plan

1. Ship migrations + seeds + new APIs behind feature flag `CatalogClassification:Enabled` (default true in dev).
2. Deploy backend/frontend without `jpv-ai`.
3. One-time admin re-analyze optional for products with only LLM drafts (force=true).
4. Rollback: disable feature flag; drafts remain; product FK nullable.

## Open Questions

None blocking — UX uses two-view pattern (A); component prices on auto-created masters remain null until admin sets master or assignment overrides.