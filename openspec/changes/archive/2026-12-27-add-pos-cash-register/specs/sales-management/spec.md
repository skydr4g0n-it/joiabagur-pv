# Spec Delta

## ADDED Requirements

### Requirement: Sales require an open cash register when enabled
When a point of sale has `AllowCashRegister = true` and no open cash session, the system SHALL reject single sale creation and bulk checkout. The message SHALL be "Hay que abrir la caja antes de continuar." When the flag is false, sales SHALL keep the current authorization rules.

#### Scenario: Single sale rejected while the register is closed
- **GIVEN** an assigned operator and POS A with AllowCashRegister true and no open session
- **WHEN** the operator creates a single sale at POS A
- **THEN** the system returns 400 Bad Request
- **AND** the message is "Hay que abrir la caja antes de continuar."
- **AND** no sale is stored

#### Scenario: Bulk checkout rejected while the register is closed
- **GIVEN** an assigned operator and POS A with AllowCashRegister true and no open session
- **WHEN** the operator submits a bulk checkout at POS A
- **THEN** the system returns 400 Bad Request
- **AND** no sale line is stored

#### Scenario: Sale succeeds while the register is open
- **GIVEN** an assigned operator and POS A with AllowCashRegister true and an open session
- **WHEN** the operator creates a valid sale at POS A
- **THEN** the system creates the sale
