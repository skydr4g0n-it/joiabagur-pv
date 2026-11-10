# Tasks

## 1. Persist AllowAdminSale

- [x] 1.1 Add non-null `AllowAdminSale` to `PointOfSale`, EF configuration, and a migration whose column default is `true`. Verify the Infrastructure project builds and the model snapshot contains `AllowAdminSale` with default `true`.
- [x] 1.2 Document `AllowAdminSale` (default `true`, independent of `IsActive`) on `PointOfSale` in `Documentos/modelo-de-datos.md`. Verify that section states the default and that deactivation does not change the flag.

## 2. Point of sale API

- [x] 2.1 Add `AllowAdminSale` to the point-of-sale read and write DTOs. Create stores `true` when the field is omitted. Update writes the sent value and does not change `IsActive`. Map it on admin and operator reads. Verify `PointOfSaleServiceTests` include `Create_OmitsAllowAdminSale_DefaultsTrue` and `Update_AllowAdminSaleFalse_KeepsIsActive`.
- [x] 2.2 Keep operator create and update of a point of sale at 403 Forbidden. Verify the existing operator forbidden tests still pass after the DTO change.

## 3. Sale and issuance eligibility

- [x] 3.1 Add the shared eligibility function from `design.md` and call it from `SalesService.CreateSaleAsync` and `CreateBulkSalesAsync` after assignment and point-of-sale load. Inactive points of sale return 400 with "El punto de venta no está activo." An administrator on an active point of sale with `AllowAdminSale` false returns 400 with "Este punto de venta no está disponible para la venta del administrador." An assigned operator on an active point of sale with the flag false still sells. Verify unit or integration tests named `CreateSale_AdminInactivePos_ReturnsBadRequest`, `CreateSale_AdminAllowAdminSaleFalse_ReturnsBadRequest`, `CreateSale_OperatorInactivePos_ReturnsBadRequest`, `CreateSale_OperatorAllowAdminSaleFalse_CreatesSale`, and the same four scenarios for bulk sale.
- [x] 3.2 Call the same function from `GiftCardService.IssueAsync` without using `IsForbidden` for these failures. Unassigned issuance stays 403. Verify `Issue_AdminInactivePos_ReturnsBadRequest`, `Issue_AdminAllowAdminSaleFalse_ReturnsBadRequest`, `Issue_OperatorInactivePos_ReturnsBadRequest`, and `Issue_OperatorAllowAdminSaleFalse_CreatesCard`.

## 4. Admin screens

- [x] 4.1 Add the create/edit switch "Disponible para venta de administrador" (default on) and the "Venta admin" column on the points-of-sale table. Verify a frontend test `should show Venta admin when the flag is off` and that create submits `allowAdminSale`.
- [x] 4.2 On `/sales/new`, list `isActive && allowAdminSale` for an administrator and `isActive` only for an operator. Set the initial selection to the first visible point of sale. Verify `should hide inactive and admin-disabled points of sale when the user is an administrator` and `should show an assigned active point of sale when AllowAdminSale is false and the user is an operator`.
- [x] 4.3 Apply that same role filter on gift-card issuance. Verify `should hide admin-disabled points of sale when the user is an administrator` and `should keep an active point of sale when AllowAdminSale is false and the user is an operator`.
- [x] 4.4 Put `allowAdminSale: true` on existing Playwright point-of-sale mocks that drive a sale or issuance dropdown, then extend `frontend/e2e/points-of-sale.spec.ts` and `frontend/e2e/gift-cards.spec.ts` for the column, the switch, and the administrator dropdown. Verify those two Playwright specs pass.
- [x] 4.5 Add `Documentos/Historias/HU-EP8-006.md` in the format of `Documentos/Procedimientos/Procedimiento-UserStories.md`, link it from the EP8 list in `Documentos/epicas.md`, and set the EP8 story count to 6. Update `Documentos/Guias/ventas-registro.md` so the administrator dropdown rule matches the specs. Verify the epic link resolves and the guide names both roles.

## Workflow follow-up

- Archive `filter-admin-sale-pos` only after implementation, spec sync, and the Documentos updates above.
