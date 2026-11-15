# Proposal

## Why

Administrators correct stock one product at a time from `/inventory/adjust`, using a server search that returns a single line. Counting a point of sale means repeating that flow for every discrepancy. The same administrator already reviews a full point-of-sale list on Trasladar inventario; Ajustar should work the same way and apply every changed line together, so a failure cannot leave part of the count saved.

## What Changes

- `/inventory/adjust` starts with no point of sale selected and does not load products until the administrator chooses one.
- After a point of sale is selected, the page loads every active assignment at that point of sale, including quantity 0, through the existing stock list (`GET /api/inventory`, all pages). Name and SKU filtering happens in the browser on that loaded list.
- Each row has a delta that starts at 0. A delta of 0 is not submitted. A non-zero delta is the quantity change for that product. One reason (required, max 500 characters) applies to the whole batch. A control sets every delta back to 0, including rows hidden by the local filter.
- The form blocks submit when any delta would make stock negative. A confirmation summary shows how many products will change and the sum of their deltas. On success the page goes to the stock view.
- A new administrator-only batch adjustment applies the submitted lines in one transaction. Validation runs before any write. If any line is invalid, or the transaction fails, no quantity and no movement from that request is kept. Each applied line creates an `InventoryMovement` of type Adjustment with the shared reason, `QuantityBefore`, `QuantityAfter`, and `QuantityChange` (`Documentos/modelo-de-datos.md`).
- Update `HU-EP2-004` in place. Do not add a new user story.

## Capabilities

### New Capabilities

- None.

### Modified Capabilities

- `inventory-management`: Batch adjustment of already assigned stock at one point of sale, including the adjust-page list, local filter, shared reason, and all-or-nothing commit. The existing single-product adjustment remains.

## Impact

- Frontend: `frontend/src/pages/inventory/adjust.tsx`, inventory service client, unit tests, and a Playwright flow for the adjust page. Stock view, operator dashboard, and transfer keep calling the same stock list with the same parameters.
- Backend: new batch request and result, application service transaction modeled on the Excel stock import (validate, then one transaction, rollback on failure), API endpoint, validator, and unit/integration tests. `POST /api/inventory/adjustment` stays as it is.
- Docs on apply: `Documentos/Historias/HU-EP2-004.md` and the inventory-management spec after archive. No data-model change.
- Out of scope: Trasladar inventario (page, `GET /api/inventory/transfer-source`, and its spec requirements); adding a `positiveOnly` flag; removing or changing the single-product adjustment endpoint; assigning products that are not already active at the point of sale; Excel import; the `/inventory/search` autocomplete.

## Assumptions

- Callers of `GET /api/inventory` (stock view, transfer destination, operator dashboard) are unchanged because this change only adds another reader.
- The client omits zero deltas. The server rejects a batch that contains a zero delta, a duplicate product, an unassigned product, or a line that would make stock negative, and writes nothing.
- The existing single-adjustment error text is left as implemented today. The batch uses the message already required by the manual-adjustment spec and `HU-EP2-004`: "El stock no puede ser negativo".
