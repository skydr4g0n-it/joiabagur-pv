# Spec Delta

## ADDED Requirements

### Requirement: Earring finding kind
The system SHALL accept `Aros` as a component kind, distinct from Material, Piedra, Cadena, Hilo, and Otros. An administrator SHALL create and update a component with that kind. The system SHALL NOT add a separate price-modifier field on any component.

#### Scenario: Create an aros component
- **GIVEN** an authenticated administrator
- **WHEN** the administrator creates an active component with kind Aros, cost price 4, and sale price 10
- **THEN** the stored kind is Aros
- **AND** the stored sale price is 10

#### Scenario: Operator cannot create an aros component
- **GIVEN** an authenticated operator
- **WHEN** the operator creates a component with kind Aros
- **THEN** the system returns 403 Forbidden
