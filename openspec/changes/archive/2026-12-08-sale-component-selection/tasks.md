# Tasks

## 1. Schema

- [x] 1.1 Add `Aros` as `ProductComponentKind` value 6, `IsDefault` on `ProductComponentAssignment`, `AllowComponentSelection` default false on `PointOfSale`, nullable `ComponentId` and `ComponentPriceDelta` decimal(18,2) on `Sale`, and tables `ComponentInventory` and `ComponentInventoryMovement` as in design.md, in one EF migration. Do not add a price-modifier column. Verify with a schema integration test that the columns, the false/null defaults, the component+POS unique index, and the restrict foreign keys exist, and that `dotnet test --filter FullyQualifiedName~SaleComponentSelectionSchemaTests` passes.
- [x] 1.2 Update `Documentos/modelo-de-datos.md` with those columns, kind `Aros`, and tables. Verify the document names `AllowComponentSelection`, `Aros`, `IsDefault`, `ComponentInventory`, `Sale.ComponentId`, and `ComponentPriceDelta`.

## 2. Modifier, default, and suggested price

- [x] 2.1 Add kind `Aros` to the component create and update API and the master screen. Verify `ProductComponentServiceTests.Create_Aros_PersistsKind` and that a request with a price-modifier field is not part of the contract.
- [x] 2.2 Save at most one `IsDefault`, and only for pulsera+Hilo, colgante+Cadena, or pendientes+Aros. Verify `ComponentAssignmentServiceTests` methods `Save_PulseraDefaultHilo_ClearsPreviousDefault`, `Save_PendientesDefaultAros_Persists`, `Save_PulseraDefaultCadena_Throws`, and `Save_AnilloDefault_Throws`.
- [x] 2.3 Exclude kinds Hilo, Cadena, and Aros from assignment `TotalCostPrice` and `TotalSalePrice`. Verify `ComponentAssignmentServiceTests.GetTotals_CadenaAndAros_ExcludedFromSum`.
- [x] 2.4 Write `Documentos/Historias/HU-EP10-009.md` in the format of `Documentos/Procedimientos/Procedimiento-UserStories.md` and link it from `Documentos/epicas.md` under EP10. Verify the link resolves and the story covers kind Aros, the default, the sale-price delta, and the excluded suggested total.

## 3. Point of sale flag

- [x] 3.1 Persist and return `AllowComponentSelection`, default false, and reject operator updates with 403. Verify `PointOfSaleServiceTests` methods `Create_WithoutComponentSelection_DefaultsFalse`, `Update_ComponentSelection_PersistsTrue`, and `Update_OperatorSetsComponentSelection_Throws`.
- [x] 3.2 Write `Documentos/Historias/HU-EP8-007.md` and link it from EP8 in `Documentos/epicas.md`. Verify the story states the flag is independent of `AllowManualPriceEdit`, defaults to false, and does not gate component inventory.

## 4. Component inventory

- [x] 4.1 Implement administrator assign, unassign at quantity 0, paged list (max 50), and operator read limited to assigned points of sale. Allow assignment when `AllowComponentSelection` is false. Reject a kind that is not Hilo, Cadena, or Aros. Verify `ComponentInventoryServiceTests` methods `Assign_FlagOff_CreatesRow`, `Assign_Duplicate_Throws`, `Unassign_QuantityPositive_Throws`, and `List_OperatorOtherPos_Throws`.
- [x] 4.2 Implement one-transaction adjustment with a shared reason, skip zero deltas, and reject a negative result with no movement written. Verify `ComponentInventoryServiceTests` methods `Adjust_MixedDeltas_WritesAdjustmentMovements` and `Adjust_NegativeResult_Throws`.
- [x] 4.3 List movements, defaulting to the last 30 days, page size at most 50. Verify `ComponentInventoryServiceTests.ListMovements_NoDates_ReturnsLast30Days`.
- [x] 4.4 In `InventoryService.TransferAsync`, move the same quantity of each product's associated Hilo, Cadena, or Aros in the same transaction. The associated finding is the only one of that kind, or the default when there are several. Sum quantities that share a component. Roll back the whole transfer and return "No hay stock suficiente de '{component}' para trasladar '{product}'. Disponible: {available}, Solicitado: {requested}." when origin stock is short. Verify integration tests `Transfer_Pendant_MovesDefaultChain`, `Transfer_OnlyThreadNotMarkedDefault_MovesThatThread`, and `Transfer_ShortComponent_ReturnsSpecificErrorAndRollsBack`.
- [x] 4.5 Write `Documentos/Historias/HU-EP2-008.md` and link it from EP2 in `Documentos/epicas.md`. Verify the story covers assign on every point of sale, view, adjust, movement history, and the default component moving with a product transfer. Excel import and a component-only transfer screen stay out of scope.

## 5. Sale price and component stock

- [x] 5.1 Add the shared price helper. Delta is selected master sale price minus default master sale price, null sale price counts as 0, an explicit no-component choice subtracts the default, and a sale with selection off keeps the official price with delta 0. Round to 2 decimal places and reject a result that is not greater than 0. An explicit price is an override only when `AllowManualPriceEdit` is true and the price differs from that base. Verify `SaleComponentPriceTests` methods `Resolve_DefaultChain_KeepsOfficialPrice`, `Resolve_DearerChain_AddsDifference`, `Resolve_CheaperChain_SubtractsDifference`, `Resolve_NoChain_SubtractsDefault`, `Resolve_FlagOff_KeepsOfficialPriceWithDeltaZero`, `Resolve_EditedPrice_StoresOfficialAsOriginal`, and `Resolve_NonPositiveBase_Throws`. The Colgante X example is 100, default 10, dearer 20, cheaper 5: prices 100, 110, 95, and 90.
- [x] 5.2 On single and bulk sale, accept optional `componentId` and `declinedFinding`. With selection off, resolve the associated finding on the server, snapshot it with delta 0, and decrement it with the product. With selection on, snapshot the chosen component and the applied delta. Roll back both stocks when component stock is short or several findings have no default. Verify integration tests `CreateSale_WithChain_DecrementsComponentAndSnapshotsDelta`, `CreateSale_NoChain_SubtractsDefaultAndSkipsComponentStock`, `CreateSale_FlagOff_DecrementsOnlyFinding`, `CreateSale_FlagOffSeveralWithoutDefault_ReturnsSpecificError`, `CreateSale_ShortComponent_ReturnsSpecificErrorAndRollsBack`, and `CreateBulk_ShortComponent_PersistsNothing`.
- [x] 5.3 Write `Documentos/Historias/HU-EP3-006.md` and link it from EP3 in `Documentos/epicas.md`. Verify the story covers pulsera, colgante, and pendientes, the empty option, the sale-price delta, and that a point of sale with selection off still decrements the only finding or the default.

## 6. Returns and gift-card exchange

- [x] 6.1 Restore the component stored on each returned sale by the returned quantity, including when the flag is now false, inside the classic return transaction. Verify integration tests `CreateReturn_Partial_RestoresSameComponentQuantity` and `CreateReturn_TwoSales_RestoresEachComponent`.
- [x] 6.2 On gift-card exchange, restore each original sale's component even when product stock is grouped by product, and price and decrement each new pulsera, colgante, or pendientes with the same helper. Verify integration tests `Exchange_RestoresOriginalChain` and `Exchange_NewPendantWithDearerChain_ChargesDeltaAndDecrementsStock`.
- [x] 6.3 Write `Documentos/Historias/HU-EP5-005.md` and link it from EP5 in `Documentos/epicas.md`. Verify the story covers classic return and gift-card exchange, including the new product's component choice.

## 7. Admin UI

- [x] 7.1 Add kind Aros on the component master screen, and the default control on product components for pulsera+Hilo, colgante+Cadena, and pendientes+Aros. Exclude those kinds from the on-screen suggested total. Verify Vitest: "should offer aros as a component kind", "should keep a single default aros when earrings have two", and "should exclude a chain from the suggested total". Run `npx vitest run` on the touched component files.
- [x] 7.2 Add the `AllowComponentSelection` checkbox on the point-of-sale form, visible to administrators. Verify Vitest "should show component selection separately from manual price edit". Run `npx vitest run` on the point-of-sale form test.
- [x] 7.3 Add the admin component-inventory screen for every point of sale, including those with `AllowComponentSelection` false: list rows, assign, unassign, and adjust with one reason. Verify Vitest "should block unassign when quantity is above zero" and "should assign a chain when component selection is off". Add `frontend/e2e/component-inventory.spec.ts` that assigns a chain and adjusts its quantity, and verify `npx playwright test e2e/component-inventory.spec.ts` passes.

## 8. Sale, cart, and exchange UI

- [x] 8.1 On manual sale and cart, show in-stock Hilo, Cadena, or Aros plus "Sin hilo", "Sin cadena", or "Sin aros" only when the flag is on and at least one matching component has quantity greater than 0. Preselect the default when it is in stock, otherwise the empty option. The default keeps the official price, another finding adds or subtracts the sale-price difference, and the empty option subtracts the default sale price. Verify Vitest "should keep the official price when the default chain is selected", "should add the difference when a dearer chain is selected", "should subtract the default sale price when the operator chooses sin cadena", and "should hide the selector when every chain has zero stock". Run `npx vitest run` on the touched sale and cart tests.
- [x] 8.2 Revalidate the associated component quantity before checkout, including when the selector is hidden, and disable checkout when it is short. Send `componentId` for a finding and `declinedFinding` for the empty option. Send neither when selection is off. When manual edit is on, the editable price starts at the official price plus the delta. Verify Vitest "should disable checkout when the selected chain quantity is short" and "should price a sale with selection off at the official price".
- [x] 8.3 On gift-card exchange, collect the component for each new pulsera, colgante, or pendientes under the same rules. Verify Vitest "should price a new pendant from the chain sale-price delta".
- [x] 8.4 Add `frontend/e2e/sale-component-selection.spec.ts` that sells a colgante with a chain, checks the charged price, then returns it and sees both stocks restored. Verify `npx playwright test e2e/sale-component-selection.spec.ts` passes.

## 9. Integration check

- [x] 9.1 Run `dotnet test` for the backend test project filters touched above and `openspec validate sale-component-selection --type change --strict --no-interactive`. Verify both commands exit 0.

## Workflow follow-up

- Archive the change only after spec sync and `Documentos/` sync, per the archive workflow.
