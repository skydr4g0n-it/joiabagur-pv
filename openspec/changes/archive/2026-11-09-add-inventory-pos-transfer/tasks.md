# Tasks

## 1. Domain and data model

- [x] 1.1 Add `MovementType.Transfer = 5` and nullable `TransferId` on `InventoryMovement`, map it in `InventoryMovementConfiguration` with an index, and add an EF Core migration. Verify the Infrastructure project builds and the migration adds `TransferId` on `InventoryMovements`.
- [x] 1.2 Update `Documentos/modelo-de-datos.md` so `InventoryMovement` documents `MovementType` value `Transfer` and field `TransferId`. Verify the entity section names both.

## 2. Transfer source and commit

- [x] 2.1 Add a repository query for active origin inventory with quantity greater than 0, paged at a maximum of 50 and ordered by SKU, plus `GetTransferSource` on `IInventoryService`. Verify `GetTransferSource_ActiveOrigin_ReturnsOnlyPositiveQuantityPaged` and `GetTransferSource_InactiveOrigin_ReturnsError` pass in `InventoryServiceTests`.
- [x] 2.2 Add `StockTransferRequest` and a FluentValidation validator for distinct POS ids, non-negative integer quantities, and no duplicate product ids. Verify `StockTransferRequestValidator_DuplicateProduct_Fails` and `StockTransferRequestValidator_NegativeQuantity_Fails` pass.
- [x] 2.3 Implement `TransferAsync` in one unit-of-work transaction: lock origin rows then destination rows by product id, ignore zero quantities, create or reactivate the destination inventory in that same transaction, and write two `Transfer` movements that share one `TransferId` with the reasons from the spec. Verify `TransferAsync_DestinationMissing_CreatesActiveInventoryAndPairedMovements`, `TransferAsync_DestinationInactive_ReactivatesSameRow`, and `TransferAsync_DestinationAlreadyAssigned_AddsQuantity` pass.
- [x] 2.4 Reject same POS, inactive destination, empty moves, a note that pushes either reason past 500 characters, and any line whose locked origin quantity is short, rolling back every line. Verify `TransferAsync_SamePointOfSale_ReturnsError`, `TransferAsync_NothingToMove_ReturnsError`, `TransferAsync_NoteTooLong_ReturnsError`, and `TransferAsync_OriginStockShort_RollsBackAllLines` pass.

## 3. Inventory API

- [x] 3.1 Add administrator-only `GET /api/inventory/transfer-source` and `POST /api/inventory/transfers` on `InventoryController`, and document both in `backend/api-tests/inventory.http`. Verify an integration test `Transfer_Operator_ReturnsForbidden` returns 403 and `Transfer_Administrator_MovesStock` returns 200 with one shared `transferId` on the two movements.
- [x] 3.2 Cover the commit failures at the API. Verify `Transfer_SamePointOfSale_ReturnsBadRequest` and `Transfer_OriginStockShort_ReturnsBadRequestAndLeavesStock` pass in `InventoryIntegrationTests`.

## 4. Movement report

- [x] 4.1 Add `transferId` to the movement detail DTO and to the history movement DTO. In the detail Excel sheet, append column `Traslado` and write Tipo `Traslado` only for `MovementType.Transfer`. Verify `GetReport_DetailTransfer_IncludesSharedTransferId` and `ExportReport_DetailTransfer_WritesTrasladoColumn` pass, and an existing non-transfer detail export test still expects the previous Tipo text.
- [x] 4.2 On `/reports/inventory-movement-summary`, add the Traslado column, show Tipo `Traslado` for transfer rows, and update the help legend to mention traslados de entrada and traslados de salida. Verify a frontend test `should show Traslado when the detail row is a transfer` passes.

## 5. Transfer screen

- [x] 5.1 Add the inventory service client and types for the source list and the commit, then add lazy admin route `/inventory/transfer` and a Trasladar action on the stock page. Verify a service test `should request every origin page when loading transferable stock` passes and `npm test` in `frontend` is green for that file.
- [x] 5.2 Build the transfer page: load all origin pages before enabling the table, filter locally by name or SKU, keep quantities for hidden rows, default quantities to 0, and implement "Mover todo el stock" and "Poner a cero" for every loaded product. Verify `should keep a hidden row quantity when filtering by SKU` and `should set every product to origin stock when moving all` pass.
- [x] 5.3 Load destination stock pages to compute how many selected products are not actively assigned, and show the confirmation summary (products, units, new assignments) before POST. Verify `should leave stock unchanged when the confirmation is dismissed` passes and a confirmed submit calls the transfer endpoint once.
- [x] 5.4 Map `MovementType.Transfer` to `Traslado` on the movement history page. Verify `should label a transfer movement as Traslado when history renders` passes.
- [x] 5.5 Add `frontend/e2e/inventory-transfer.spec.ts` with the mocked-session style used in `frontend/e2e/points-of-sale.spec.ts`: administrator selects two POS, sets quantities, confirms, and sees success; direct navigation as an operator is denied. Verify `npx playwright test e2e/inventory-transfer.spec.ts` passes.
- [x] 5.6 Add `Documentos/Historias/HU-EP2-007.md` in Spanish using `Documentos/Procedimientos/Procedimiento-UserStories.md`, and link it from Épica 2 in `Documentos/epicas.md` (story count 7). Verify the epic index links to the new file and the one-liner is an administrator transferring stock between two points of sale.

## 6. Integration check

- [x] 6.1 Run the inventory service, inventory integration, and movement-report tests, plus the frontend transfer and report tests. Verify those suites pass together.

## Workflow follow-up

- Sync delta specs into `openspec/specs/` and archive only when implementation is done and the user asks to archive.
