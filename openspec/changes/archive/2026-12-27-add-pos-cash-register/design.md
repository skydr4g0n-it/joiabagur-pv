# Design

## Context

See proposal.md for motivation and `specs/cash-register/spec.md` for behavior. Points of sale already carry admin-only flags (`AllowManualPriceEdit`, `AllowAdminSale`, `AllowComponentSelection`). Sales store one `PaymentMethodId`. Gift-card checkout can cover part of a cart; the remainder uses one method, and cash due is `cart total − coverage`. Issuance writes a `Sale` at the face value. Exchange computes `CashDue` but today persists `GiftCardExchangeOperation` only when an idempotency key is present, and that row does not store POS or payment method. Classic `Return` has no refund method. `PointOfSaleSaleEligibility` already gates sales and issuance. There is no cash entity, store calendar, or notification channel.

## Goals / Non-Goals

**Goals:**

- One cash ledger per POS, session-scoped expected cash, and a shared closed-register gate.
- Expected cash that matches cash actually taken: cash sales, cash remainder after coverage, cash issuance, cash exchange due, and adjustments.
- Keep discrepancy records informational.

**Non-Goals:**

- Changing dashboard, commission, or report totals.
- Subtracting return refunds from the drawer in this change.
- A third-party POS session library.

## Decisions

### 1. `CashMovement` ledger plus `CashDiscrepancy`

Store openings, cash-in, cash-out, and closings in `CashMovement`, following `InventoryMovement`: POS, user, type, amount, reason, timestamp. Give every row a `SessionId` created at opening so history and expected cash do not depend on the calendar day.

`CashDiscrepancy` links to one opening or closing movement and stores expected amount, counted amount, difference, and mandatory comment. It never posts a movement.

Open state: the latest movement for that POS is Opening, CashIn, or CashOut. Closed state: no movement, or latest is Closing.

Alternative: separate Opening, Adjustment, and Closing tables. Rejected: the user asked for one sequential table, and history is one list.

Alternative: store a discrepancy as an adjustment. Rejected: discrepancies must not change current cash.

### 2. Flag `AllowCashRegister` on `PointOfSale`

Default false. Admin-only, same create/update path as the other POS flags. Reject turning it off while a session is open. Retrieval DTOs include `allowCashRegister` so sale, gift-card, and return screens can disable submit before the API call. The API still enforces the gate.

### 3. Expected cash from the open session window

Window: movements and cash events with timestamp `>=` opening timestamp and `<` close timestamp (or now, if still open).

Cash collected:

- Product sales at that POS whose payment method code is `CASH`, amount `Price × Quantity − net gift-card coverage`. Skip sales created by a gift-card exchange (those sales keep catalog totals and would over-count).
- Gift-card issuance sales at that POS paid with `CASH`, amount = face value.
- Gift-card exchanges at that POS whose remainder method is `CASH`, amount = `CashDue`.

Always persist `GiftCardExchangeOperation` with `PointOfSaleId`, `PaymentMethodId`, and `CashDue`, even without an idempotency key. Today `CashDue` is lost when the client omits the key.

Expected cash = opening amount + cash collected + cash-in − cash-out.

Current cash on the page: expected cash if open; last closing amount if closed.

Alternative: sum every `CASH` sale total. Rejected: remainder after coverage and exchange due would be wrong.

### 4. Shared closed-register gate

Add `CashRegisterGate` used by `SalesService` (single and bulk), `GiftCardService.IssueAsync`, `GiftCardService.ExchangeAsync`, and `ReturnService.CreateReturnAsync`. If `AllowCashRegister` and no open session, return 400 with "Hay que abrir la caja antes de continuar." Reassignment does not call the gate.

Open/close with a discrepancy is two-step: first submit returns 409 with expected vs counted; confirm submit requires the comment and writes movement + discrepancy in one transaction.

Use a unique filtered constraint so two concurrent openings cannot both succeed. Sale and open/close take a POS-level lock or serializable check inside the transaction.

### 5. In-app status, no scheduler

`GET /api/points-of-sale/{id}/cash-register` returns flag, open/closed, current cash, last close, and whether a leftover session is open. Layout 8 shows a persistent banner from that status for the POS in use. No hosted reminder job: the only existing `BackgroundService` is model training, and a closed shop is inferred when nobody is operating that POS.

### 6. API and UI shape

- `POST .../cash-register/open`
- `POST .../cash-register/close`
- `POST .../cash-register/adjustments`
- `GET .../cash-register/movements` paginated, default page size 20, max 50
- Frontend route `/cash`, menu «Caja» for admin and operator, `formatCurrency` for amounts

History highlight: row has a linked discrepancy.

## Sequence: close with discrepancy

```mermaid
sequenceDiagram
    participant UI as Cash page
    participant API as CashRegister API
    participant Svc as CashRegisterService
    participant DB as PostgreSQL

    UI->>API: POST close countedAmount
    API->>Svc: Close
    Svc->>DB: Load open session and expected cash
    Svc-->>UI: 409 expected vs counted
    UI->>API: POST close countedAmount plus comment
    API->>Svc: Confirm close
    Svc->>DB: Insert Closing movement and CashDiscrepancy
    Svc-->>UI: Closed, current cash = countedAmount
```

## Sequence: sale blocked while closed

```mermaid
sequenceDiagram
    participant UI as Sale page
    participant API as Sales API
    participant Gate as CashRegisterGate
    participant Sales as SalesService

    UI->>API: POST sale
    API->>Sales: Create
    Sales->>Gate: EnsureOpenIfEnabled
    Gate-->>Sales: closed
    Sales-->>UI: 400 Hay que abrir la caja antes de continuar
```

## Risks / Trade-offs

- [Exchange `CashDue` missing without idempotency key] → Always persist the exchange operation with POS, payment method, and `CashDue`.
- [Exchange sales counted twice] → Exclude exchange-created sales from the product-sale cash sum; add `CashDue` only when remainder is cash.
- [Returns later pay cash out] → Document in modelo-de-datos and the cash guide that a future refund method must subtract from expected cash. This change only blocks returns while closed.
- [Two operators open at once] → Unique open-session constraint plus transactional check.
- [Banner POS ambiguous for multi-POS operators] → Use the POS selected on the current sales/cash flow; if none, banner when any accessible enabled POS is closed.
- [Clock skew / UTC `SaleDate`] → Session window uses stored UTC timestamps of opening, sales, and close, not the UTC calendar date.

## Migration Plan

1. Add `AllowCashRegister` default false, `CashMovement`, `CashDiscrepancy`, and exchange-operation POS/payment columns.
2. Deploy backend gate and APIs, then frontend page, banner, and flag.
3. Rollback: turn flags off; unused tables can remain. Do not drop movements if any session was recorded.

## Open Questions

None. Remaining items were recorded as assumptions in proposal.md after the user asked to proceed.
