# Design

## Context

Product stock is `Inventory` plus `InventoryMovement`, one row per product and point of sale. `SalesService` and `GiftCardService` decrement that stock in the same database transaction as the sale. A return and a gift-card exchange call `InventoryService.CreateReturnMovementAsync`. Sale price resolution compares an optional request price with `Product.Price` and records `PriceWasOverridden` / `OriginalProductPrice` only when `PointOfSale.AllowManualPriceEdit` is true.

`ProductComponent.Kind` already has Cadena and Hilo. This change adds Aros. `Product.JewelryPieceType.Code` is `pulsera`, `colgante`, or `pendientes`. Assignment totals are `SUM(price * quantity)` over every assignment, in the API and again in the product form. See proposal.md for why the sale needs a separate component stock and price.

## Goals / Non-Goals

**Goals:**

- One price calculation shared by single sale, bulk checkout, and gift-card exchange.
- Component stock changes commit and roll back with the product stock change.
- Historical sales keep the delta that was applied.

**Non-Goals:**

- A shared inventory table for products and components.
- Excel import of component stock, a screen that transfers components on their own, and sales reports for components.
- Rewriting `Product.Price` when a master component changes.

## Decisions

### Separate component inventory tables

Add `ComponentInventory` (`ComponentId`, `PointOfSaleId`, `Quantity`, `IsActive`, unique on component + point of sale) and `ComponentInventoryMovement` (inventory id, type, signed change, before, after, reason, user, sale id, return id, transfer id, date). Reuse the existing movement types Sale, Return, Adjustment, and Transfer.

Alternative: nullable `ProductId` / `ComponentId` on `Inventory`. Rejected. Product import, transfer, and stock queries assume every row is a product. A discriminator would have to be added to all of those paths.

`AllowComponentSelection` does not gate inventory. An administrator can assign, view, adjust, and unassign Hilo, Cadena, and Aros at any point of sale. The flag only shows or hides the sale choice.

### Sale snapshot

Add nullable `Sale.ComponentId` and `Sale.ComponentPriceDelta` `decimal(18,2)`. No component with a zero delta stores both null, which is the flag-off sale. Choosing no component stores a null component id and the negative default sale price. The foreign key restricts deletion of a component that a sale or an inventory row still references. Deactivation stays the way a component leaves the catalog.

There is no `PriceModifier` column. The delta uses master `SalePrice` (`decimal(18,4)` today). Null sale price counts as 0. Do not use the assignment's override price: the dropdown lists inventory components, and the anchor is the default component's master sale price.

`ProductComponentKind.Aros = 6`. The master screen offers it next to Hilo and Cadena. Classification review offers an Aros tag field the same way as Cadena and Hilo, and does not create an Aros component from free text. On accept, the first Hilo, Cadena, or Aros in that field's list becomes `IsDefault` when the piece type is pulsera, colgante, or pendientes.

`ProductComponentAssignment.IsDefault` is a boolean. The service rejects a default unless the piece type and kind match (`pulsera` + Hilo, `colgante` + Cadena, `pendientes` + Aros) and clears any previous default on that product.

### Price resolution

Base price = official `Product.Price` + delta, rounded to 2 decimal places. Delta = selected master sale price − default master sale price. An explicit "sin componente" uses minus the default sale price. A null sale price counts as 0. When `AllowComponentSelection` is false, the server selects the associated finding, the delta is 0, and the price stays official. Reject the sale when the base is not greater than 0.

Colgante at 100 with default Cadena A at 10, Cadena B at 20, and Cadena C at 5: A stays 100, B becomes 110, C becomes 95, and no chain becomes 90.

- `AllowManualPriceEdit` false and the request contains a price: 400, same as today. The server writes the base.
- `AllowManualPriceEdit` true and the request price equals the base: store the base, `PriceWasOverridden` false, `OriginalProductPrice` null.
- `AllowManualPriceEdit` true and the request price differs from the base: store the request price, `PriceWasOverridden` true, `OriginalProductPrice` = official product price.

Put this in one application helper used by `SalesService` (single and bulk) and `GiftCardService` (each new exchange line).

A missing `componentId` means no component. The server checks the id only when it is present: flag on, piece type matches kind, component active, inventory row active at that point of sale, quantity covers the line. Wrong kind, unknown id, or short stock is 400 and writes nothing.

### Suggested product price

Exclude kinds Hilo, Cadena, and Aros in the assignment total query and in the product form's running total. The 10% warning reads that total, so it follows without a second rule. Sync from master may still copy cost and sale prices onto those assignments; they stay out of the sum.

### Sale and return flow

Component options for the sale UI come from a read of that point of sale's active component inventory (kind, quantity > 0, description, master sale price), plus the product's default id and piece type. The client builds the empty option only when the flag is on. A chosen finding sends `componentId`. The empty option sends `declinedFinding: true` and no component id. When the flag is off the client sends neither; the server resolves the associated finding, stores it with delta 0, and decrements it with the product. The associated finding is the only assignment of the matching kind, or the marked default when there are several. Several with no default is a 400 that names the product. The server repeats the stock checks on write.

```mermaid
sequenceDiagram
    participant UI as Sale UI
    participant API as Sales API
    participant Price as Price helper
    participant Stock as Product and component stock
    UI->>API: line with product, quantity, optional componentId, optional price
    API->>Price: official price, default sale price, selected sale price
    Price-->>API: base or override
    API->>Stock: validate product and component inside the transaction
    alt quantity covered and price greater than 0
        Stock-->>API: decrement both
        API-->>UI: sale id
    else short stock or invalid price
        Stock-->>API: roll back
        API-->>UI: 400
    end
```

Bulk checkout keeps one transaction and one idempotency body. `componentId` belongs to each line, so the existing "same key, different payload" check already sees a changed component.

Classic return reads `Sale.ComponentId` and `Sale.Quantity` returned, and calls a component return movement in the same transaction as `CreateReturnMovementAsync`. Gift-card exchange keeps grouping product stock by product. Component restoration stays per original sale, because two sales of the same colgante can store different chains. Each new exchange line uses the same helper and the same stock decrement.

```mermaid
sequenceDiagram
    participant UI as Exchange UI
    participant API as Gift card API
    participant Stock as Product and component stock
    UI->>API: original sales and new lines with optional componentId
    API->>Stock: restore product stock for the returned quantity
    API->>Stock: restore each original sale component by its own quantity
    API->>Stock: decrement the new product and its selected component
    alt every line valid
        Stock-->>API: commit
    else one line short
        Stock-->>API: roll back product and component
    end
```

### API and UI

- Component create/update and the master screen gain kind `Aros`. There is no price-modifier field.
- Assignment save/load and the product components section gain `isDefault`. Show the control for a pulsera's Hilo rows, a colgante's Cadena rows, and a pendientes' Aros rows.
- Point-of-sale create/update and the POS form gain `allowComponentSelection`, next to the existing manual-price flag.
- Sale, bulk line, and exchange new-line bodies gain optional `componentId` and `declinedFinding`. With the flag off the server ignores both and resolves the associated finding.
- Cart line state stores `componentId` when the operator picks a finding, `declinedFinding` for the empty option, and neither when the flag is off. The displayed unit price is the official price plus the delta, which is the official price when the flag is off.
- Admin inventory screen, under Inventario: pick a point of sale, list rows (page size at most 50), assign, unassign at quantity 0, adjust with one reason. Movement history defaults to 30 days. Operators can read stock for their own points of sale; assign and adjust stay administrator-only.
- Labels in Spanish: "Sin hilo" on a pulsera, "Sin cadena" on a colgante, "Sin aros" on a pendientes. Each stocked option shows the description and its master sale price. The line price shows the official price plus the delta.

### Product transfer

`InventoryService.TransferAsync` already moves product quantities in one transaction. For each product line, resolve the associated finding the same way as a sale with selection off and move that quantity. Sum quantities when several lines share one component. If origin component stock is short, roll back the whole transfer and return "No hay stock suficiente de '{component}' para trasladar '{product}'. Disponible: {available}, Solicitado: {requested}." When several lines share the component, name the component and the summed quantity: "No hay stock suficiente de '{component}'. Disponible: {available}, Solicitado: {requested}." Create or reactivate the destination component row the same way the product row is created. Write paired Transfer movements that share the product transfer id. The flag is not read.

### Docs

New stories `HU-EP8-007`, `HU-EP10-009`, `HU-EP2-008`, `HU-EP3-006`, and `HU-EP5-005`, linked from `Documentos/epicas.md`, using `Documentos/Procedimientos/Procedimiento-UserStories.md`. Update `Documentos/modelo-de-datos.md` with the columns and the two tables.

## Risks / Trade-offs

- [Two sales of one product used different chains] → Exchange and classic multi-sale returns restore component quantity per sale, not from the product-grouped movement.
- [Last component unit sold twice] → Validate again inside the sale transaction, the same way product stock does, and roll back both stocks.
- [Form total and API total diverge] → Exclude Hilo, Cadena, and Aros in both places, with a unit test on the sum and a component test on the form.
- [Several products in one transfer share a component] → Sum their quantities. On shortage, roll back and return the component name with disponible and solicitado.
- [Flag turned off while stock remains] → The selector disappears. Sales and returns still move the associated finding. Adjustment still works on existing rows.
- [Delta makes the price 0 or less] → The sale is rejected before any stock write.

## Migration Plan

1. EF migration: new columns with defaults (`AllowComponentSelection` false, `IsDefault` false, `ComponentPriceDelta` null) and the two empty tables. Add `Aros` as kind value 6. No price-modifier column.
2. Deploy API and frontend together. With the flag off, which is the default, a sale of a pulsera, colgante, or pendientes consumes the associated finding even when the client sends no component id.
3. Rollback before any component sale: drop the columns and tables. After a component sale exists, roll forward with a fix. Dropping the columns would detach those sales from the component they consumed.

## Open Questions

None. Behavior that would change a spec is already fixed in the delta specs.
