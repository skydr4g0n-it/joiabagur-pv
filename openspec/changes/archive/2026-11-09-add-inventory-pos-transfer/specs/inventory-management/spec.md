# Spec Delta

## ADDED Requirements

### Requirement: Transferable origin stock

The system SHALL let an administrator list active inventory at an active origin point of sale with quantity greater than 0. Each page SHALL contain at most 50 items and SHALL include SKU, product name, product id, and current quantity.

#### Scenario: List products that can move

- **GIVEN** an active origin point of sale has products with quantity 12, 3, and 0
- **WHEN** an administrator requests the transferable stock for that point of sale
- **THEN** the response includes the products with quantity 12 and 3
- **AND** omits the product with quantity 0
- **AND** returns at most 50 items on the requested page together with the total count

#### Scenario: Reject an inactive origin

- **GIVEN** the origin point of sale is inactive
- **WHEN** an administrator requests its transferable stock
- **THEN** the system returns HTTP 400
- **AND** the error is "El punto de venta no está activo"

#### Scenario: Operator cannot list transferable stock

- **GIVEN** the caller is an operator
- **WHEN** the operator requests transferable stock
- **THEN** the system returns HTTP 403

### Requirement: Transfer quantity editing

The system SHALL load every page of transferable origin stock before editing. The administrator SHALL filter that loaded list locally by product name or SKU. Each quantity to move SHALL start at 0 and SHALL be an integer from 0 through the displayed origin quantity.

#### Scenario: Local filter hides rows only

- **GIVEN** the origin list is fully loaded
- **WHEN** the administrator types a name or SKU in the search box
- **THEN** the table shows only products whose name or SKU contains that text
- **AND** hidden products keep the quantity to move already entered

#### Scenario: Reject a quantity above origin stock in the form

- **GIVEN** a product shows origin quantity 4
- **WHEN** the administrator enters 5 as the quantity to move
- **THEN** the form rejects the value
- **AND** does not include that value in a commit

### Requirement: Fill or clear every transfer quantity

The system SHALL provide "Mover todo el stock" and "Poner a cero". Both actions SHALL apply to every loaded origin product, including products hidden by the local filter.

#### Scenario: Fill every row with origin stock

- **GIVEN** some products are hidden by the local filter and their quantity to move is 0
- **WHEN** the administrator chooses "Mover todo el stock"
- **THEN** every loaded product, including hidden ones, has quantity to move equal to its origin quantity

#### Scenario: Clear every row

- **GIVEN** one or more products have a quantity to move greater than 0, including products hidden by the filter
- **WHEN** the administrator chooses "Poner a cero"
- **THEN** every loaded product has quantity to move 0

### Requirement: Transfer confirmation summary

The system SHALL commit a transfer only after the administrator confirms a summary of products with quantity greater than 0, the sum of those quantities, and how many of those products are not actively assigned at the destination.

#### Scenario: Confirm before any stock changes

- **GIVEN** the administrator has entered quantities greater than 0
- **WHEN** the administrator asks to apply the transfer
- **THEN** the system shows that summary
- **AND** stock is unchanged until the administrator confirms

#### Scenario: Dismiss leaves stock unchanged

- **GIVEN** the confirmation summary is open
- **WHEN** the administrator dismisses it
- **THEN** no stock and no inventory movement changes

### Requirement: Atomic transfer between points of sale

The system SHALL apply a confirmed transfer in one transaction from an active origin to a different active destination. Lines with quantity 0 SHALL NOT change stock. If any line requests more than the origin quantity at commit time, the system SHALL apply no line.

#### Scenario: Move selected quantities

- **GIVEN** origin quantity is 12 for product A and 3 for product B
- **AND** the confirmed request moves 5 of A and 0 of B
- **WHEN** the transfer commits
- **THEN** origin quantity of A is 7 and destination quantity of A increases by 5
- **AND** product B quantities are unchanged
- **AND** the origin assignment of A stays active

#### Scenario: Reject the same point of sale

- **GIVEN** origin and destination are the same point of sale
- **WHEN** the administrator submits the transfer
- **THEN** the system returns HTTP 400 with "El origen y el destino deben ser distintos"
- **AND** stock is unchanged

#### Scenario: Reject an inactive destination

- **GIVEN** the destination point of sale is inactive
- **WHEN** the administrator submits the transfer
- **THEN** the system returns HTTP 400 with "El punto de venta no está activo"
- **AND** stock is unchanged

#### Scenario: Reject when nothing will move

- **GIVEN** every submitted quantity is 0
- **WHEN** the administrator submits the transfer
- **THEN** the system returns HTTP 400 with "No hay productos que trasladar"
- **AND** creates no inventory movement

#### Scenario: Reject the whole transfer when origin stock no longer covers a line

- **GIVEN** the form showed quantity 10 for a product
- **AND** origin quantity is 4 when the transfer commits
- **AND** another product in the same request would still fit
- **WHEN** the administrator confirms a request of 10 for the short product
- **THEN** the system returns HTTP 400 naming that SKU, the available quantity, and the requested quantity
- **AND** neither product changes stock or movements

#### Scenario: Operator cannot commit a transfer

- **GIVEN** the caller is an operator
- **WHEN** the operator submits a transfer
- **THEN** the system returns HTTP 403
- **AND** stock is unchanged

### Requirement: Assign the product at the destination

When a moved quantity is greater than 0 and the destination has no active inventory for that product, the system SHALL assign the product at the destination and then add the quantity. An existing inactive inventory row for that product and destination SHALL be reactivated. The system SHALL NOT create a second inventory row for the same product and point of sale.

#### Scenario: Create destination inventory

- **GIVEN** the product has no inventory row at the destination
- **AND** the confirmed quantity to move is 5
- **WHEN** the transfer commits
- **THEN** the destination has an active inventory row with quantity 5
- **AND** the product is visible to operators of that point of sale

#### Scenario: Reactivate an unassigned destination row

- **GIVEN** the destination inventory row exists with IsActive false and quantity 0
- **AND** the confirmed quantity to move is 2
- **WHEN** the transfer commits
- **THEN** that same row is active with quantity 2

#### Scenario: Add to an existing destination assignment

- **GIVEN** the destination already has an active quantity of 4
- **AND** the confirmed quantity to move is 2
- **WHEN** the transfer commits
- **THEN** the destination quantity is 6
- **AND** no additional inventory row is created

### Requirement: Paired transfer movements

For each product with a moved quantity greater than 0, the system SHALL write two movements of type Transfer that share one transfer identifier for the whole operation: a negative change at the origin and an equal positive change at the destination.

#### Scenario: Record the pair

- **GIVEN** a confirmed move of 5 units
- **WHEN** the transfer commits
- **THEN** the origin movement has QuantityChange -5 and type Transfer
- **AND** the destination movement has QuantityChange 5 and type Transfer
- **AND** both movements store the same transfer identifier, the same user, and QuantityBefore and QuantityAfter for their own inventory

### Requirement: Transfer movement reason

The origin reason SHALL be "Traslado a {destination name}". The destination reason SHALL be "Traslado desde {origin name}". An optional note SHALL be appended as " — {note}" only when each resulting reason is at most 500 characters. Movement history SHALL show type Transfer as "Traslado".

#### Scenario: Store the optional note

- **GIVEN** the administrator entered a note that keeps both reasons within 500 characters
- **WHEN** the transfer commits
- **THEN** both reasons end with " — " and that note

#### Scenario: Reject a note that does not fit

- **GIVEN** appending the note would make a reason longer than 500 characters
- **WHEN** the administrator submits the transfer
- **THEN** the system returns HTTP 400 with "El motivo supera 500 caracteres"
- **AND** stock is unchanged

#### Scenario: History shows Traslado

- **GIVEN** a transfer movement exists
- **WHEN** an administrator opens the inventory movement history
- **THEN** that movement's type is shown as "Traslado"
- **AND** the reason names the other point of sale
