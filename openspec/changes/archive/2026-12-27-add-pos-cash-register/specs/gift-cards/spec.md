# Spec Delta

## ADDED Requirements

### Requirement: Gift card issuance and exchange require an open cash register
When a point of sale has `AllowCashRegister = true` and no open cash session, the system SHALL reject gift-card issuance and gift-card exchange. The message SHALL be "Hay que abrir la caja antes de continuar." Reassignment SHALL stay allowed while the register is closed.

#### Scenario: Issuance rejected while the register is closed
- **GIVEN** an assigned operator and POS A with AllowCashRegister true and no open session
- **WHEN** the operator issues a gift card on POS A
- **THEN** the system returns 400 Bad Request
- **AND** the message is "Hay que abrir la caja antes de continuar."
- **AND** no card or issuance sale is stored

#### Scenario: Exchange rejected while the register is closed
- **GIVEN** an assigned operator and POS A with AllowCashRegister true and no open session
- **WHEN** the operator exchanges a linked product on POS A
- **THEN** the system returns 400 Bad Request
- **AND** no return or new sale is stored

#### Scenario: Reassignment allowed while the register is closed
- **GIVEN** a card on POS A with AllowCashRegister true and no open session
- **WHEN** an administrator reassigns the card to POS B
- **THEN** the card's current POS is POS B
