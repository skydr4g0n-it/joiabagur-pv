# Spec Delta

## ADDED Requirements

### Requirement: Component selection configuration
The system SHALL let an administrator set `AllowComponentSelection` on a point of sale. The value SHALL default to false on create and for existing rows. An operator SHALL NOT change it.

#### Scenario: Create defaults the flag to false
- **GIVEN** an authenticated administrator
- **WHEN** the administrator creates a point of sale without sending `AllowComponentSelection`
- **THEN** the stored value is false

#### Scenario: Administrator enables component selection
- **GIVEN** an authenticated administrator
- **WHEN** the administrator updates a point of sale with `AllowComponentSelection` true
- **THEN** the stored value is true
- **AND** a later read of that point of sale returns true

#### Scenario: Operator cannot change the flag
- **GIVEN** an authenticated operator
- **WHEN** the operator updates `AllowComponentSelection` for any point of sale
- **THEN** the system returns 403 Forbidden
- **AND** the stored value stays unchanged
