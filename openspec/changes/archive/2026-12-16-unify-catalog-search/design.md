# Design

## Context

See `proposal.md` for motivation. Today `ProductCatalogPage` toggles between `getCatalog` and `searchProducts`, hiding filters in search mode. `GetProductsAsync` paginates without text match; `SearchProductsAsync` caps at 50 with no pagination. Loading state depends only on `loadCatalog`, which is skipped when `q` is present in the URL.

## Goals / Non-Goals

**Goals:**

- One catalog fetch pipeline on frontend and backend for grid + filters + text search + pagination.
- Preserve `/api/products/search` for POS autocomplete consumers.
- Fix deep link / browser-back loading when `?q=` is set.

**Non-Goals:**

- EF-level filtering or new indexes.
- Changing sales/returns/scan search UX.
- New query-string parameter names.

## Decisions

### 1. Extend `GET /api/products` with optional `query`

**Choice:** Add `query` to `CatalogQueryParameters` and apply text matching inside `GetProductsAsync` after role, `IncludeInactive`, and `ClassificationFilter`, before `ApplySorting` and pagination.

**Rationale:** Reuses existing pagination, metadata, and filter pipeline; non-breaking additive API.

**Alternatives:**

- Front-end client-side filter on one page — fails beyond 50 rows.
- Keep dual endpoints on catalog — cannot combine filters with search.

**Matching rules** (aligned with current `SearchProductsAsync`):

- Ignore `query` when null, whitespace, or length &lt; 2.
- Keep products where SKU equals query (case-insensitive) OR name contains query (case-insensitive).
- When ordering with an active query: SKU-exact matches first, then order by `sortBy` / `sortDirection` within SKU and name groups.

### 2. Single frontend data path in `catalog.tsx`

**Choice:** Remove `searchResults` / `isSearchMode`. Debounce `q` in URL; call only `productService.getCatalog({ ...params, query })`. Keep sort/classification/inactive visible when `q` is active. Show pagination whenever `totalPages > 1`.

**Rationale:** URL remains source of truth for back/forward; one loading flag per fetch.

**Loading fix:** `setLoading(false)` in `finally` of the unified fetch. Drop the mount-only effect that called `searchProducts`. Optionally sync `searchQuery` from `searchParams` when `q` changes without remount.

### 3. `getCatalog` client passes `query`

**Choice:** Add optional `query?: string` to `CatalogQueryParams`; map to `query` query-string on `GET /products`.

### 4. «Seleccionar todos los filtrados»

**Choice:** When paging to collect ids, pass the same `query`, `classificationFilter`, `includeInactive`, `sortBy`, and `sortDirection` as the grid.

## Sequence (unified catalog load)

```
User types in search box
        |
        v
  debounce 300ms
        |
        v
 update URL (?q=...&page=1)
        |
        v
 ProductCatalogPage loadCatalog()
        |
        v
 GET /api/products?page&pageSize&sort*&inactive&classificationFilter&query
        |
        v
 ProductService.GetProductsAsync
   role filter -> classification -> inactive -> text match -> sort -> page
        |
        v
 PaginatedResultDto -> grid + pagination controls
```

## Risks / Trade-offs

| Risk | Mitigation |
|------|------------|
| In-memory full-catalog load already used in `GetProductsAsync` | Acceptable at ~500 products; no change in this work |
| Sort + SKU-first ordering may differ slightly from old search-only order | Document in spec; match prior SKU-first behavior |
| Debounced typing triggers many API calls | Keep 300ms debounce; reset page to 1 on query change |

## Migration Plan

- Deploy backend first (optional `query` ignored by old frontend).
- Deploy frontend using new parameter.
- No data migration. Rollback: revert frontend to prior build; backend remains compatible.

## Open Questions

_None — scope and acceptance criteria were confirmed in exploration._