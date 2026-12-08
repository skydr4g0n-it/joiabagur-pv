# component-inventory Specification

## Purpose

Track Hilo, Cadena, and Aros stock separately from product stock, at every point of sale, including the movements created by adjustments, sales, returns, and product transfers.

## Requirements

### Requirement: Component stock assignment
The system SHALL let an administrator assign an active Hilo, Cadena, or Aros component to any point of sale, including one with `AllowComponentSelection` false, creating one inventory row with quantity 0. The same component and point of sale SHALL have at most one row.

#### Scenario: Assign a chain when selection is off
- **GIVEN** an authenticated administrator
- **AND** a point of sale with `AllowComponentSelection` false
- **AND** an active component of kind Cadena
- **WHEN** the administrator assigns that component to the point of sale
- **THEN** the system stores an active inventory row with quantity 0

#### Scenario: Reject a second assignment
- **GIVEN** an active inventory row for a component at a point of sale
- **WHEN** an administrator assigns that same pair again
- **THEN** the system rejects the request
- **AND** the existing quantity stays unchanged

#### Scenario: Reject a component that is not a finding
- **GIVEN** an active component whose kind is Material, Piedra, or Otros
- **WHEN** an administrator assigns it to component inventory
- **THEN** the system rejects the request

#### Scenario: Operator cannot assign component stock
- **GIVEN** an authenticated operator
- **WHEN** the operator calls the component-inventory assignment endpoint
- **THEN** the system returns 403 Forbidden

### Requirement: Component stock unassignment
The system SHALL let an administrator unassign a component from a point of sale by marking that inventory row inactive, and SHALL do so only when the quantity is 0.

#### Scenario: Unassign a zero-quantity row
- **GIVEN** an active component inventory row with quantity 0
- **WHEN** an administrator unassigns it
- **THEN** the row becomes inactive
- **AND** the row remains available for history

#### Scenario: Reject unassignment while quantity remains
- **GIVEN** an active component inventory row with quantity greater than 0
- **WHEN** an administrator unassigns it
- **THEN** the system rejects the request
- **AND** the row stays active with the same quantity

### Requirement: Component stock view
The system SHALL let an administrator list component inventory for one point of sale, including quantity 0. Each page SHALL contain at most 50 rows and SHALL include component description, kind, and quantity. An operator SHALL list only points of sale assigned to that operator.

#### Scenario: Administrator lists one point of sale
- **GIVEN** an authenticated administrator
- **AND** a point of sale with two component inventory rows
- **WHEN** the administrator requests that point of sale's component stock
- **THEN** the response lists both rows with description, kind, and quantity

#### Scenario: Operator lists an assigned point of sale
- **GIVEN** an operator assigned to point of sale A and not to point of sale B
- **WHEN** the operator requests component stock for A
- **THEN** the system returns A's rows
- **WHEN** the operator requests component stock for B
- **THEN** the system returns 403 Forbidden

### Requirement: Manual component stock adjustment
The system SHALL let an administrator submit integer deltas for component inventory at one point of sale, with one shared reason of 1 to 500 characters. A delta of 0 SHALL NOT be stored. The resulting quantity SHALL NOT be negative. The system SHALL apply the batch in one transaction and SHALL write one Adjustment movement per non-zero delta with quantity before, quantity after, and quantity change.

#### Scenario: Apply a positive and a negative delta
- **GIVEN** component A has quantity 2 and component B has quantity 0 at the same point of sale
- **WHEN** an administrator confirms delta +3 for A and delta +1 for B with reason "Recepción"
- **THEN** A has quantity 5 and B has quantity 1
- **AND** each line has one Adjustment movement recording before, after, and change

#### Scenario: Reject a delta that would go negative
- **GIVEN** a component inventory row with quantity 1
- **WHEN** an administrator submits delta -2 for that row
- **THEN** the system rejects the batch
- **AND** the quantity stays 1
- **AND** no Adjustment movement is written

#### Scenario: Ignore a zero delta
- **GIVEN** a loaded component inventory row
- **WHEN** the only submitted delta is 0
- **THEN** the system does not change quantity
- **AND** does not write a movement

### Requirement: Component stock never goes negative
The system SHALL reject any sale, return reversal, or adjustment that would make a component inventory quantity negative.

#### Scenario: Sale asks for more units than the component has
- **GIVEN** a Cadena inventory row with quantity 1 at the point of sale
- **WHEN** a sale of 2 colgantes selects that Cadena
- **THEN** the system rejects the sale
- **AND** the component quantity stays 1

### Requirement: Component movement history
The system SHALL list component inventory movements for an administrator, filtered by point of sale. When no date range is sent, the list SHALL cover the last 30 days. Each page SHALL contain at most 50 movements and SHALL include type, quantity change, quantity before, quantity after, reason, and the related sale or return when one exists.

#### Scenario: Default window is 30 days
- **GIVEN** one component movement dated 10 days ago and one dated 40 days ago
- **WHEN** an administrator requests movement history without dates
- **THEN** the response includes the movement from 10 days ago
- **AND** excludes the movement from 40 days ago