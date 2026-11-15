# Design

## Context

See proposal.md for why this exists. `POST /api/inventory/adjustment` adjusts one product and opens its own transaction in `AdjustStockAsync`. Excel import validates the file, then writes every row in one `IUnitOfWork` transaction and rolls back on failure. Transfer locks inventory rows with `LockByProductAndPointOfSaleAsync` (`FOR UPDATE`) in product-id order inside one transaction and does not call the single-adjustment method. `GET /api/inventory` already returns active assignments, including quantity 0; the service still materializes the point-of-sale list and pages it afterward, with a cap of 100. The adjust route is already behind `AdminRoute`. List calls stay at 50 rows. About 500 products and 2–3 concurrent users.

## Goals / Non-Goals

**Goals:**

- One batch commit that updates every submitted line and writes one Adjustment movement per line, or writes nothing.
- The adjust page edits a fully loaded list and filters it locally, the same interaction shape as transfer, without changing transfer.

**Non-Goals:**

- Changing `GET /api/inventory`, `GET /api/inventory/transfer-source`, or the in-memory paging inside the stock query.
- Nesting or reusing `AdjustStockAsync` for each line.
- A draft, approval step, or new inventory table.

## Decisions

### Decision 1: New batch endpoint beside the single adjustment

- **What**: `POST /api/inventory/adjustments`, administrator only, same role gate as `POST /api/inventory/adjustment`. Body: `pointOfSaleId`, `reason`, and `lines` of `productId` plus `quantityChange`. Success returns each applied line with quantity before, after, and change. Failure returns HTTP 400 `{ error }` and persists nothing. HTTP 403 for a non-administrator.
- **Why**: The page needs one all-or-nothing call. The single endpoint stays so existing callers and `HU-EP2-004`'s one-product case keep working.
- **Alternative**: Several calls to `POST /api/inventory/adjustment`. Rejected because each call commits on its own; a later failure cannot undo earlier lines.
- **Alternative**: Overload the single endpoint when `lines` is present. Rejected because the current body is one product and mixing shapes complicates the validator the single flow already uses.

### Decision 2: Load the existing stock list, then filter in the browser

- **What**: `/inventory/adjust` starts with no point of sale. After a selection, call the existing paged stock API with page size 50 until every active row for that point of sale is loaded, including quantity 0. The name/SKU box filters that array only. Deltas live in a map keyed by product id, so a hidden row keeps its delta. "Poner a cero" sets every loaded key to 0. Changing point of sale clears the map, the filter, and the reason, then loads again. The table stays disabled until the last page arrives.
- **Why**: `GET /api/inventory` already includes quantity 0. Transfer's origin query does not, and this change does not add a flag to it. A local filter matches the transfer page without a new search API.
- **Alternative**: `GET /api/inventory/search`. Rejected because that call still loads the whole point of sale and returns at most 20 rows for an autocomplete, which is the screen this change replaces.
- **Trade-off**: Up to about 10 requests at 500 products. Acceptable for 2–3 users. The filter cannot hide a product that has not arrived yet, so it runs only after the last page.

### Decision 3: Validate under row locks, then write, in one transaction

- **What**: FluentValidation rejects an empty point-of-sale id, an empty reason, a reason longer than 500 characters, an empty `lines` array, a line with `quantityChange` 0, and a repeated `productId`. Messages for reason and zero match the single-adjustment validator: "El motivo del ajuste es requerido.", "El motivo del ajuste no puede exceder 500 caracteres.", "El cambio de cantidad no puede ser cero." Empty lines: "No hay productos que ajustar". Duplicate: "El producto está repetido en el lote".
- **What**: The service does not call `AdjustStockAsync`. It sorts product ids, begins one transaction, and locks each inventory row for that point of sale in that order. After the locks, if any row is missing or `IsActive` is false, roll back and return "El producto no está asignado a este punto de venta". If any locked quantity plus its delta is negative, roll back and return "El stock no puede ser negativo". Only then update quantity, set `LastUpdatedAt`, and insert one Adjustment movement per line with the shared trimmed reason. Commit once.
- **Why**: A sale can change quantity after a check that runs outside the transaction. Transfer already locks in product-id order; using the same order avoids a deadlock if both run together. Import's pre-check-then-write shape is the rollback model, but the lock is what makes the check true at write time.
- **Alternative**: Pre-check like Excel import, then write without `FOR UPDATE`. Rejected because the negative-stock decision would use a stale quantity.

```mermaid
sequenceDiagram
  participant Admin
  participant UI
  participant API
  participant DB
  Admin->>UI: Elige punto de venta
  UI->>API: GET inventory pagina a pagina
  API->>DB: Asignaciones activas, cantidad 0 incluida
  Admin->>UI: Deltas, motivo y confirmar
  UI->>API: POST adjustments
  API->>DB: BEGIN y bloquear filas por producto
  alt alguna linea no asignada o stock negativo
    API->>DB: ROLLBACK
    API-->>UI: 400 y nada persistido
  else todas validas
    API->>DB: Actualizar cantidad y un movimiento por linea
    API->>DB: COMMIT
    API-->>UI: antes y despues por linea
    UI->>Admin: Vista de stock
  end
```

### Decision 4: The form checks the loaded quantities, the server checks the locked ones

- **What**: Confirmation opens only when at least one delta is non-zero, the reason is non-empty and at most 500 characters, and every loaded delta (including rows hidden by the filter) leaves quantity at 0 or more. The summary shows the count of non-zero deltas and their sum. Confirm sends only non-zero lines. On success, navigate to `/inventory/stock`. On HTTP 400, stay on the page, show `error`, reload the point of sale, and keep the deltas so the form check runs against the new quantities.
- **Why**: The spec blocks a negative result before confirmation and still requires the server to reject the whole batch. Reloading after a conflict shows the quantity that caused the 400 without throwing away what the administrator typed.

## Risks / Trade-offs

- [Stock list still loads the whole point of sale per page on the server] → Leave that query alone. At about 500 products the extra reads stay inside the existing cap and do not change stock, assign, dashboard, or transfer callers.
- [Quantities on screen go stale before confirm] → The commit re-reads under the lock and rejects the batch. The UI shows the API error and reloads the list.
- [Deadlock with a transfer of the same products] → Both paths lock by product id ascending. Do not lock in request order.
- [Single-adjustment error text differs from the batch] → Do not change `AdjustStockAsync`. The batch uses "El stock no puede ser negativo", which is the string the manual-adjustment spec and `HU-EP2-004` already require.

## Migration Plan

1. No schema change. `InventoryMovement` already stores Adjustment, reason, and the three quantity fields.
2. Deploy the API and the adjust page together. The new route is unused until the page calls it. The single-adjustment route keeps its contract.
3. Rollback is the previous build. Nothing to migrate. In-flight batches that committed stay as normal Adjustment movements.

## Open Questions

None.
