# Design

## Context

See proposal.md for why this exists. Stock today is one `Inventory` row per product and point of sale (unique index). Movements are `Sale`, `Return`, `Adjustment`, and `Import`, each tied to a single `InventoryId`. Adjustment and import already run inside `IUnitOfWork.BeginTransactionAsync`. List endpoints page results; `InventoryMovementService` caps a page at 50. The stock query used by the inventory screen includes quantity 0 and pages in memory after loading the POS. The transfer screen must not do that for a new list: the catalog is about 500 products, and list calls stay at 50 rows.

## Goals / Non-Goals

**Goals:**

- One commit path that assigns the destination, updates both quantities, and writes the movement pair, or writes nothing.
- A page the administrator can fill without a round trip per keystroke.
- A `TransferId` a report row can show, without a new aggregate table.

**Non-Goals:**

- A transfer document entity, approval step, or in-progress draft.
- Changing the in-memory paging of the existing stock screen.
- Translating older movement type names in Excel (`Sale`, `Return`, `Adjustment`, `Import` stay as they are).

## Decisions

### Decision 1: One nullable `TransferId` on `InventoryMovement`

- **What**: Add `MovementType.Transfer = 5` and a nullable `TransferId` (uuid). Every movement created by one commit shares a new guid. No `Transfer` table.
- **Why**: The pair is recoverable by `TransferId` plus product. Sale and return already hang off optional foreign keys on the same row. A header table would add a migration, a repository, and a screen the administrator did not ask for.
- **Alternative**: Two adjustments whose reason text mentions the other POS. Rejected because history and the report could not tell a correction from a move.
- **Alternative**: A parent `StockTransfer` with lines. Rejected for this scale; `TransferId` is the link the report column needs.

### Decision 2: Dedicated paged source query, existing stock query for destination membership

- **What**: `GET /api/inventory/transfer-source?pointOfSaleId&page&pageSize` returns active origin rows with `Quantity > 0`, page size clamped to 50, ordered by SKU, with `totalCount`. The UI requests page 1, then the remaining pages, and only then enables the table. Destination "not assigned" uses the existing stock endpoint (`IsActive` rows, including quantity 0), also walked page by page. A product is counted as a new assignment when its id is absent from that set.
- **Why**: The source list must omit zeros and stay within the page cap. Reusing the stock endpoint for the destination avoids a second assignment API; inactive rows are already hidden there, which matches reactivation counting as an assignment.
- **Alternative**: One unpaged payload. Rejected because list responses are capped at 50.
- **Trade-off**: Up to about 10 requests per POS at 500 products. Acceptable for 2–3 concurrent users. The local name/SKU filter runs only after the origin pages are all loaded, so it cannot hide a product that has not arrived yet.

### Decision 3: Commit in the inventory service, in one transaction, with origin locks

- **What**: `POST /api/inventory/transfers` body is `originPointOfSaleId`, `destinationPointOfSaleId`, optional `note`, and `lines` of `productId` plus `quantity`. FluentValidation rejects a non-positive page-unrelated shape: missing ids, duplicate `productId`, quantity &lt; 0. The service drops lines with quantity 0. If none remain, it returns 400 `"No hay productos que trasladar"` before opening the transaction.
- **What**: Inside the transaction, lock origin inventory rows `FOR UPDATE` in `ProductId` order, then destination rows in the same order. Re-read quantities. If any requested quantity is greater than the locked origin quantity, roll back and return 400 `"El stock de '{SKU}' en origen ya no alcanza (disponible: {actual}, solicitado: {pedido})"`. The same call creates or reactivates the destination row (same rules as assignment: one row per product and POS, set `IsActive` true) and only then adds quantity. Do not call the existing bulk-assign method; it opens its own transaction.
- **Why**: The spec forbids a partial apply. Locking the origin rows makes the check and the update one critical section against a sale. Ordering by product id keeps two transfers from deadlocking each other.
- **Alternative**: Optimistic check without locks, as adjustment does today. Rejected because a concurrent sale could commit between the check and the write and drive stock negative, which this codebase forbids.

### Decision 4: Reason text is computed, note is a suffix

- **What**: Origin reason `Traslado a {destination name}`. Destination reason `Traslado desde {origin name}`. If `note` is non-empty after trim, append ` — {note}` to both. Reject when either string would exceed 500 characters: `"El motivo supera 500 caracteres"`. POS names are already limited to 100 characters, so the fixed prefix always fits and the note is the only variable that can overflow.
- **Why**: `Reason` is the field history already shows. A separate note column would not appear until every history and export query learned it.

### Decision 5: Administrator route beside adjust

- **What**: Page `/inventory/transfer`, lazy route in the same administrator group as `/inventory/adjust`. Button on the stock page next to "Ajustar". Operators hitting the URL use the existing admin-route redirect. State is a map of product id to quantity, default 0. "Mover todo el stock" and "Poner a cero" write that map for every loaded id, not only visible rows. The confirm dialog reads the map (quantities &gt; 0), sums units, and counts ids missing from the destination set.
- **Why**: Matches adjust/import. The map is the source of truth so a filter cannot drop a quantity on submit.

### Decision 6: Spanish label only for the new type

- **What**: History `MOVEMENT_TYPE_LABELS` maps `Transfer` to `Traslado`. Report detail column Tipo does the same. Excel Tipo writes `Traslado` only when `MovementType` is `Transfer`; other types keep `ToString()`. Detail API `movementTypeName` stays `Transfer` via the existing enum name. Detail DTO, history DTO, and the Excel sheet gain `transferId` / column `Traslado`.
- **Why**: The screen copy is Spanish. The API name stays consistent with `Sale` and `Adjustment`. Localizing every old Excel type is out of scope.

```mermaid
sequenceDiagram
  participant Admin
  participant UI
  participant API
  participant DB
  Admin->>UI: Origen y destino
  UI->>API: GET transfer-source pagina a pagina
  API->>DB: Activos con cantidad mayor que 0
  UI->>API: GET stock del destino pagina a pagina
  Admin->>UI: Cantidades y confirmar
  UI->>API: POST transfers
  API->>DB: BEGIN y bloquear filas de origen
  alt alguna linea no cabe
    API->>DB: ROLLBACK
    API-->>UI: 400 y nada persistido
  else cabe
    API->>DB: Asignar o sumar destino y dos movimientos
    API->>DB: COMMIT
    API-->>UI: transferId
  end
```

## Risks / Trade-offs

- [Stale quantities on screen] → The commit re-reads under the origin lock and rejects the whole transfer. The UI shows the API error and reloads the origin list.
- [Destination stock load is a second full walk] → About 500 rows in pages of 50, only to build an id set. No new endpoint. If that walk fails, the confirm button stays disabled so the assignment count cannot be wrong.
- [Excel consumers that assume 12 detail columns] → The new column is last (`Traslado`), so existing columns keep their order. Update the export tests that assert the header list.
- [Enum value 5 shipped with no rows, then rolled back] → Unused integer. The column drop is the rollback. Do not reuse 5 for another type later if any `Transfer` row was written.

## Migration Plan

1. EF Core migration: nullable `TransferId` on `InventoryMovements` and an index on `TransferId`. `MovementType` is stored as int; no data backfill.
2. Deploy API and frontend together. Old clients ignore the new JSON field. New clients need the new endpoints.
3. Rollback: deploy the previous build, then drop `TransferId` if no transfer rows must be kept. Rows with type 5 would show as an unknown label on an old UI, so roll back only before administrators use the screen, or keep the column.

## Open Questions

None. Remaining choices (lock order, no header table, page size 50, note inside `Reason`) are fixed above and in the delta specs.
