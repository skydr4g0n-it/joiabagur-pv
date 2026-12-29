# Design

## Context

See proposal.md for motivation and the delta specs for behavior. Classic `Return` stores product, POS, quantity, category, and sale links, but no settlement. `ReturnService.CreateReturnAsync` restores stock and components and currently leaves expected cash unchanged. Gift-card issuance always writes a `Sale`. Gift-card exchange writes returns, replacement sales, coverage apply/release, and `GiftCardExchangeOperation.CashDue`; cash expected-cash already skips those replacement sales and adds `CashDue`. Dashboard today totals currently sum uncovered sale gross and do not use `CashDue`. `GiftCard.IssuanceSaleId` is required. Eligible-sale listing currently hides covered sales. Finding restore and `PlanSaleAsync` already exist for returns and gift-card exchange.

## Goals / Non-Goals

**Goals:**
- One classic return transaction that also records settlement, cash effect, optional return-origin card, or classic exchange.
- Revenue, cash, dashboard, reports, and commission that count only money actually kept.
- Reuse gift-card exchange, finding, cash-gate, and idempotency patterns.

**Non-Goals:**
- Changing gift-card one-use spendable balance.
- A hidden `RETURN` payment method.
- Rewriting gift-card exchange into the classic return endpoint.

## Decisions

### 1. Settlement lives on the return, not as a fake sale

Add `Return.SettlementType` (`MoneyRefund`, `GiftCard`, `Exchange`) and nullable `RefundPaymentMethodId`. Money refund stores the chosen method. Gift-card settlement stores the created card id. Exchange stores a `ClassicExchangeOperation` with POS, payment method, `CashDue`, return ids, and replacement sale ids, analogous to `GiftCardExchangeOperation`.

Alternative: create a `SYS-GIFT-CARD` sale with a hidden method. Rejected: every sales query would have to hide that sale, and later redemption accounting would double-count or under-count.

### 2. Return-origin cards have no issuance sale

Make `GiftCard.IssuanceSaleId` nullable and add `GiftCard.Origin` (`Purchase`, `Return`). Purchased cards keep the current issuance sale. Return-origin cards skip issuance, start with spendable equal to nominal, and follow one-use redemption. Revenue queries treat coverage on a return-origin card as non-subtractive, so the later jewelry sale counts in full.

Alternative: keep a zero-price issuance sale. Rejected: issuance sales are excluded from returns but still appear in sales history and counts.

### 3. Classic exchange reuses sale rows for stock, not for totals

Replacement products create ordinary `Sale` rows and inventory movements so stock, findings, and history stay consistent. Mark those sale ids on `ClassicExchangeOperation`. Cash, dashboard, reports, and commission ignore the replacement gross and add only `CashDue`. Same-price and cheaper exchanges store `CashDue = 0`.

Alternative: inventory movement without a sale. Rejected: findings, history, and later returns of the replacement would need a second stock path.

### 4. Gift-card exchange keeps coverage math and fixes today totals

Keep apply/release and `CashDue` for gift-card exchange. Change today's sales total to add gift-card-exchange `CashDue` for that day instead of replacement price minus coverage. Monthly net can keep gross − returns − coverage, which already lands on `CashDue` when apply and release fall in the same window. Require a payment method only when `CashDue > 0`; otherwise persist `GIFT_CARD` on the replacement sales.

### 5. Cash expected-cash extends the session formula

After the current cash collected terms, subtract classic cash refunds in the session and add classic-exchange cash `CashDue`. Reject a cash refund when expected cash would go negative, with a Spanish message that the drawer does not have enough cash. Non-cash refunds and gift-card settlements do not change expected cash. The closed-register gate still applies to every classic settlement.

### 6. UI stays on the existing return wizard, with a branch for covered sales

`/returns/new` keeps product, POS, eligible sales, category, reason, and photo. Eligible sales include covered jewelry, marked with the card code and a path to `/gift-cards/:id/exchange`. Uncovered sales then choose one of the three settlements. Exchange reuses product search and `FindingChoiceField`. Gift-card success shows the card code and a `target="_blank"` link to the card detail. Gift-card exchange hides the payment-method field when the preview cash due is 0, and the preview subtracts accounted remainder.

## Sequence: money refund

```mermaid
sequenceDiagram
    participant UI as Return page
    participant API as Returns API
    participant Ret as ReturnService
    participant Cash as CashRegister
    participant Inv as Inventory
    UI->>API: Create return MoneyRefund
    API->>Ret: CreateReturnAsync
    Ret->>Cash: Ensure open if enabled
    Ret->>Cash: If CASH, expected cash >= amount
    Ret->>Inv: Restore product and components
    Ret->>Cash: Record refund method
    Ret-->>UI: Return id
```

## Sequence: gift-card settlement

```mermaid
sequenceDiagram
    participant UI as Return page
    participant API as Returns API
    participant Ret as ReturnService
    participant GC as GiftCardService
    participant Inv as Inventory
    UI->>API: Create return GiftCard
    API->>Ret: CreateReturnAsync
    Ret->>Inv: Restore product and components
    Ret->>GC: Create return-origin card
    GC-->>Ret: Card id and code
    Ret-->>UI: Return id, card link
```

## Sequence: classic exchange

```mermaid
sequenceDiagram
    participant UI as Return page
    participant API as Returns API
    participant Ret as ReturnService
    participant Plan as Component plan
    participant Inv as Inventory
    participant Cash as CashRegister
    UI->>API: Create return Exchange plus replacements
    API->>Ret: CreateReturnAsync
    Ret->>Inv: Restore returned stock and findings
    Ret->>Plan: Price and stock each replacement
    Ret->>Inv: Create replacement sales and movements
    Ret->>Cash: Add CashDue if difference paid in cash
    Ret-->>UI: Return id, cash due
```

## Risks / Trade-offs

- [Today totals still use replacement gross] → Centralize economic amount in one query helper used by dashboard, reports, and commission.
- [Return-origin redemption subtracted as coverage] → Key coverage subtraction on card origin.
- [Eligible list order differs between spec text and current API] → Default method uses the first sale the API returns; do not reshuffle the list in this change.
- [Cash refund races two operators] → Recompute expected cash inside the same transaction as the return.
- [Replacement later returned] → A replacement sale is an ordinary sale for a later classic return; settlement of that later return is a new operation.

## Migration Plan

- Add nullable settlement columns, `ClassicExchangeOperation`, nullable `IssuanceSaleId`, and `GiftCard.Origin` defaulting existing rows to `Purchase`.
- Deploy backend before frontend so old clients that omit settlement fail validation rather than storing an unsettled return.
- Rollback: new columns are unused by old code if the API still requires settlement only after frontend deploy. Do not drop issuance sales.

## Open Questions

- None that change the specs. Review may still override the assumptions listed in proposal.md.
