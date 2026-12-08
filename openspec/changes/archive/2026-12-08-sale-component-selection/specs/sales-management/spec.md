# Spec Delta

## ADDED Requirements

### Requirement: In-stock finding options
When `AllowComponentSelection` is true, a pulsera SHALL offer each active assigned Hilo with quantity greater than 0, a colgante SHALL offer each active assigned Cadena with quantity greater than 0, and a pendientes SHALL offer each active assigned Aros with quantity greater than 0. Each offer SHALL include an option to sell with no component.

#### Scenario: Earrings list in-stock aros and the empty option
- **GIVEN** a point of sale with `AllowComponentSelection` true
- **AND** a pendientes whose default Aros has quantity 2
- **AND** another assigned Aros has quantity 0
- **WHEN** an operator prepares a sale of that pendientes
- **THEN** the choices are the default Aros and the option to sell without aros
- **AND** the Aros with quantity 0 is absent

#### Scenario: Bracelet lists in-stock threads and the empty option
- **GIVEN** a point of sale with `AllowComponentSelection` true
- **AND** a pulsera whose default Hilo has quantity 2 at that point of sale
- **AND** another assigned Hilo has quantity 0
- **WHEN** an operator prepares a sale of that pulsera at that point of sale
- **THEN** the choices are the default Hilo and the option to sell without a thread
- **AND** the Hilo with quantity 0 is absent

### Requirement: Initial thread or chain choice
The initial choice SHALL be the product default when that component is offered. Otherwise the initial choice SHALL be no component.

#### Scenario: Default in stock is selected
- **GIVEN** a pulsera whose default Hilo is offered for the point of sale
- **WHEN** an operator prepares the sale
- **THEN** that Hilo is the selected choice

#### Scenario: Default out of stock starts without a component
- **GIVEN** a colgante whose default Cadena has quantity 0
- **AND** another assigned Cadena has quantity 1 at a point of sale with `AllowComponentSelection` true
- **WHEN** an operator prepares a sale of that colgante
- **THEN** the option without a chain is selected

### Requirement: Sale line without a component choice
The sale line SHALL have no component choice when `AllowComponentSelection` is false, when the piece type is not pulsera, colgante, or pendientes, or when no matching component has quantity greater than 0. The price before a manual edit SHALL then be the official product price.

#### Scenario: No in-stock component hides the choice
- **GIVEN** a point of sale with `AllowComponentSelection` true
- **AND** every assigned Cadena for a colgante has quantity 0
- **WHEN** an operator prepares a sale of that colgante
- **THEN** the sale line has no component choice
- **AND** the charged price before any manual edit is the official product price

#### Scenario: Flag off hides the choice
- **GIVEN** a point of sale with `AllowComponentSelection` false
- **AND** a pulsera with an assigned Hilo of quantity 5
- **WHEN** an operator prepares a sale at that point of sale
- **THEN** the sale line has no component choice

### Requirement: Sale without selection uses the associated finding
When `AllowComponentSelection` is false, a pulsera, colgante, or pendientes SHALL charge the official price and decrement its associated finding with the product. That finding is the only component of the matching kind, or the default when several are assigned. The sale SHALL store it with delta 0. A return SHALL restore it. A product with none SHALL change only product stock.

#### Scenario: The only thread is consumed without a selector
- **GIVEN** a point of sale with `AllowComponentSelection` false
- **AND** a pulsera with one assigned Hilo that is not marked default and has quantity 5
- **AND** the official price is 25.00
- **WHEN** an operator sells 2 units
- **THEN** the sale price is 25.00
- **AND** the sale stores that Hilo and delta 0.00
- **AND** the Hilo quantity becomes 3
- **AND** the product quantity decreases by 2

#### Scenario: Several chains use the default
- **GIVEN** a point of sale with `AllowComponentSelection` false
- **AND** a colgante with two assigned Cadenas, one of them marked default
- **WHEN** an operator sells 1 unit and the default has quantity
- **THEN** the sale stores the default Cadena and delta 0.00
- **AND** only the default Cadena quantity decreases by 1

#### Scenario: Several findings and no default are rejected
- **GIVEN** a point of sale with `AllowComponentSelection` false
- **AND** a colgante named Colgante X with two assigned Cadenas and no default
- **WHEN** an operator sells it
- **THEN** the system returns 400 Bad Request with "El producto 'Colgante X' tiene más de un componente de tipo Cadena y ninguno está marcado como predeterminado."
- **AND** product stock and component stock stay unchanged

#### Scenario: Short component stock names the component
- **GIVEN** a point of sale with `AllowComponentSelection` false
- **AND** the associated Hilo "Hilo rojo" has quantity 1
- **WHEN** an operator sells 2 pulseras
- **THEN** the system returns 400 Bad Request with "Stock insuficiente de 'Hilo rojo'. Disponible: 1, Solicitado: 2."
- **AND** product stock and component stock stay unchanged

#### Scenario: A return restores the associated finding
- **GIVEN** a sale made with selection off that stored Hilo "Hilo rojo" for 2 units
- **WHEN** a user returns 1 unit
- **THEN** the product quantity increases by 1
- **AND** "Hilo rojo" quantity increases by 1

### Requirement: Sale price uses the finding sale-price delta
The price before a manual edit SHALL be the official price plus a delta rounded to 2 decimal places. Delta SHALL be the selected master sale price minus the default master sale price. A null sale price counts as 0. No component SHALL subtract the default sale price. A hidden choice SHALL keep the official price. The system SHALL reject a result that is not greater than 0 and SHALL store the component and the delta. A later sale-price edit SHALL NOT change the stored delta.

#### Scenario: Default chain leaves the official price unchanged
- **GIVEN** a colgante whose official price is 100.00
- **AND** default Cadena A has master sale price 10.00
- **WHEN** the operator sells it with Cadena A and does not edit the price
- **THEN** the sale price is 100.00
- **AND** `PriceWasOverridden` is false
- **AND** the sale stores Cadena A and delta 0.00

#### Scenario: A dearer chain adds the difference
- **GIVEN** the same colgante and default Cadena A at 10.00
- **AND** Cadena B has master sale price 20.00
- **WHEN** the operator selects Cadena B and does not edit the price
- **THEN** the sale price is 110.00
- **AND** the sale stores Cadena B and delta 10.00

#### Scenario: A cheaper chain subtracts the difference
- **GIVEN** the same colgante and default Cadena A at 10.00
- **AND** Cadena C has master sale price 5.00
- **WHEN** the operator selects Cadena C and does not edit the price
- **THEN** the sale price is 95.00
- **AND** the sale stores delta -5.00

#### Scenario: Selling without a chain subtracts the default
- **GIVEN** the same colgante and default Cadena A at 10.00
- **WHEN** the operator chooses to sell without a chain and does not edit the price
- **THEN** the sale price is 90.00
- **AND** the sale stores no component and delta -10.00

#### Scenario: Reject a non-positive result
- **GIVEN** a product whose official price is 5.00
- **AND** a default whose master sale price is 10.00
- **WHEN** the operator sells without that component
- **THEN** the system returns 400 Bad Request
- **AND** creates no sale and no stock movement

#### Scenario: Stored delta survives a later sale-price edit
- **GIVEN** a completed sale that stored delta 10.00
- **WHEN** an administrator changes that component's sale price
- **THEN** the sale still shows delta 10.00

### Requirement: Manual price edit uses the finding price as its base
When `AllowManualPriceEdit` is true, an explicit price equal to the official price plus the delta SHALL NOT be an override. An explicit price different from that base SHALL set `PriceWasOverridden` true and `OriginalProductPrice` to the official product price. When `AllowManualPriceEdit` is false, an explicit price SHALL still be rejected.

#### Scenario: Edited price above the finding price is an override
- **GIVEN** a point of sale with `AllowManualPriceEdit` true and `AllowComponentSelection` true
- **AND** the price before a manual edit is 110.00 and the official price is 100.00
- **WHEN** the operator submits price 120.00
- **THEN** the sale price is 120.00
- **AND** `PriceWasOverridden` is true
- **AND** `OriginalProductPrice` is 100.00

#### Scenario: Submitting the finding price is not an override
- **GIVEN** a point of sale with `AllowManualPriceEdit` true
- **AND** the price before a manual edit is 110.00
- **WHEN** the operator submits price 110.00
- **THEN** `PriceWasOverridden` is false
- **AND** `OriginalProductPrice` is null

#### Scenario: Explicit price stays rejected when manual edit is off
- **GIVEN** a point of sale with `AllowManualPriceEdit` false and `AllowComponentSelection` true
- **WHEN** the operator submits an explicit price together with a component
- **THEN** the system returns 400 Bad Request
- **AND** creates no sale

### Requirement: Chosen component stock follows the sale
A sale that stores a component SHALL decrement that component's inventory at the same point of sale by the sale quantity, in the same transaction as the product stock movement. One product unit SHALL consume one component unit. The system SHALL reject the sale when the component is missing, inactive, of the wrong kind for the piece, unassigned, or short of quantity. A line with no component SHALL NOT change component stock.

#### Scenario: Two pendants consume two chains
- **GIVEN** a Cadena with quantity 5 at the point of sale
- **WHEN** a sale of 2 colgantes selects that Cadena and product stock is sufficient
- **THEN** the Cadena quantity becomes 3
- **AND** the product quantity decreases by 2
- **AND** both movements commit together

#### Scenario: Insufficient component stock rejects the sale
- **GIVEN** a Hilo with quantity 1
- **WHEN** a sale of 2 pulseras selects that Hilo
- **THEN** the system returns 400 Bad Request
- **AND** product stock and component stock stay unchanged

#### Scenario: Wrong kind is rejected
- **GIVEN** a pulsera
- **WHEN** the sale request selects a component of kind Cadena
- **THEN** the system returns 400 Bad Request
- **AND** creates no sale

### Requirement: Bulk checkout includes component selection
Each bulk sale line SHALL carry the same component choice as a single sale. Component stock movements SHALL commit with the bulk transaction and SHALL roll back when any line fails.

#### Scenario: One short component rolls back the bulk checkout
- **GIVEN** a bulk request with two lines at the same point of sale
- **AND** the second line selects a component whose quantity is less than the line quantity
- **WHEN** the user submits the checkout
- **THEN** the system persists no sale, no product movement, and no component movement
