# Proposal

## Why

Each shop drawer is counted by hand today, with no record of who opened or closed it and no check against cash taken in. The business needs a per-POS cash register: open with a counted amount, track cash during the session, close against expected cash, and review discrepancies later.

## What Changes

- Add a per-POS flag that turns cash-register management on. Default is off, so existing points of sale keep selling as today. Only an administrator can change the flag.
- When the flag is on, cash work is a sequence of sessions on that POS, not a calendar day. Several open/close cycles on the same day are allowed. A second open is rejected while a session is already open. Any assigned operator, or an administrator, can open, adjust, or close; the session belongs to the POS, not to the user.
- Opening stores the physical cash count and the user who opened. The first opening of a POS with no previous close is accepted as entered. Later openings compare the count with the last close. If they differ, the user can correct the count or confirm it; confirming a difference requires a comment and stores an informational discrepancy that does not change the cash amount.
- While a session is open, an assigned user can add or remove cash with a mandatory reason. Adjustments are rejected when the register is closed.
- Closing stores the physical count and the user who closed. Expected cash is the last opening plus cash collected after that opening, plus cash in, minus cash out. If counted and expected differ, the user can correct the count or confirm it with a mandatory comment and an informational discrepancy.
- If the previous session was left open, the next cash action is close first, then a new open, each with its own checks.
- When the flag is on and the register is closed, the system rejects product sales, gift-card issuance, gift-card exchange, and classic returns. Gift-card reassignment does not move cash and stays allowed.
- The cash page shows current cash: expected cash while open, last close count while closed. Operators see only assigned points of sale; administrators see every POS. The history lists openings, adjustments, closings, and highlights discrepancies.
- While the flag is on, a persistent in-app banner warns when the selected POS has no open session, or has a session still open. There is no store-hours calendar and no scheduled email or push reminder: a closed shop is inferred because nobody is operating that POS.
- Cash collected in a session includes: cash product sales with no gift-card coverage; the cash remainder after gift-card coverage; gift-card issuance paid in cash; and gift-card exchange `CashDue` when the remainder method is cash. Classic returns do not change expected cash in this change. Returns stay blocked while the register is closed because they can later pay cash out; when returns gain a refund method, cash management must subtract cash refunds.

## Capabilities

### New Capabilities

- `cash-register`: Per-POS cash sessions, openings, adjustments, closings, informational discrepancies, expected-cash calculation, current-cash display, history, and the closed-register gate.

### Modified Capabilities

- `point-of-sale-management`: Administrators can enable or disable cash-register management on a point of sale. The flag defaults to false.
- `sales-management`: Product sale and bulk checkout are rejected when the POS has cash-register management on and no session is open.
- `gift-cards`: Issuance and exchange are rejected when the POS has cash-register management on and no session is open. Reassignment is unchanged.
- `returns-management`: Classic return is rejected when the POS has cash-register management on and no session is open. Cash refunds are not subtracted from the drawer in this change.
- `frontend`: Cash-register navigation, POS flag switch, current-cash page, and the pending open/close banner.

## Impact

- Backend: new cash-movement and discrepancy records, POS flag, session gate on sales, gift-card issuance, gift-card exchange, and returns. Expected cash reads existing sales, gift-card coverage, issuance sales, and exchange `CashDue`. New migration. List endpoints stay paginated (max 50).
- Frontend: POS form switch, cash page for admin and operator, banner in Layout 8, sale/gift-card/return screens blocked with a Spanish message when the register is closed. Amounts use EUR and `es-ES`.
- Docs on apply: `Documentos/epicas.md`, new historias under EP8, `Documentos/modelo-de-datos.md`, and a cash-register guide. Record the later returns change: refunds in cash must subtract from the drawer.
- Tests: backend `Method_Scenario_ExpectedResult`; frontend `should [behavior] when [condition]`; Playwright for open, adjust, close, discrepancy, and blocked sale.

## Out of scope

- Subtracting classic-return refunds from expected cash. Returns do not store a refund payment method today.
- Store opening hours, holiday calendars, email, push, or timed jobs to remind staff.
- A third-party cash-register or POS-session library. Hardware cash-drawer control.
- Blind close, denomination counting, bank deposit, or accounting journal entries.
- Splitting one checkout across several payment methods.
- Changing gift-card reassignment, commission, dashboard, or sales-report totals.
- Letting adjustments run while the register is closed, or treating an opening/closing discrepancy as a cash adjustment.

## Assumptions

- The flag cannot be turned off while a session is open.
- A cash-out adjustment that would make expected cash negative is rejected.
- After a confirmed close, current cash is the counted close amount, including when a discrepancy was recorded.
- Opening and closing discrepancies share one informational record type, linked to the opening or closing movement.
- The user explicitly asked to proceed without further clarification questions.
