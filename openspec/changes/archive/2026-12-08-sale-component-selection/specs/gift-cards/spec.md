# Spec Delta

## MODIFIED Requirements

### Requirement: Gift card exchange records a return and new sales
The system SHALL exchange one or more linked product sales in a single request for one or more different products. Every new product SHALL differ from the product it replaces. It SHALL create returns and new product sales, keep returned products linked to the card, and require a return category. Each returned sale that stored a component SHALL restore that component by the returned quantity. Each new pulsera, colgante, or pendientes SHALL use the same component and price rules as a sale.

#### Scenario: Exchange writes a return and keeps both products linked
- **GIVEN** a product sale linked to a gift card
- **WHEN** the user exchanges it for a different product at the same POS within 30 days and selects a return category
- **THEN** the system creates a return of the original sale and a sale of the new product
- **AND** both products stay linked to the card

#### Scenario: Reject exchange of the same product
- **GIVEN** a product sale linked to a gift card
- **WHEN** the user submits an exchange whose only new product is that same product
- **THEN** the system rejects the request with 400 Bad Request

#### Scenario: Exchange multiple linked lines in one request
- **GIVEN** two product sales linked to the same gift card at POS A
- **WHEN** the user exchanges both for two different products in one request at POS A within 30 days and selects a return category
- **THEN** the system creates a return for each original sale and a sale for each new product
- **AND** all four products stay linked to the card through coverage history

#### Scenario: Exchange restores the chain that was sold
- **GIVEN** a colgante sale linked to a gift card that stored Cadena A
- **WHEN** the user exchanges that sale at the same point of sale
- **THEN** Cadena A's quantity at that point of sale increases by the returned quantity

#### Scenario: The replacement pendant selects a dearer chain
- **GIVEN** a point of sale with `AllowComponentSelection` true
- **AND** a new colgante whose official price is 100.00 and whose default Cadena has master sale price 10.00
- **AND** another in-stock Cadena has master sale price 20.00
- **WHEN** the user exchanges another product for that colgante and selects the dearer Cadena
- **THEN** the new sale price is 110.00
- **AND** that Cadena's quantity decreases by the new sale quantity
- **AND** the new sale stores that Cadena and delta 10.00

#### Scenario: Replacement without a chain subtracts the default
- **GIVEN** a point of sale with `AllowComponentSelection` true
- **AND** a pulsera whose official price is 25.00 and whose default Hilo has master sale price 4.00 and quantity greater than 0
- **WHEN** the user exchanges a product for that pulsera and chooses no thread
- **THEN** the new sale price is 21.00
- **AND** no Hilo quantity decreases
