# Spec Delta

## MODIFIED Requirements

### Requirement: Return-origin gift card has no issuance sale
A gift card created from a classic return SHALL store POS, amount, expiry, and optional holder, and SHALL NOT create an issuance sale. This includes a card created for the full settled amount and a card created for a cheaper classic-exchange difference. Spendable balance SHALL equal the nominal amount. Later redemption SHALL follow the existing one-use spendable rules. Coverage from that redemption SHALL NOT be subtracted from revenue.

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

#### Scenario: Cheaper-exchange difference card has no issuance sale
- **GIVEN** a classic exchange from 80.00 EUR to 60.00 EUR compensated with a gift card
- **WHEN** the card is created
- **THEN** the nominal and spendable balance are 20.00 EUR
- **AND** the card has no issuance sale
- **AND** later redemption follows the existing one-use spendable rules

#### Scenario: Difference card can be redeemed once
- **GIVEN** a return-origin card of 20.00 EUR created from a cheaper classic exchange
- **WHEN** an operator applies it to a 20.00 EUR product at its POS
- **THEN** the spendable balance becomes 0.00 EUR
- **AND** that product sale contributes 20.00 EUR to revenue
