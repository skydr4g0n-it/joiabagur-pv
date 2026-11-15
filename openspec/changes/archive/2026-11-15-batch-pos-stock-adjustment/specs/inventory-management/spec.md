# Spec Delta

## ADDED Requirements

### Requirement: Adjust page waits for a point of sale

The system SHALL show `/inventory/adjust` with no point of sale selected and SHALL NOT load inventory until the administrator selects one.

#### Scenario: Open the adjust page

- **GIVEN** an administrator opens `/inventory/adjust`
- **WHEN** the page finishes loading points of sale
- **THEN** the point of sale control has no selection
- **AND** the system has not requested that point of sale's inventory

#### Scenario: Change the selected point of sale

- **GIVEN** the administrator has loaded one point of sale and entered deltas or a reason
- **WHEN** the administrator selects a different point of sale
- **THEN** the page loads that point of sale's active assignments
- **AND** every delta is 0, the local filter is empty, and the reason is empty

### Requirement: Adjust page lists assigned stock

The system SHALL load every active inventory row for the selected point of sale, including quantity 0, before the administrator edits deltas.

#### Scenario: Include quantity zero

- **GIVEN** a point of sale has active products with quantity 12, 0, and 3
- **WHEN** the administrator selects that point of sale on `/inventory/adjust`
- **THEN** the loaded list contains the products with quantity 12, 0, and 3
- **AND** each delta starts at 0

### Requirement: Local filter on the adjust list

The system SHALL filter the loaded adjust list in the browser by product name or SKU. Hidden rows SHALL keep the delta already entered.

#### Scenario: Filter hides rows only

- **GIVEN** the adjust list is fully loaded
- **AND** one product has a non-zero delta
- **WHEN** the administrator types a name or SKU that hides that product
- **THEN** the table shows only products whose name or SKU contains that text
- **AND** the hidden product keeps its delta

### Requirement: Clear every adjust delta

The system SHALL provide a control that sets every loaded delta to 0, including products hidden by the local filter.

#### Scenario: Clear hidden deltas

- **GIVEN** a product hidden by the local filter has a non-zero delta
- **WHEN** the administrator clears every delta
- **THEN** every loaded product has delta 0, including the hidden product

### Requirement: Adjust deltas and one reason

The system SHALL treat each delta as an integer quantity change. A delta of 0 SHALL NOT be submitted. One reason SHALL apply to every submitted line and SHALL be required, with a maximum of 500 characters.

#### Scenario: Submit only non-zero deltas

- **GIVEN** product A has delta 2, product B has delta 0, and product C has delta -1
- **AND** the reason is non-empty and at most 500 characters
- **WHEN** the administrator confirms the batch
- **THEN** the request includes A and C and omits B
- **AND** the same reason is stored on each resulting movement

#### Scenario: Block an empty reason

- **GIVEN** at least one delta is non-zero
- **WHEN** the reason is empty or only whitespace
- **THEN** the form does not open confirmation
- **AND** no adjustment request is sent

### Requirement: Block a negative adjust result in the form

The system SHALL NOT open confirmation when any loaded delta would make that product's stock negative.

#### Scenario: Negative result on a hidden row

- **GIVEN** a product has quantity 3 and delta -5, including when the local filter hides that row
- **WHEN** the administrator tries to apply the adjustment
- **THEN** the form does not open confirmation
- **AND** no adjustment request is sent

### Requirement: Confirm a batch adjustment

The system SHALL commit a batch only after the administrator confirms a summary of how many products have a non-zero delta and the sum of those deltas. Dismissing the summary SHALL leave stock unchanged.

#### Scenario: Confirm before any stock changes

- **GIVEN** the administrator has entered at least one non-zero delta and a valid reason
- **AND** no loaded delta would make stock negative
- **WHEN** the administrator asks to apply the adjustment
- **THEN** the system shows the product count and the sum of the non-zero deltas
- **AND** stock is unchanged until the administrator confirms

#### Scenario: Dismiss leaves stock unchanged

- **GIVEN** the confirmation summary is open
- **WHEN** the administrator dismisses it
- **THEN** no stock and no inventory movement changes

#### Scenario: Success opens the stock view

- **GIVEN** the administrator confirms a valid batch
- **WHEN** the batch commits
- **THEN** the browser goes to the stock view

### Requirement: Atomic batch stock adjustment

The system SHALL apply a confirmed batch for one point of sale in one transaction. Each applied line SHALL update quantity and create one InventoryMovement of type Adjustment with the shared reason, QuantityBefore, QuantityAfter, and QuantityChange. Lines SHALL NOT create or reactivate an assignment.

#### Scenario: Apply several lines together

- **GIVEN** product A has quantity 10 and product B has quantity 4 at the same point of sale
- **AND** both are actively assigned
- **WHEN** an administrator commits a batch of +5 for A and -1 for B with reason "Conteo"
- **THEN** A has quantity 15 and B has quantity 3
- **AND** each line has one Adjustment movement with reason "Conteo"
- **AND** QuantityBefore, QuantityAfter, and QuantityChange match that line

#### Scenario: Reject the whole batch when one line would be negative

- **GIVEN** product A has quantity 10 and product B has quantity 2
- **WHEN** an administrator submits +1 for A and -5 for B in the same batch
- **THEN** the system returns HTTP 400 with "El stock no puede ser negativo"
- **AND** A and B keep their quantities
- **AND** the batch creates no InventoryMovement

#### Scenario: Reject the whole batch when one product is not assigned

- **GIVEN** product A is actively assigned and product B has no active inventory at that point of sale
- **WHEN** an administrator submits a non-zero delta for A and for B in the same batch
- **THEN** the system returns HTTP 400 with "El producto no está asignado a este punto de venta"
- **AND** product A quantity is unchanged
- **AND** the batch creates no InventoryMovement

#### Scenario: Reject an empty or zero-only batch

- **GIVEN** the request has no lines, or every line has quantity change 0
- **WHEN** an administrator submits the batch
- **THEN** the system returns HTTP 400
- **AND** stock and movements are unchanged

#### Scenario: Reject a duplicate product

- **GIVEN** the same product id appears on two lines
- **WHEN** an administrator submits the batch
- **THEN** the system returns HTTP 400
- **AND** stock and movements are unchanged

#### Scenario: Reject a missing or too long reason

- **GIVEN** a batch has at least one non-zero line
- **WHEN** the reason is empty or longer than 500 characters
- **THEN** the system returns HTTP 400
- **AND** stock and movements are unchanged

#### Scenario: Roll back when a line fails after validation

- **GIVEN** a batch has two valid lines
- **WHEN** applying the second line fails
- **THEN** the first line's quantity and movement are not kept

#### Scenario: Operator cannot commit a batch

- **GIVEN** the caller is an operator
- **WHEN** the operator submits a batch adjustment
- **THEN** the system returns HTTP 403
- **AND** stock is unchanged
