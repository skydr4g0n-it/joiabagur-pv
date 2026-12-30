# Design

## Context

See proposal.md for motivation and the delta specs for behavior. Classic exchange already creates replacement sales, stores `ClassicExchangeOperation.CashDue`, and leaves a cheaper exchange with `CashDue = 0` and no refund. Full gift-card settlement already creates a return-origin card through `ApplyGiftCardSettlementAsync`, with expiry and optional holder on `ReturnGiftCardSettlementRequest`. Full money refund already validates a POS method, rejects `GIFT_CARD`, and checks drawer cash. Expected cash currently subtracts the original cash-sale amount of every classic exchange (`exchangeCashReturned`) and adds only `CashDue`. Return history and detail already expose settlement type, refund method, card id, and exchange cash due, but not a cheaper-exchange compensation.

## Goals / Non-Goals

**Goals:**
- Keep classic exchange as one transaction that can also compensate a cheaper difference.
- Reuse return-origin card creation, gift-card field defaults, money-refund validation, and the closed-register gate.
- Make expected cash follow drawer reality: original cash sales stay, cash due is added, cash difference refunds are subtracted.
- Cover current settlements and the new cheaper paths with exhaustive automated tests.

**Non-Goals:**
- Changing gift-card exchange, accounted remainder, or spendable-balance rules.
- Changing dashboard, report, or commission economic amounts.
- Recalculating monthly returns totals.

## Decisions

### 1. Store difference compensation on the classic exchange operation

Add to `ClassicExchangeOperation`: difference amount, compensation (`None`, `GiftCard`, `MoneyRefund`), optional refund method, and optional gift-card id. Keep `Return.SettlementType = Exchange`. Reuse `Return.SettlementGiftCardId` when a difference card is created so the existing success payload and new-tab link keep working. Reuse `Return.RefundPaymentMethodId` when the difference is refunded in money.

Alternative: add a fourth `ReturnSettlementType`. Rejected: the return is still an exchange; history would lose the replacement operation.

Alternative: encode compensation only in cash and card side effects. Rejected: history and detail must show none versus gift card versus money, including a 20.00 EUR difference that created no card.

### 2. Compute the difference on the server from the same totals as cash due

Returned total stays the sum of sale price snapshots times returned quantity. Replacement total stays the sum of planned sale prices, including findings. Difference is `max(0, returned − replacement)`. The client preview uses the same finding-price helper already used for cash due. The server ignores any client-supplied amount.

Alternative: let the operator type the card or refund amount. Rejected: the clarified rule is the full difference only.

### 3. Reuse gift-card settlement fields and card creation

When compensation is gift card, require `GiftCardSettlement` with the same expiry and holder rules as a full gift-card settlement. Create the card with nominal and spendable equal to the difference, `Origin = Return`, and no issuance sale. Default expiry stays `computeDefaultReturnGiftCardExpiry`. Holder max length 100. After success, open the card detail in a new tab, matching full gift-card settlement.

Alternative: issue a purchased card with a zero-price sale. Rejected: return-origin cards already exist and must not add a day sale.

### 4. Reuse money-refund validation for the difference only

When compensation is money, require the same method checks as a full refund. Cash shortage compares expected cash with the difference, not the returned total. Non-cash difference refunds do not change expected cash. Default method stays the first listed eligible sale.

Alternative: refund with the original sale method only. Rejected: full refunds already allow the operator to pick another active POS method.

### 5. Stop subtracting the original cash sale on classic exchange

Remove the expected-cash term that subtracts original cash-sale amounts of classic exchanges. Keep adding classic-exchange `CashDue` when the charged difference is cash. Subtract a cheaper-exchange cash refund of the difference. Same-session cash sale of 40.00 EUR then same-price exchange stays 40.00 EUR; a dearer cash difference of 40.00 EUR becomes 80.00 EUR.

Alternative: keep subtracting the original cash sale and then add back the unrefunded amount. Rejected: that recreates the current mismatch whenever the original sale is outside the session.

### 6. UI shows the three choices only when the preview is cheaper

On the exchange step, if replacement total is lower, show none (default), gift card, and money refund. Gift card reveals expiry and holder. Money refund reveals the refund method. Same-price and dearer keep the current cash-due display. History list and detail dialog show compensation, difference, method, and card link.

Omitted compensation on a cheaper API request means none, so existing cheaper-exchange clients keep the current no-refund result.

## Sequence: cheaper exchange gift card

```mermaid
sequenceDiagram
    participant UI as Return page
    participant API as Returns API
    participant Ret as ReturnService
    participant Inv as Inventory
    participant GC as Gift card store
    UI->>API: Exchange plus gift-card compensation
    API->>Ret: CreateReturnAsync
    Ret->>Ret: Difference = returned - replacement
    Ret->>Inv: Restore returned stock and create replacements
    Ret->>GC: Create return-origin card for difference
    GC-->>Ret: Card id
    Ret-->>UI: Return id and card id
    UI->>UI: Open card detail in a new tab
```

## Sequence: cheaper exchange cash refund

```mermaid
sequenceDiagram
    participant UI as Return page
    participant API as Returns API
    participant Ret as ReturnService
    participant Cash as CashRegister
    participant Inv as Inventory
    UI->>API: Exchange plus money compensation
    API->>Ret: CreateReturnAsync
    Ret->>Cash: Ensure open if enabled
    Ret->>Cash: If CASH, expected cash >= difference
    Ret->>Inv: Restore returned stock and create replacements
    Ret->>Ret: Store refund method and difference
    Ret-->>UI: Return id
```

## Sequence: expected cash after classic exchange

```mermaid
sequenceDiagram
    participant Cash as CashRegister
    participant Sales as Cash sales
    participant Ex as Classic exchanges
    Cash->>Sales: Add cash sales in session
    Cash->>Ex: Add cash CashDue in session
    Cash->>Ex: Subtract cash difference refunds in session
    Note over Cash: Do not subtract original cash-sale amount of the exchange
```

## Risks / Trade-offs

- [Current caja tests expect same-session dearer exchange cash to stay at the original sale amount] → Update those tests to keep the original cash sale and add only the cash due.
- [Existing cheaper-exchange clients omit compensation] → Treat omitted compensation as none.
- [Finding price can flip cheaper versus dearer after the operator chooses compensation] → Recompute on the server from planned prices; reject gift-card or money compensation when the final total is not cheaper.
- [Cash refund races two operators] → Recompute expected cash in the same transaction as the return, as full cash refunds already do.
- [Gift-card popup blocked] → Keep the existing new-tab open and the on-page card link used by full gift-card settlement.
- [History list has no settlement column today] → Add compensation to the detail dialog and include the fields in list and detail payloads so the UI can show them without a second request.

## Migration Plan

- Add nullable compensation columns on `ClassicExchangeOperation`. Existing exchange rows read as compensation none and difference 0 unless a later backfill computes cheaper historical differences; this change does not backfill history.
- Deploy backend before frontend so old cheaper-exchange requests still succeed as none.
- Rollback: new columns are unused by old code. Do not delete return-origin cards already issued for a difference.

## Open Questions

- None that change the specs. Historical cheaper exchanges stay unlabeled unless a later change backfills them.
