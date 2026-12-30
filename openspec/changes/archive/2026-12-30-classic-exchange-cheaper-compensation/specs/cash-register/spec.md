# Spec Delta

## ADDED Requirements

### Requirement: Classic exchange expected cash follows drawer movements
A classic exchange SHALL NOT subtract the original cash-sale amount from expected cash. Expected cash SHALL add a cash difference charged on a dearer classic exchange and SHALL subtract a cash refund of a cheaper classic-exchange difference. No compensation, gift-card compensation, and a non-cash difference refund SHALL leave expected cash unchanged.

#### Scenario: Same-session cash sale stays after a same-price classic exchange
- **GIVEN** an open session on POS A with opening 0.00 EUR
- **AND** a 40.00 EUR cash sale in that session
- **WHEN** that sale is exchanged for replacements totaling 40.00 EUR
- **THEN** expected cash stays 40.00 EUR

#### Scenario: Same-session cash sale plus dearer cash difference
- **GIVEN** an open session on POS A with opening 0.00 EUR
- **AND** a 40.00 EUR cash sale in that session
- **WHEN** that sale is exchanged for replacements totaling 80.00 EUR with the 40.00 EUR difference paid in cash
- **THEN** expected cash is 80.00 EUR

#### Scenario: Cheaper exchange with no compensation leaves expected cash unchanged
- **GIVEN** an open session on POS A with expected cash 40.00 EUR after a cash sale
- **WHEN** that sale is exchanged for replacements totaling 20.00 EUR with no compensation
- **THEN** expected cash stays 40.00 EUR

#### Scenario: Cheaper exchange gift card leaves expected cash unchanged
- **GIVEN** an open session on POS A with expected cash 40.00 EUR after a cash sale
- **WHEN** that sale is exchanged for replacements totaling 20.00 EUR compensated with a gift card
- **THEN** expected cash stays 40.00 EUR

#### Scenario: Cash refund of a cheaper-exchange difference reduces expected cash by the difference only
- **GIVEN** an open session on POS A with expected cash 40.00 EUR after a cash sale
- **WHEN** that sale is exchanged for replacements totaling 20.00 EUR and the 20.00 EUR difference is refunded in cash
- **THEN** expected cash is 20.00 EUR

#### Scenario: Non-cash refund of a cheaper-exchange difference leaves expected cash unchanged
- **GIVEN** an open session on POS A with expected cash 40.00 EUR
- **WHEN** a cheaper classic exchange refunds a 20.00 EUR difference with a non-cash method
- **THEN** expected cash stays 40.00 EUR

#### Scenario: Previous-session cash sale then cheaper exchange with no compensation
- **GIVEN** POS A opened at 40.00 EUR after a cash sale closed in an earlier session
- **WHEN** that earlier sale is exchanged for a cheaper replacement with no compensation
- **THEN** expected cash stays 40.00 EUR

#### Scenario: Existing dearer cash difference still adds only the difference when the original sale is outside the session
- **GIVEN** an open session on POS A with opening 0.00 EUR
- **AND** a classic exchange from 80.00 EUR to 120.00 EUR with the 40.00 EUR difference paid in cash
- **WHEN** expected cash is calculated
- **THEN** expected cash is 40.00 EUR
