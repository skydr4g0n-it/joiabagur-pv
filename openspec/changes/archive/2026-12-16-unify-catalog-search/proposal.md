# Proposal

## Why

The product catalog page uses two disconnected data paths: paginated `GET /api/products` for filters and sort, and a separate `GET /api/products/search` for text lookup. Text search hides filters, cannot combine with classification or inactive filters, caps results at 50 with no pagination, and leaves the grid stuck on skeleton loaders when the page loads or returns from browser history with `?q=` in the URL. Administrators and operators need one consistent catalog experience aligned with HU-EP1-006 and HU-EP1-007.

## What Changes

- Add optional text `query` to the paginated catalog API; apply SKU exact match and name partial match in the same pipeline as role, classification, inactive, sort, and page filters.
- Refactor the catalog frontend to a single load path (debounced `query` in URL as `q`) with pagination, sort, and admin filters always available when applicable.
- Fix catalog loading state so deep links and browser back after edit restore results instead of infinite skeletons.
- Update «Seleccionar todos los filtrados» to page through the unified catalog API including `query`, matching existing classification-batch expectations.
- Keep `GET /api/products/search` unchanged for sales, returns, gift-card exchange, and scan flows (short autocomplete lists).

## Capabilities

### New Capabilities

_(none — behavior extends existing product-management catalog and search requirements)_

### Modified Capabilities

- `product-management`: Catalog listing API accepts optional `query` and paginates matches; catalog UI unifies search with filters and pagination; catalog loading and history restoration with `q` in the URL.

## Impact

- **Backend**: `ProductsController` (`GetCatalog`), `CatalogQueryParameters`, `ProductService.GetProductsAsync`, integration/unit tests in `ProductsControllerTests` / `ProductServiceTests`.
- **Frontend**: `frontend/src/pages/products/catalog.tsx`, `product.service.ts` (`getCatalog` params), `CatalogQueryParams` type, catalog tests; optional Playwright coverage for search + pagination and back navigation.
- **API contract**: Non-breaking additive query parameter on `GET /api/products`; `/api/products/search` unchanged.
- **Docs**: OpenSpec delta only; no new Historias file required (HU-EP1-006/007 already cover catalog browse and search).

## Out of scope

- Database-level query optimization (existing in-memory filter/paginate pattern remains acceptable at ~500 products).
- Changing autocomplete search behavior in sales, returns, scan, or gift-card screens.
- Removing or deprecating `GET /api/products/search`.
- New URL parameter names beyond existing `q`, `page`, `sortBy`, `sortDir`, `inactive`, `classificationFilter`.

## Clarification record

Exploration session (2026-03-16) confirmed goals, approach, and acceptance criteria before this proposal. Optional improvement considered: deprecate `/search` for catalog only — **accepted** by keeping `/search` for POS flows and unifying catalog on `GET /api/products` only.