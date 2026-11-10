# Proposal

## Why

An administrator registering a sale sees every point of sale, including inactive ones, because Nueva venta dumps the full admin list into the dropdown. The business needs a separate switch to choose which active points of sale an administrator can sell from, without hiding those locations from operators who are assigned to them.

## What Changes

- Add `AllowAdminSale` on `PointOfSale` (default `true`, including existing rows). Administrators set it on create and edit. It does not replace `IsActive`.
- Administrator sales dropdown (`/sales/new`) and gift-card issuance dropdown show only points of sale that are active and have `AllowAdminSale = true`.
- Operator dropdowns stay as they are today: assigned and active. `AllowAdminSale = false` is invisible to the operator and does not block their sale or gift-card issuance.
- **BREAKING** for administrators: `POST /api/sales`, `POST /api/sales/bulk`, and gift-card issuance reject a point of sale that is inactive or has `AllowAdminSale = false`. Today an administrator can sell at any point of sale, including inactive ones.
- **BREAKING** for operators: those same three operations reject an inactive point of sale. Today the API only checks assignment. `AllowAdminSale` is not checked for operators.
- The points-of-sale admin table shows the flag in its own column.
- New user story `Documentos/Historias/HU-EP8-006.md`, linked from `Documentos/epicas.md`, plus updates to `Documentos/modelo-de-datos.md` and `Documentos/Guias/ventas-registro.md`.

## Capabilities

### New Capabilities

- None.

### Modified Capabilities

- `point-of-sale-management`: persist and expose `AllowAdminSale`, let administrators edit it, and show it in the admin list.
- `sales-management`: role-specific point-of-sale filter on the sales form, and matching rejection on single and bulk sale creation.
- `gift-cards`: same role-specific filter and rejection on gift-card issuance.

## Impact

- Entity `PointOfSale` in `Documentos/modelo-de-datos.md`: new boolean `AllowAdminSale`, default `true`.
- Backend: EF migration, POS DTOs and validators, `SalesService.CreateSaleAsync` and `CreateBulkSalesAsync`, `GiftCardService.IssueAsync`. `GET /point-of-sales` still returns every point of sale to administrators (active and inactive) and adds the new field. Operator retrieval stays assigned and active.
- Frontend: POS form switch, POS list column, role-aware filters on `/sales/new` and gift-card issuance. History, reports, inventory, returns, and gift-card reassignment are unchanged.
- Docs: `HU-EP8-006` (next EP8 id after `HU-EP8-005`), epic link and EP8 count in `Documentos/epicas.md`, sales guide.

## Out of scope

- Gift-card reassignment, redemption, and exchange.
- Returns, inventory screens, sales history, and reports.
- Changing `GET /point-of-sales` so administrators no longer receive inactive points of sale.
- Hiding a point of sale from an assigned operator when `AllowAdminSale` is false.
