# Spec Delta

## MODIFIED Requirements

### Requirement: Gift card issuance
The system SHALL let an admin or an operator issue one gift card as a sale of the system product at the chosen face value. The sale SHALL use a payment method assigned to the card's point of sale and SHALL NOT require manual price edit to be enabled. The sale SHALL NOT create an inventory movement. An administrator SHALL issue only at a point of sale that is active and has `AllowAdminSale = true`. An operator SHALL issue only at an assigned active point of sale, whether or not `AllowAdminSale` is true.

#### Scenario: Operator issues a preset card
- **GIVEN** an operator assigned to an active POS A
- **AND** cash is an active payment method on POS A
- **WHEN** the operator issues a 100.00 EUR card on POS A paid in cash, with holder name "Ana"
- **THEN** the system stores a unique code, POS A, holder "Ana", nominal 100.00 EUR, and spendable balance 100.00 EUR
- **AND** creates a sale of the system product for 100.00 EUR on the current UTC date with payment method cash
- **AND** stock of every jewelry product is unchanged

#### Scenario: Operator cannot issue on an unassigned POS
- **GIVEN** an operator who is not assigned to POS B
- **WHEN** the operator tries to issue a card on POS B
- **THEN** the system rejects the request with 403 Forbidden
- **AND** does not create a card or a sale

#### Scenario: Operator issues when administrator sale is disabled
- **GIVEN** an operator assigned to an active POS with AllowAdminSale false
- **AND** cash is an active payment method on that POS
- **WHEN** the operator issues a card on that POS
- **THEN** the system creates the card and the issuance sale

#### Scenario: Operator cannot issue on an inactive POS
- **GIVEN** an operator assigned to a POS whose IsActive is false
- **WHEN** the operator tries to issue a card on that POS
- **THEN** the system returns 400 Bad Request
- **AND** the message is "El punto de venta no está activo."
- **AND** does not create a card or a sale

#### Scenario: Administrator issues on an eligible POS
- **GIVEN** an active POS with AllowAdminSale true
- **AND** cash is an active payment method on that POS
- **WHEN** an administrator issues a card on that POS
- **THEN** the system creates the card and the issuance sale without an assignment check

#### Scenario: Administrator cannot issue on an ineligible POS
- **GIVEN** a POS that is inactive or has AllowAdminSale false
- **WHEN** an administrator tries to issue a card on that POS
- **THEN** the system returns 400 Bad Request
- **AND** does not create a card or a sale
- **AND** an inactive POS returns "El punto de venta no está activo."
- **AND** an active POS with AllowAdminSale false returns "Este punto de venta no está disponible para la venta del administrador."

## ADDED Requirements

### Requirement: Gift Card Issuance Point Of Sale Selector
The gift-card issuance screen SHALL list points of sale according to the signed-in role.

#### Scenario: Administrator sees only eligible points of sale
- **GIVEN** an administrator and points of sale that are active with AllowAdminSale true, active with AllowAdminSale false, and inactive
- **WHEN** the administrator opens gift-card issuance
- **THEN** the point-of-sale dropdown lists only the active points of sale with AllowAdminSale true

#### Scenario: Operator sees assigned active points of sale
- **GIVEN** an operator assigned to an active point of sale with AllowAdminSale false
- **WHEN** the operator opens gift-card issuance
- **THEN** the dropdown includes that point of sale
