# cash-register Specification

## Purpose

Lets each point of sale open, adjust, and close a cash drawer session, show current cash, and keep an auditable history of counts and discrepancies.

## Requirements

### Requirement: Cash register session belongs to the point of sale
When cash-register management is on, the system SHALL keep at most one open cash session per point of sale. Several open and close cycles on the same calendar day SHALL be allowed. An assigned operator or an administrator SHALL open, adjust, or close. The session SHALL belong to the point of sale, not to the user who opened it.

#### Scenario: Second open is rejected
- **GIVEN** POS A with cash-register management on and an open session
- **WHEN** an assigned operator tries to open the register again
- **THEN** the system returns 400 Bad Request
- **AND** the message is "La caja ya está abierta."
- **AND** no second opening is stored

#### Scenario: Another assigned user can close
- **GIVEN** POS A with an open session started by operator Ana
- **AND** operator Luis assigned to POS A
- **WHEN** Luis closes the register with a counted amount
- **THEN** the system stores the close with Luis as the user
- **AND** the session is closed

#### Scenario: Unassigned operator cannot operate the register
- **GIVEN** an operator who is not assigned to POS B
- **WHEN** the operator tries to open, adjust, close, or read cash data for POS B
- **THEN** the system returns 403 Forbidden
- **AND** the message is "No tiene acceso a este punto de venta"

### Requirement: Opening stores the physical count
The system SHALL open a cash session by storing the counted cash amount and the user who opened it. The counted amount SHALL be greater than or equal to 0.00 EUR with 2 decimal places. The first opening of a point of sale with no previous close SHALL be accepted as entered, with no discrepancy check.

#### Scenario: First opening needs no previous close
- **GIVEN** POS A with cash-register management on and no previous close
- **WHEN** an assigned operator opens with 80.00 EUR
- **THEN** the system stores an opening of 80.00 EUR for that user
- **AND** current cash is 80.00 EUR
- **AND** no discrepancy is stored

#### Scenario: Opening while cash-register management is off
- **GIVEN** POS A with cash-register management off
- **WHEN** a user tries to open the register
- **THEN** the system returns 400 Bad Request
- **AND** no opening is stored

### Requirement: Opening discrepancy is informational
When a previous close exists, the system SHALL compare the opening count with that last close amount. If they differ, the system SHALL warn and let the user correct the count or confirm it. Confirming a difference SHALL require a non-empty comment and SHALL store a discrepancy linked to the opening. The discrepancy SHALL NOT change current cash. The opening amount SHALL remain the confirmed physical count.

#### Scenario: Opening matches the last close
- **GIVEN** the last close of POS A was 100.00 EUR
- **WHEN** an assigned operator opens with 100.00 EUR
- **THEN** the system stores the opening of 100.00 EUR
- **AND** no discrepancy is stored

#### Scenario: Opening differs and the user corrects the count
- **GIVEN** the last close of POS A was 100.00 EUR
- **WHEN** an assigned operator enters 95.00 EUR and then corrects the count to 100.00 EUR
- **THEN** the system stores the opening of 100.00 EUR
- **AND** no discrepancy is stored

#### Scenario: Opening differs and the user confirms with a comment
- **GIVEN** the last close of POS A was 100.00 EUR
- **WHEN** an assigned operator confirms an opening of 95.00 EUR with comment "Faltan 5 euros"
- **THEN** the system stores the opening of 95.00 EUR
- **AND** stores a discrepancy of -5.00 EUR with that comment, linked to the opening
- **AND** current cash is 95.00 EUR

#### Scenario: Opening discrepancy without a comment is rejected
- **GIVEN** the last close of POS A was 100.00 EUR
- **WHEN** an assigned operator confirms an opening of 95.00 EUR with an empty comment
- **THEN** the system returns 400 Bad Request
- **AND** no opening is stored

### Requirement: Previous open session must be closed first
If the last session of a point of sale is still open, the system SHALL reject a new opening. The cash page SHALL guide the user to close that session first, then open a new one, applying the close checks and then the opening checks.

#### Scenario: Open is rejected while the previous session is still open
- **GIVEN** POS A with cash-register management on and a session left open
- **WHEN** an assigned operator tries to open a new session
- **THEN** the system returns 400 Bad Request
- **AND** the message is "Hay que cerrar la caja antes de volver a abrirla."

#### Scenario: Close then open after a leftover session
- **GIVEN** POS A with a leftover open session whose expected cash is 120.00 EUR
- **WHEN** an assigned operator closes with 120.00 EUR and then opens with 120.00 EUR
- **THEN** the system stores the close and then the new opening
- **AND** the new session is open

### Requirement: Adjustments only while the register is open
While a session is open, an assigned operator or an administrator SHALL add or remove cash. Each adjustment SHALL store the signed amount, the user, and a non-empty reason. Adjustments SHALL be rejected when the register is closed. A cash-out that would make expected cash negative SHALL be rejected.

#### Scenario: Cash in during an open session
- **GIVEN** POS A with an open session and expected cash 50.00 EUR
- **WHEN** an assigned operator adds 20.00 EUR with reason "Cambio"
- **THEN** the system stores the cash-in adjustment
- **AND** expected cash is 70.00 EUR

#### Scenario: Adjustment rejected when the register is closed
- **GIVEN** POS A with cash-register management on and no open session
- **WHEN** an assigned operator tries to add cash
- **THEN** the system returns 400 Bad Request
- **AND** no adjustment is stored

#### Scenario: Cash out cannot exceed expected cash
- **GIVEN** POS A with an open session and expected cash 10.00 EUR
- **WHEN** an assigned operator removes 10.01 EUR with a reason
- **THEN** the system returns 400 Bad Request
- **AND** expected cash stays 10.00 EUR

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

### Requirement: Closing stores the physical count
The system SHALL close an open session by storing the counted cash and the user who closed it. Expected cash SHALL be computed for that session. If counted and expected differ, the system SHALL warn and let the user correct the count or confirm it. Confirming a difference SHALL require a non-empty comment and SHALL store a discrepancy linked to the close. The discrepancy SHALL NOT change the stored close amount. After close, current cash SHALL be the counted close amount.

#### Scenario: Close matches expected cash
- **GIVEN** an open session on POS A with expected cash 75.00 EUR
- **WHEN** an assigned operator closes with 75.00 EUR
- **THEN** the system stores the close of 75.00 EUR for that user
- **AND** no discrepancy is stored
- **AND** current cash is 75.00 EUR

#### Scenario: Close differs and the user confirms with a comment
- **GIVEN** an open session on POS A with expected cash 75.00 EUR
- **WHEN** an assigned operator confirms a close of 70.00 EUR with comment "Falta un billete"
- **THEN** the system stores the close of 70.00 EUR
- **AND** stores a discrepancy of -5.00 EUR with that comment, linked to the close
- **AND** current cash is 70.00 EUR

#### Scenario: Close discrepancy without a comment is rejected
- **GIVEN** an open session on POS A with expected cash 75.00 EUR
- **WHEN** an assigned operator confirms a close of 70.00 EUR with an empty comment
- **THEN** the system returns 400 Bad Request
- **AND** the session stays open

#### Scenario: Close when the register is already closed
- **GIVEN** POS A with no open session
- **WHEN** an assigned operator tries to close
- **THEN** the system returns 400 Bad Request
- **AND** no close is stored

### Requirement: Closed register blocks cash-affecting operations
When cash-register management is on and the point of sale has no open session, the system SHALL reject product sales, bulk checkout, gift-card issuance, gift-card exchange, and classic returns. The rejection message SHALL be "Hay que abrir la caja antes de continuar." Gift-card reassignment SHALL stay allowed.

#### Scenario: Cash sale blocked while closed
- **GIVEN** POS A with cash-register management on and no open session
- **WHEN** an assigned operator submits a product sale paid in cash
- **THEN** the system returns 400 Bad Request
- **AND** the message is "Hay que abrir la caja antes de continuar."
- **AND** no sale is stored

#### Scenario: Card sale blocked while closed
- **GIVEN** POS A with cash-register management on and no open session
- **WHEN** an assigned operator submits a product sale paid by card
- **THEN** the system returns 400 Bad Request
- **AND** no sale is stored

#### Scenario: Operations allowed while the register is open
- **GIVEN** POS A with cash-register management on and an open session
- **WHEN** an assigned operator submits a valid product sale
- **THEN** the system creates the sale

#### Scenario: Flag off does not block sales
- **GIVEN** POS A with cash-register management off and no cash session
- **WHEN** an assigned operator submits a valid product sale
- **THEN** the system creates the sale

### Requirement: Current cash on the cash page
The cash page SHALL show current cash for the selected point of sale. While a session is open, current cash SHALL be expected cash. While the register is closed, current cash SHALL be the last close amount. Amounts SHALL use EUR with `es-ES` formatting.

#### Scenario: Open register shows expected cash
- **GIVEN** POS A with an open session and expected cash 64.50 EUR
- **WHEN** an assigned operator opens the cash page for POS A
- **THEN** the page shows current cash 64,50 €
- **AND** the register state is open

#### Scenario: Closed register shows last close
- **GIVEN** POS A whose last close was 64.50 EUR
- **WHEN** an assigned operator opens the cash page for POS A
- **THEN** the page shows current cash 64,50 €
- **AND** the register state is closed

### Requirement: Cash history and discrepancy highlight
The system SHALL list cash movements for a point of sale: openings, adjustments, and closings, with user, amount, time, and reason or comment when present. Openings and closings that have a discrepancy SHALL be highlighted. Lists SHALL be paginated with a maximum of 50 items per page. An operator SHALL see only assigned points of sale. An administrator SHALL see every point of sale.

#### Scenario: Operator history is limited to assigned POS
- **GIVEN** an operator assigned to POS A and not to POS B
- **WHEN** the operator requests cash history for POS B
- **THEN** the system returns 403 Forbidden

#### Scenario: Discrepancy row is highlighted
- **GIVEN** POS A with a close that has a discrepancy
- **WHEN** an administrator opens the cash history for POS A
- **THEN** that close row is highlighted as a discrepancy
- **AND** the discrepancy comment is visible

### Requirement: In-app banner for pending open or close
When cash-register management is on for the point of sale in use, the frontend SHALL show a persistent banner if that register is closed, or if a session is still open. The banner SHALL link to the cash page. The system SHALL NOT require store hours, holidays, email, or a scheduled reminder.

#### Scenario: Banner when the register is closed
- **GIVEN** an operator using POS A with cash-register management on and no open session
- **WHEN** the operator is on an authenticated page
- **THEN** a banner says the register is closed and must be opened

#### Scenario: No banner when the flag is off
- **GIVEN** an operator using POS A with cash-register management off
- **WHEN** the operator is on an authenticated page
- **THEN** the cash-register banner is not shown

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
