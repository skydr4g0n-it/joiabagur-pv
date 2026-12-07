# Proposal

## Why

Catalog “enrichment” via a separate Python LLM service (`jpv-ai`) adds operational cost and latency for a problem that product **names and descriptions** largely solve with **deterministic rules**. Operators need approved **piece type**, **materials**, and **stones** on real product and component data—not parallel AI-only fields—with **mandatory human review** before publication.

## What Changes

- Replace remote LLM enrichment with an **in-process .NET rule classifier** (closed vocabulary, longest-phrase-first matching, case- and accent-insensitive).
- **Slim the draft table** (evolved from `ProductAiProfile`): drop size, commercial tags, and LLM metadata; keep proposal + review state until acceptance.
- On **accept**, write **`Product.JewelryPieceTypeId`** (FK to seeded lookup) and **merge** new `ProductComponentAssignment` rows (materials, stones, chain, thread); never remove existing manual assignments.
- Add **`ProductComponent.Kind`** (Material, Piedra, Cadena, Hilo) with seeded canonical vocabulary; new master components use **canonical display labels** only (e.g. “Plata”, “Baño de oro”).
- Reviewer may pick an existing component or **auto-create** a canonical master on accept when no match exists.
- **Deprecate** `AiGateway` / `enrich-batch` → `jpv-ai` paths and **`ai-service` production deployment** (code retained, not removed); production deploy runs **API + frontend only**.
- **UX**: unified admin naming **“Clasificación de catálogo”**—catalog grid (batch analyze + filters) plus dedicated **Revisión** under Productos; single-product analyze from product edit; keyboard-friendly review queue retained.
- **BREAKING**: Admin API routes move from `/api/ai/catalog/*` to product-scoped classification endpoints; frontend routes/services renamed accordingly (clients on old URLs must update).

## Capabilities

### New Capabilities

- `catalog-classification`: Rule-based analysis (batch and single product), vocabulary seeds, synonym resolution, draft persistence, source-hash idempotency.
- `catalog-classification-review`: Human review queue, closed-field editing, piece-type vs component-kind validation, accept with product FK + assignment merge + optional component creation.

### Modified Capabilities

- `product-management`: Piece type on accepted products, catalog filters/badges by classification state, analyze actions from catalog and edit form.
- `component-master`: `Kind` on components; canonical auto-creation rules on classification accept.
- `component-assignment`: Merge-only promotion from approved classification (multi-stone, multi-material).
- `frontend`: Routes, labels, services under Productos module; vocabulary from API (remove hardcoded enrichment mirror where superseded).

## Impact

| Area | Impact |
|------|--------|
| **Backend** | New classification services, migrations (lookup seeds, slim draft, `Product.JewelryPieceTypeId`, `ProductComponent.Kind`), deprecate AI gateway registration for catalog paths |
| **Frontend** | Rename flows, move menu entries, simplify review fields, product edit integration |
| **Database** | New reference tables + seeds; migrate/trim draft columns; nullable FK on `Product` |
| **Deploy / CI** | Remove `jpv-ai` from production Docker/ECR/SSM paths; keep optional local `ai-service` for legacy experiments |
| **`ai-service/`** | Mark deprecated; no production container |
| **Documentos/** | `modelo-de-datos.md`, epicas/Historias, deploy guide updates on apply |
| **Tests** | Replace gateway enrich tests with rule-classifier unit/integration tests; Playwright for catalog + review |

## Out of Scope

- Deleting `ai-service` source or RAG/future AI capabilities in that tree.
- LLM-based extraction, `SizeLabel`, color/style/occasion tags.
- Automatic classification on every product save (explicit analyze action only).
- Replacing manual component assignments on accept (merge only).
- Operator-facing classification (admin only).
- Image-based attribute inference (stays on EP4 recognition).

## Deferred alternatives (rejected for this change)

| Item | Trade-off | Decision |
|------|-----------|----------|
| Inline `Draft*` columns on `Product` | Simpler queries | Rejected — keep separate draft table |
| Single combined catalog+review page | One menu entry | Rejected — two views under Productos (A) |
| LLM fallback when rules return empty | Higher coverage | Rejected — human fills gaps in review |

## Clarifications (from discovery)

- Piece types: **seeded lookup table**, not free text on `Product`.
- Cadena/Hilo proposed only for colgante/pulsera; **server rejects** invalid kind for piece type.
- Multiple stones → **multiple** Piedra assignments.
- Component description on auto-create: **always canonical** label (≤ 35 chars).