# Spec Delta

## ADDED Requirements

### Requirement: Cash register navigation and page
The frontend SHALL add a «Caja» item for administrators and operators. The cash page SHALL let the user pick a point of sale they can access, show current cash, open, adjust, and close, and list history with discrepancy highlighting. UI copy SHALL be Spanish. Amounts SHALL use EUR and `es-ES`.

#### Scenario: Operator opens the cash page
- **GIVEN** an authenticated operator assigned to POS A with AllowCashRegister true
- **WHEN** the operator opens Caja
- **THEN** the page lists POS A
- **AND** shows current cash, register state, and the actions allowed in that state

#### Scenario: Administrator sees every cash-enabled POS
- **GIVEN** an authenticated administrator
- **AND** POS A and POS B with AllowCashRegister true
- **WHEN** the administrator opens Caja
- **THEN** both points of sale are available

### Requirement: Cash register pending banner
When an **operator** works on a point of sale with `AllowCashRegister = true`, the frontend SHALL show a persistent banner if that register is closed or a session is still open. Administrators SHALL NOT see this banner (nor the same inline alert copy on sales flows). Both roles SHALL remain blocked from submitting when the register is closed. The banner SHALL offer a control that opens the cash page.

#### Scenario: Closed register banner
- **GIVEN** an operator working on POS A with AllowCashRegister true and no open session
- **WHEN** an authenticated page is shown
- **THEN** a banner states that the register is closed
- **AND** the banner opens the cash page
