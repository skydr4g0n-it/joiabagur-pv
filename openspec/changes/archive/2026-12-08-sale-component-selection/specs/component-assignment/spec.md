# Spec Delta

## MODIFIED Requirements

### Requirement: Component Assignment Real-Time Totals
The system SHALL calculate and display TotalCostPrice and TotalSalePrice in real-time based on component assignments: TotalCostPrice = SUM(CostPrice * Quantity), TotalSalePrice = SUM(SalePrice * Quantity). Assignments whose component kind is Hilo, Cadena, or Aros SHALL be excluded from both sums.

#### Scenario: Calculate totals with multiple components
- **WHEN** a product has components: Oro (qty 3, cost 150, sale 200) and Trabajo (qty 1, cost 50, sale 50)
- **THEN** TotalCostPrice = (3 * 150) + (1 * 50) = 500
- **AND** TotalSalePrice = (3 * 200) + (1 * 50) = 650
- **AND** totals update immediately when any value changes

#### Scenario: Totals with no components
- **WHEN** a product has no component assignments
- **THEN** totals are not displayed or shown as 0

#### Scenario: Thread, chain, and aros do not change the suggested total
- **GIVEN** a product whose other assignments sum to TotalSalePrice 100 and TotalCostPrice 40
- **AND** a Cadena assignment and an Aros assignment, each with quantity 1, cost 10, and sale 80
- **WHEN** the totals are calculated
- **THEN** TotalSalePrice remains 100
- **AND** TotalCostPrice remains 40

## ADDED Requirements

### Requirement: Default thread or chain
The system SHALL let an administrator mark at most one default component on a product. A pulsera accepts only an assigned Hilo, a colgante only an assigned Cadena, and a pendientes only an assigned Aros. Any other piece type SHALL NOT store a default.

#### Scenario: Mark the default thread on a bracelet
- **GIVEN** an authenticated administrator
- **AND** a product whose piece type is pulsera
- **AND** two assigned components of kind Hilo
- **WHEN** the administrator marks one of them as the default
- **THEN** that assignment is the default
- **AND** the other Hilo assignment is not the default

#### Scenario: Reject a chain as the default of a bracelet
- **GIVEN** a product whose piece type is pulsera
- **AND** an assigned component of kind Cadena
- **WHEN** an administrator marks that Cadena as the default
- **THEN** the system rejects the save
- **AND** the product has no default

#### Scenario: Mark the default aros on earrings
- **GIVEN** a product whose piece type is pendientes
- **AND** two assigned components of kind Aros
- **WHEN** an administrator marks one of them as the default
- **THEN** that assignment is the default
- **AND** the other Aros assignment is not the default

#### Scenario: Other piece types have no default
- **GIVEN** a product whose piece type is anillo
- **AND** an assigned component of kind Hilo
- **WHEN** an administrator marks that Hilo as the default
- **THEN** the system rejects the save

#### Scenario: Removing the default assignment clears it
- **GIVEN** a pulsera whose default is an assigned Hilo
- **WHEN** an administrator removes that assignment
- **THEN** the product has no default thread

### Requirement: Default finding from classification review
The classification review screen SHALL offer Aros as a tag picker of active components of that kind, the same way it offers Cadena and Hilo. On accept, the first id in the matching list SHALL be the product default: Hilo for pulsera, Cadena for colgante, and Aros for pendientes. The system SHALL NOT create an Aros component from free text.

#### Scenario: First aros on earrings becomes the default
- **GIVEN** a product whose piece type is pendientes
- **AND** the review list of Aros is short aros, then long aros
- **WHEN** an administrator accepts the classification
- **THEN** the short aros assignment is the default
- **AND** the long aros assignment is not the default

#### Scenario: Aros are rejected on a ring
- **GIVEN** a product whose piece type is anillo
- **WHEN** an administrator accepts a classification that includes an Aros component
- **THEN** the system rejects the accept
- **AND** no Aros assignment is stored
