# Spec Delta

## MODIFIED Requirements

### Requirement: Per-Line Stock Revalidation in Cart
The frontend SHALL revalidate stock for each cart line against the selected point of sale before allowing checkout. A line that stores a component SHALL also revalidate that component's quantity at the same point of sale.

#### Scenario: Stock insufficient for one or more lines
- **WHEN** revalidation detects `quantity > available stock` for any line
- **THEN** frontend marks affected lines as insufficient stock
- **AND** disables the checkout action
- **AND** communicates which lines must be removed before retrying

#### Scenario: Component stock insufficient for one line
- **GIVEN** a cart line for 2 colgantes that stores a Cadena
- **WHEN** that Cadena has quantity 1 at the cart point of sale
- **THEN** the frontend marks that line as insufficient component stock
- **AND** disables the checkout action

## ADDED Requirements

### Requirement: Cart line stores the thread or chain choice
The cart SHALL store, for each pulsera, colgante, or pendientes line at a point of sale with `AllowComponentSelection` true, either a component id or the explicit choice of no component, whenever at least one matching component has quantity greater than 0. The line price SHALL show the official price plus the sale-price delta. Changing the choice SHALL update the line price before checkout.

#### Scenario: Adding a pendant stores the default chain at the official price
- **GIVEN** an empty cart
- **AND** a point of sale with `AllowComponentSelection` true
- **AND** a colgante whose official price is 100.00 and whose default Cadena has master sale price 10.00 and quantity greater than 0
- **WHEN** the operator adds one unit of that colgante
- **THEN** the cart line stores that Cadena
- **AND** the line price is 100.00

#### Scenario: Choosing no chain subtracts the default sale price
- **GIVEN** a cart line for that colgante
- **WHEN** the operator chooses to sell without a chain
- **THEN** the line stores no component
- **AND** the line price is 90.00

#### Scenario: A dearer chain raises the line price
- **GIVEN** that colgante and another in-stock Cadena whose master sale price is 20.00
- **WHEN** the operator selects that Cadena
- **THEN** the line price is 110.00

#### Scenario: A point of sale with the flag off has no selector
- **GIVEN** a point of sale with `AllowComponentSelection` false
- **AND** a colgante whose official price is 30.00 and whose only Cadena has stock
- **WHEN** the operator adds that colgante
- **THEN** the cart line shows no component selector
- **AND** the line price is 30.00
