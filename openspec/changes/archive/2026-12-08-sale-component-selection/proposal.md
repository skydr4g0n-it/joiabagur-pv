# Proposal

## Why

Pulseras, colgantes, and pendientes are sold with a thread, a chain, or aros that changes the price and consumes its own stock. The catalog already classifies piece type and component kind, but the sale still charges the official product price and only moves product inventory.

## What Changes

- Add component kind `Aros` for pendientes. Pulsera uses Hilo, colgante uses Cadena, and pendientes uses Aros, with the same sale and stock rules.
- The charged price uses the component's existing sale price. There is no price-modifier field. Delta is the selected component's master sale price minus the default component's master sale price. A null sale price counts as 0. The default selection leaves the official price unchanged. Another component adds or subtracts the difference. Selling with no component subtracts the default sale price. Example: Colgante X at 100, default Cadena A at 10, Cadena B at 20, Cadena C at 5: A stays 100, B becomes 110, C becomes 95, and no chain becomes 90. The result is rounded to 2 decimal places and must be greater than 0.
- Exclude Hilo, Cadena, and Aros assignments from the suggested sale total and from the 10% official-price warning. There is no job that rewrites `Product.Price` when a master component price changes; the exclusion applies to that suggested total.
- Add `AllowComponentSelection` on the point of sale, default false, administrator-only. It is independent of `AllowManualPriceEdit`. It controls only the sale-time choice. Component inventory is managed for every point of sale.
- On sale and cart, when the flag is on, the piece is a pulsera, colgante, or pendientes, and at least one matching component assigned at that point of sale has quantity greater than 0, show those in-stock components plus an option to sell without one. Preselect the product default when it is in that list; otherwise preselect the option without a component.
- A sale with a chosen component decrements one component unit per product unit in the same transaction and stores the component and the delta applied. When the point of sale has selection off, the sale still charges the official price and decrements the associated finding: the only Hilo, Cadena, or Aros on the product, or the default when there is more than one. A return, including a gift-card exchange, restores that component. An explicit choice of no component does not change component stock.
- A product transfer moves the same quantity of that associated finding in the same transaction. If origin stock is short, nothing moves and the response names the component, the available quantity, and the requested quantity. If several findings exist and none is default, the sale or transfer is rejected and names the product.
- Document the behavior in new user stories linked from `Documentos/epicas.md`: `HU-EP8-007`, `HU-EP10-009`, `HU-EP2-008`, `HU-EP3-006`, and `HU-EP5-005`, following `Documentos/Procedimientos/Procedimiento-UserStories.md`. Update `Documentos/modelo-de-datos.md` for the new fields and inventory.

## Capabilities

### New Capabilities

- `component-inventory`: Per-point-of-sale stock of Hilo, Cadena, and Aros, with assignment, quantity view, manual adjustment, and movements caused by sales, returns, and product transfers. Assignment does not depend on `AllowComponentSelection`.

### Modified Capabilities

- `component-master`: Kind `Aros` for earring findings. No price-modifier field.
- `component-assignment`: A product can mark one default Hilo, Cadena, or Aros for pulsera, colgante, or pendientes. Those kinds stay out of the suggested sale total and the 10% warning.
- `point-of-sale-management`: Administrators configure `AllowComponentSelection` per point of sale. The flag controls the sale choice only.
- `sales-management`: Sale and bulk checkout resolve the finding, the sale-price delta, and component stock together.
- `frontend`: Cart lines carry the component choice and show the delta price, and revalidate component stock with product stock.
- `returns-management`: Returning a sale restores the component stock stored on that sale.
- `gift-cards`: Exchange restores each original sale's component and applies the same choice and delta to each new pulsera, colgante, or pendientes.
- `inventory-management`: A product transfer moves the associated finding with the product and returns a specific error when that stock is short or no default is marked.

## Impact

- Backend: `ProductComponent` kind `Aros`, `ProductComponentAssignment.IsDefault`, `PointOfSale.AllowComponentSelection`, `Sale` component and delta snapshot, new component inventory and movement entities, sales, returns, gift-card exchange, and product transfer.
- Frontend: component master and product assignment screens, point-of-sale form, manual sale, cart, and gift-card exchange.
- Docs: `Documentos/modelo-de-datos.md`, `Documentos/epicas.md`, and the five new historias above. User-facing copy stays in Spanish.

## Out of Scope

- Sales reports and component reports that count findings sold.
- Excel import of component stock, and a transfer screen that moves components by themselves.
- Piece types other than pulsera (Hilo), colgante (Cadena), and pendientes (Aros).
- Reusing or renaming `AllowManualPriceEdit`.
- Auto-creating Aros components from the classification vocabulary. The review screen still selects existing Aros the same way as Cadena and Hilo.
