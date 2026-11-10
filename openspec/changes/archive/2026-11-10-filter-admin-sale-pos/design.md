# Design

## Context

See proposal.md for why. Today `GET /point-of-sales` returns every point of sale to an administrator and only assigned active points of sale to an operator (`PointOfSaleRepository.GetByUserAsync` already filters `PointOfSale.IsActive`). `/sales/new` renders that list with no further filter. Gift-card issuance filters `isActive` on the client for every role. `SalesService.CreateSaleAsync`, `SalesService.CreateBulkSalesAsync`, and `GiftCardService.IssueAsync` check operator assignment and do not read `PointOfSale.IsActive`. Unassigned sales return 400; unassigned gift-card issuance returns 403. Those status codes stay.

`AllowManualPriceEdit` is the pattern to copy: boolean on `PointOfSale`, create/update DTO, admin form switch, value on the read model.

## Goals / Non-Goals

**Goals:**

- One server check shared by single sale, bulk sale, and gift-card issuance, so the three paths cannot drift.
- Client filters that match that check, using the role already available as `user.role === 'Administrator'`.

**Non-Goals:**

- A new list endpoint. Administrators still load every point of sale and filter in the sales and issuance screens.
- Changing the 400/403 split for an unassigned operator.

## Decisions

### Field `AllowAdminSale`, default true

Add a non-null boolean on `PointOfSale`, default `true` in the entity, the EF migration, and create when the client omits it. Existing rows backfill to `true`.

Alternative: default `false`, so an administrator must opt in. Rejected: current points of sale would disappear from the admin dropdown.

`IsActive` and `AllowAdminSale` are stored separately. Deactivate does not write the flag. The flag does not write `IsActive`.

### One eligibility check

A single application function takes the loaded point of sale and `isAdmin` and returns a message or success:

- Missing point of sale: keep each caller's current not-found message.
- `IsActive == false`: `"El punto de venta no está activo."` for both roles.
- Administrator and `AllowAdminSale == false`: `"Este punto de venta no está disponible para la venta del administrador."`
- Operator: do not read `AllowAdminSale`.

Call it from `CreateSaleAsync`, `CreateBulkSalesAsync`, and `IssueAsync` after the assignment check and after the point of sale is loaded. Map the message to 400, the same path as other sale and issuance validation errors. Do not use the gift-card `IsForbidden` flag for these cases.

Alternative: filter only in the UI. Rejected: the proposal requires the API to match the screen.

### Client filter, not a query parameter

`GET /point-of-sales` stays role-based and gains `allowAdminSale` on the DTO. Screens filter:

- Administrator on `/sales/new` and gift-card issuance: `isActive && allowAdminSale`.
- Operator on those screens: `isActive` only. The operator payload is already active; the extra check covers a stale list.
- Points-of-sale admin table, history, reports, inventory, returns: no new filter.

`frontend/src/services/point-of-sale.service.ts` `getPointsOfSale()` takes no argument today. Callers that pass `false` do not filter. This change does not fix those callers.

UI copy, Spanish: switch "Disponible para venta de administrador"; list column "Venta admin". The switch is on create and edit, default on. Same control pattern as "Permitir Edición Manual de Precio" in `point-of-sale-form-dialog.tsx`.

### Sale registration flow

```mermaid
sequenceDiagram
    participant User
    participant Screen
    participant Api as API
    participant Db as PointOfSale

    User->>Screen: Open /sales/new or gift-card issuance
    Screen->>Api: GET /point-of-sales
    Api->>Db: All rows, or assigned active rows
    Api-->>Screen: List including allowAdminSale
    Screen->>Screen: Admin keeps active and AllowAdminSale
    Screen->>Screen: Operator keeps active only
    User->>Screen: Confirm sale or issuance
    Screen->>Api: POST /api/sales, /api/sales/bulk, or gift-card issue
    Api->>Db: Load point of sale
    Api->>Api: Assignment, then shared eligibility
    Api-->>Screen: 201 or 400 with the eligibility message
```

## Risks / Trade-offs

- [Risk] An administrator with a selected point of sale loses it after the flag is turned off mid-session. → The next submit returns 400 and the dropdown no longer offers that point of sale on reload.
- [Risk] Operators can still sell where `AllowAdminSale` is false, so stock moves at a location the administrator cannot select. → That is the accepted rule. The list column makes the split visible.
- [Risk] Three write paths miss the helper. → One function, and unit tests call each entry point.
- [Trade-off] Client-side filtering leaves ineligible points of sale in the admin list response. → The management screen needs those rows. The write APIs enforce the sale rule.

## Migration Plan

1. Add the column with default `true` before the application build that reads it.
2. Deploy the API and the frontend together. An old frontend still shows every admin point of sale; the new API rejects ineligible submits.
3. Rollback: deploy the previous build. The extra column is unused and can stay. Dropping it is only needed if the migration itself must be reverted.

## Open Questions

None.
