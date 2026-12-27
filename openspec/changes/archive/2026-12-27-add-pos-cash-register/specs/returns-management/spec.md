# Spec Delta

## ADDED Requirements

### Requirement: Classic returns require an open cash register when enabled
When a point of sale has `AllowCashRegister = true` and no open cash session, the system SHALL reject classic return registration. The message SHALL be "Hay que abrir la caja antes de continuar." A successful classic return SHALL NOT change expected cash until a later change records the refund method.

#### Scenario: Return rejected while the register is closed
- **GIVEN** an assigned operator and POS A with AllowCashRegister true and no open session
- **WHEN** the operator registers a classic return at POS A
- **THEN** the system returns 400 Bad Request
- **AND** the message is "Hay que abrir la caja antes de continuar."
- **AND** no return is stored

#### Scenario: Return succeeds while the register is open and does not change cash
- **GIVEN** POS A with AllowCashRegister true, an open session, and expected cash 40.00 EUR
- **WHEN** an assigned operator registers a valid classic return at POS A
- **THEN** the system creates the return
- **AND** expected cash stays 40.00 EUR
