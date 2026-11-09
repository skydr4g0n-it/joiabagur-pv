# Proposal

## Why

Administrators can change stock only one product at a time (manual adjustment) or through an Excel file for a single point of sale. Moving stock from one POS to another means a decrease in the origin and an increase in the destination, with no link between the two, and no way to move every unit of a POS in one action.

## What Changes

- Add an administrator-only transfer screen: choose an active origin POS and a different active destination POS, then set a quantity to move for each origin product.
- Load the full origin list by requesting every page (maximum 50 rows per request) and filter it in the browser by product name or SKU. Products with quantity 0 at the origin are omitted.
- Default every "quantity to move" to 0. Provide "Mover todo el stock" (sets each row to the origin quantity, including rows hidden by the filter) and "Poner a cero" (sets every row back to 0, including hidden rows).
- Before applying, show a confirmation dialog with the number of products that will move, the total units, and how many of those products are not actively assigned at the destination.
- Apply the transfer in one database transaction. Lines with quantity 0 are ignored. If any requested quantity exceeds the origin stock at commit time, apply nothing.
- When the destination has no active inventory for that product, assign it (create the record, or reactivate the existing inactive record — one inventory row per product and POS). The origin stays assigned even when its quantity becomes 0.
- Record each moved product as two `InventoryMovement` rows of a new `Transfer` type, sharing one `TransferId`. The reason names the other POS. An optional administrator note is appended when it fits in the existing 500-character reason.
- Show the type as "Traslado" in the movement history and in the movement-report detail (screen and Excel). Add `transferId` to the report detail so the pair can be matched. Summary totals keep counting these quantities as additions and subtractions.
- Add user story `HU-EP2-007` under Épica 2. No existing story covers an inter-POS transfer (`HU-EP2-004` is a single-POS adjustment; `HU-EP2-006` is assignment only).

## Capabilities

### New Capabilities

*(none — this extends inventory behavior the project already specifies)*

### Modified Capabilities

- `inventory-management`: Add bulk transfer between two points of sale, including automatic destination assignment, all-or-nothing stock checks, and paired `Transfer` movements.
- `inventory-movement-report`: Detail rows and the detail Excel export expose `transferId` and label `Transfer` as "Traslado". Summary aggregation is unchanged.

## Impact

- Domain: `MovementType` gains `Transfer`. `InventoryMovement` gains nullable `TransferId` (`Documentos/modelo-de-datos.md`).
- API: new administrator endpoints to list transferable origin stock and to commit a transfer. Operators receive 403.
- Frontend: new admin route next to adjust/import, entry from the inventory stock page. History and report detail labels.
- Docs: `Documentos/epicas.md`, `Documentos/Historias/HU-EP2-007.md`, `Documentos/modelo-de-datos.md`.

## Out of Scope

- Unassigning the product at the origin when its quantity reaches 0.
- Transfers by operators, or to or from an inactive POS.
- Applying a subset of lines when another line no longer fits.
- Importing a transfer from Excel, or changing how the movement summary adds and subtracts quantities.
- Moving products whose origin quantity is 0.
