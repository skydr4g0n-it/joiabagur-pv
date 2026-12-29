# Spec Delta

## ADDED Requirements

### Requirement: Return-origin gift card has no issuance sale
A gift card created from a classic return SHALL store POS, amount, expiry, and optional holder, and SHALL NOT create an issuance sale. Spendable balance SHALL equal the nominal amount. Later redemption SHALL follow the existing one-use spendable rules. Coverage from that redemption SHALL NOT be subtracted from revenue.

#### Scenario: Return-origin card can be redeemed once
- **GIVEN** a return-origin card of 75.00 EUR with spendable balance 75.00 EUR
- **WHEN** an operator applies it to a 75.00 EUR product at its POS
- **THEN** the spendable balance becomes 0.00 EUR
- **AND** that product sale contributes 75.00 EUR to revenue

#### Scenario: Return-origin card is listed without an issuance sale
- **GIVEN** a return-origin card
- **WHEN** an authorized user opens the card detail
- **THEN** the detail shows nominal, spendable balance, accounted remainder, and expiry
- **AND** there is no issuance sale amount on that card

### Requirement: Gift-card exchange payment method only when cash is due
A gift-card exchange SHALL require a POS payment method only when the accounted remainder does not cover the new total. When nothing is due, the replacement sales SHALL use `GIFT_CARD`. The screen SHALL request a method only in the cash-due case.

#### Scenario: Remainder covers the upgrade
- **GIVEN** a card with accounted remainder 50.00 EUR
- **WHEN** the user exchanges a linked 50.00 EUR product for an 80.00 EUR product
- **THEN** the cash charged is 0.00 EUR
- **AND** the request does not require a selectable POS payment method

#### Scenario: Remainder does not cover the upgrade
- **GIVEN** a card with accounted remainder 0.00 EUR linked to a 150.00 EUR product
- **WHEN** the user exchanges that product for a 180.00 EUR product
- **THEN** a POS payment method is required
- **AND** the cash charged is 30.00 EUR

## MODIFIED Requirements

### Requirement: Issuance sale is not returnable
The system SHALL link each purchased card to exactly one issuance sale. That issuance sale SHALL NOT be accepted by the classic product return flow. A return-origin card SHALL have no issuance sale.

#### Scenario: Classic return rejects the issuance sale
- **GIVEN** a gift card issuance sale with no gift-card coverage on that sale row
- **WHEN** the user submits that sale to the classic return endpoint
- **THEN** the system returns 400 Bad Request
- **AND** does not create a return or change stock

#### Scenario: Return-origin card has no issuance sale
- **GIVEN** a card created from a classic return settlement
- **WHEN** an authorized user opens the card detail
- **THEN** the card has no issuance sale
