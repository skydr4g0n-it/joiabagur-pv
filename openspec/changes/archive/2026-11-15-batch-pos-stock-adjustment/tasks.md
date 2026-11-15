# Tasks

## 1. Batch adjustment service

- [x] 1.1 Add a batch adjustment request and result (point of sale, shared reason, lines of product id and quantity change, and per-line quantity before, after, and change) plus a FluentValidation validator. Verify `BatchStockAdjustmentRequestValidator_DuplicateProduct_Fails`, `BatchStockAdjustmentRequestValidator_ZeroQuantity_Fails`, `BatchStockAdjustmentRequestValidator_EmptyLines_Fails`, and `BatchStockAdjustmentRequestValidator_ReasonTooLong_Fails` pass.
- [x] 1.2 Implement the batch on `IInventoryService` in one unit-of-work transaction: do not call `AdjustStockAsync`, lock inventory rows for the point of sale in product-id order, reject a missing or inactive row with "El producto no está asignado a este punto de venta", reject a negative result with "El stock no puede ser negativo", and otherwise update quantity and write one Adjustment movement per line with the shared reason. Verify `AdjustBatch_TwoLines_UpdatesBothAndWritesMovements` passes in `InventoryServiceTests`.
- [x] 1.3 Roll back every line when one line is not assigned or would make stock negative. Verify `AdjustBatch_OneLineNegative_RollsBackAll` and `AdjustBatch_OneProductNotAssigned_RollsBackAll` pass and neither test leaves a new movement.

## 2. Inventory API

- [x] 2.1 Add administrator-only `POST /api/inventory/adjustments` on `InventoryController` and document it in `backend/api-tests/inventory.http`. Leave `POST /api/inventory/adjustment` unchanged. Verify integration test `AdjustBatch_Operator_ReturnsForbidden` returns 403 and `AdjustBatch_Administrator_AppliesBothLines` returns 200 with both quantities updated.
- [x] 2.2 Cover the failed batch at the API. Verify `AdjustBatch_NegativeLine_ReturnsBadRequestAndLeavesStock` passes in `InventoryIntegrationTests` and both products keep their original quantities.

## 3. Adjust screen

- [x] 3.1 Add the batch client method and types on `inventoryService`. Verify a service test `should post the batch adjustment to /inventory/adjustments` passes (`npm test -- src/services/inventory.service.test.ts` from `frontend`).
- [x] 3.2 Rebuild `/inventory/adjust` so the point of sale starts unselected and no stock request runs until one is chosen. After a choice, load every page of `GET /api/inventory` at page size 50, including quantity 0. Verify `should not request stock when the point of sale is empty` and `should show a product with quantity 0 when a point of sale is selected` pass.
- [x] 3.3 Filter the loaded list locally by name or SKU, keep deltas for hidden rows, start every delta at 0, and clear every loaded delta including hidden rows. Changing point of sale clears deltas, filter, and reason. Verify `should keep a hidden row delta when filtering by SKU` and `should set every delta to 0 when clearing` pass.
- [x] 3.4 Require one reason of at most 500 characters, block confirmation when any loaded delta would make stock negative, show the product count and the sum of non-zero deltas, and POST only non-zero lines. Dismissing confirmation sends nothing. Success navigates to `/inventory/stock`. A 400 stays on the page, shows the error, and reloads that point of sale while keeping deltas. Verify `should not open confirmation when a delta would make stock negative`, `should leave stock unchanged when the confirmation is dismissed`, and `should go to the stock view when the batch succeeds` pass.
- [x] 3.5 Add `frontend/e2e/inventory-adjust.spec.ts` using the mocked administrator session from `frontend/e2e/inventory-transfer.spec.ts`: no products load before a point of sale is chosen; after a choice the table includes a zero-quantity product; confirming a non-zero delta reaches the stock view. An operator opening `/inventory/adjust` is denied. Verify `npx playwright test e2e/inventory-adjust.spec.ts` from `frontend` passes.
- [x] 3.6 Update `Documentos/Historias/HU-EP2-004.md` in Spanish so the story covers the point-of-sale list, local filter, shared reason, all-or-nothing batch, and the existing rule that the product must already be assigned. Do not add a new historia or a new link in `Documentos/epicas.md`. Verify the file still uses the Given/When/Then structure in `Documentos/Procedimientos/Procedimiento-UserStories.md` and still links from Épica 2.

## 4. Integration check

- [x] 4.1 Run `InventoryServiceTests` batch tests, `InventoryIntegrationTests` batch tests, `npm test -- src/pages/inventory/adjust.test.tsx src/services/inventory.service.test.ts` from `frontend`, and `npx playwright test e2e/inventory-adjust.spec.ts` from `frontend`. Verify those suites pass together.

## Workflow follow-up

- Sync the `inventory-management` delta into `openspec/specs/` and archive only when implementation is done and the user asks to archive.