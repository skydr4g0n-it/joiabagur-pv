# Tasks

## 1. Backend catalog query parameter

- [x] 1.1 Add optional `Query` to `CatalogQueryParameters` and accept `query` on `ProductsController.GetCatalog`; verify Scalar/OpenAPI shows the new parameter.
- [x] 1.2 Implement text filtering in `ProductService.GetProductsAsync` (ignore query shorter than 2 chars; SKU exact or name contains; SKU-first ordering when query active) after classification/inactive filters and before sort/pagination.
- [x] 1.3 Add unit tests in `ProductServiceTests` for `GetProductsAsync_QueryWithClassificationFilter_ReturnsIntersection`, `GetProductsAsync_QueryPaginated_ReturnsSecondPage`, and `GetProductsAsync_SkuExactMatchOrdersBeforeNameMatch`; run `dotnet test --filter "FullyQualifiedName~ProductServiceTests"`.
- [x] 1.4 Add integration tests in `ProductsControllerTests` for catalog requests with `query` combined with `classificationFilter` and `page=2`; run `dotnet test --filter "FullyQualifiedName~ProductsControllerTests"`.

## 2. Frontend unified catalog page

- [x] 2.1 Extend `CatalogQueryParams` and `productService.getCatalog` to send optional `query`; add/adjust `product.service.test.ts` for the query param mapping.
- [x] 2.2 Refactor `catalog.tsx` to a single `loadCatalog` path (remove `searchResults` / `searchProducts`); keep debounced `q` in URL; show filters, sort, and pagination while searching; fix loading so skeleton clears when fetch completes with active `q`.
- [x] 2.3 Update `handleSelectAllFiltered` to page `getCatalog` including `query` (not `searchProducts` slice); verify with existing classification tests still passing.
- [x] 2.4 Add Vitest tests: `should load products when mounted with q in the URL` (no infinite skeleton), `should show pagination when search matches more than one page`, `should keep classification filter visible during search`; run `npm test -- src/pages/products/catalog src/pages/products/__tests__/catalog-classification.test.tsx` from `frontend`.

## 3. End-to-end catalog search flow

- [x] 3.1 Add or extend Playwright spec for catalog: search + filter + next page, and search then edit then browser back with results visible; run the spec file from `frontend/e2e` and confirm pass.

## Workflow follow-up

- Archive the change after review with `openspec archive unify-catalog-search`.
- Run `openspec validate unify-catalog-search` before merge.