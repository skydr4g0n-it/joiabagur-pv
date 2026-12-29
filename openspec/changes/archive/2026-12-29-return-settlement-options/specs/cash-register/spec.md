# Spec Delta

## MODIFIED Requirements

### Requirement: Expected cash uses the current session
Expected cash SHALL be the last opening amount, plus cash collected after that opening and before the close, plus cash-in adjustments of that session, minus cash-out adjustments of that session, minus cash refunds of classic returns in that session, plus cash differences charged on classic exchanges in that session. The calculation SHALL NOT use the calendar day. Gift-card exchange cash due SHALL stay included. Classic gift-card settlements and non-cash refunds SHALL NOT change expected cash. Replacement sales of a classic exchange SHALL NOT add their full price.

#### Scenario: Two sessions on the same day keep separate cash
- **GIVEN** POS A opened at 50.00 EUR, took a 20.00 EUR cash sale, and closed at 70.00 EUR
- **AND** POS A later opened again at 70.00 EUR and took a 10.00 EUR cash sale
- **WHEN** expected cash of the second session is calculated
- **THEN** expected cash is 80.00 EUR
- **AND** the first session's sale is not included

#### Scenario: Cash remainder after a gift card
- **GIVEN** an open session on POS A with opening 0.00 EUR
- **AND** a checkout of 120.00 EUR covered by 100.00 EUR of gift card, remainder paid in cash
- **WHEN** expected cash is calculated
- **THEN** expected cash is 20.00 EUR

#### Scenario: Gift-card issuance paid in cash
- **GIVEN** an open session on POS A with opening 0.00 EUR
- **WHEN** a 100.00 EUR gift card is issued on POS A paid in cash
- **THEN** expected cash is 100.00 EUR

#### Scenario: Exchange cash due paid in cash
- **GIVEN** an open session on POS A with opening 0.00 EUR
- **AND** a gift-card exchange whose new total is 120.00 EUR, card value 100.00 EUR, remainder paid in cash
- **WHEN** expected cash is calculated
- **THEN** expected cash is 20.00 EUR

#### Scenario: Card sale does not add cash
- **GIVEN** an open session on POS A with opening 40.00 EUR
- **WHEN** a 30.00 EUR product sale is paid with a non-cash method
- **THEN** expected cash stays 40.00 EUR

#### Scenario: Classic cash refund reduces expected cash
- **GIVEN** an open session on POS A with expected cash 40.00 EUR
- **WHEN** a classic money refund of 15.00 EUR is paid in cash at POS A
- **THEN** expected cash is 25.00 EUR

#### Scenario: Classic return does not change expected cash
- **GIVEN** an open session on POS A with expected cash 40.00 EUR
- **WHEN** a classic gift-card settlement is registered at POS A
- **THEN** expected cash stays 40.00 EUR

#### Scenario: Classic exchange cash difference adds only the difference
- **GIVEN** an open session on POS A with opening 0.00 EUR
- **AND** a classic exchange from 80.00 EUR to 120.00 EUR with the 40.00 EUR difference paid in cash
- **WHEN** expected cash is calculated
- **THEN** expected cash is 40.00 EUR
