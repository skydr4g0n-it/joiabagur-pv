# Spec Delta

## MODIFIED Requirements

### Requirement: Sales Authorization and Access Control

The system SHALL enforce role-based access and point-of-sale assignment restrictions for single sale creation and bulk sale creation. An administrator SHALL sell only at a point of sale that is active and has `AllowAdminSale = true`, without an assignment check. An operator SHALL sell only at an assigned active point of sale, whether or not `AllowAdminSale` is true.

#### Scenario: Operator creates sale at assigned POS only

- **GIVEN** an operator with an active assignment to an active point of sale
- **WHEN** the operator creates a single sale or a bulk sale at that point of sale
- **THEN** the system validates the operator is assigned via UserPointOfSale
- **AND** allows the sale
- **AND** returns 400 Bad Request with "El operador no está asignado a este punto de venta." if the operator is not assigned to that point of sale

#### Scenario: Operator sells at an inactive assigned point of sale

- **GIVEN** an operator assigned to a point of sale whose IsActive is false
- **WHEN** the operator creates a single sale or a bulk sale at that point of sale
- **THEN** the system returns 400 Bad Request
- **AND** the message is "El punto de venta no está activo."
- **AND** no sale is stored

#### Scenario: Operator sells when administrator sale is disabled

- **GIVEN** an operator assigned to an active point of sale with AllowAdminSale false
- **WHEN** the operator creates a single sale or a bulk sale at that point of sale
- **THEN** the system allows the sale

#### Scenario: Administrator creates sale at any POS

- **GIVEN** an active point of sale with AllowAdminSale true
- **WHEN** an authenticated administrator creates a single sale or a bulk sale at that point of sale
- **THEN** the system allows the sale without a UserPointOfSale check
- **AND** the administrator does not need an assignment to that point of sale

#### Scenario: Administrator creates sale at an ineligible point of sale

- **GIVEN** a point of sale that is inactive or has AllowAdminSale false
- **WHEN** an authenticated administrator creates a single sale or a bulk sale there
- **THEN** the system returns 400 Bad Request
- **AND** no sale is stored
- **AND** an inactive point of sale returns "El punto de venta no está activo."
- **AND** an active point of sale with AllowAdminSale false returns "Este punto de venta no está disponible para la venta del administrador."

#### Scenario: Operator views only assigned POS sales

- **GIVEN** an operator with assignments
- **WHEN** the operator requests sales history
- **THEN** the system filters results to UserPointOfSale assignments
- **AND** the operator cannot view sales from unassigned points of sale

## ADDED Requirements

### Requirement: Sales Registration Point Of Sale Selector

The sales registration screen SHALL list points of sale according to the signed-in role. The sales history filter SHALL keep listing the points of sale that role can already query.

#### Scenario: Administrator sees only eligible points of sale

- **GIVEN** an administrator and points of sale that are active with AllowAdminSale true, active with AllowAdminSale false, and inactive with AllowAdminSale true
- **WHEN** the administrator opens the sales registration screen
- **THEN** the point-of-sale dropdown lists only the active points of sale with AllowAdminSale true

#### Scenario: Operator sees assigned active points of sale

- **GIVEN** an operator assigned to an active point of sale with AllowAdminSale false and to an inactive point of sale
- **WHEN** the operator opens the sales registration screen
- **THEN** the dropdown includes the active assigned point of sale
- **AND** the dropdown excludes the inactive point of sale

#### Scenario: Sales history filter is unchanged

- **GIVEN** an administrator
- **WHEN** the administrator opens sales history
- **THEN** the point-of-sale filter still includes inactive points of sale
