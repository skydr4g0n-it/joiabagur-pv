# Proposal

## Why

A classic exchange whose replacement total is lower than the returned total currently charges nothing and refunds nothing. The shop needs the operator to choose whether that leftover amount stays uncompensated, becomes a new gift card for the difference, or is refunded in money, without changing gift-card-covered exchanges.

## What Changes

- When a classic exchange replacement total is lower than the returned total, the operator SHALL choose one compensation for the difference: none (default), a new gift card for the difference, or a money refund of the difference. Same-price and dearer exchanges keep the current charge rules and do not offer this choice.
- The difference is `returned total − replacement total`, using the same unit-price snapshots and replacement price rules as today, including finding prices. The operator cannot edit that amount or compensate only part of it.
- Gift-card compensation reuses the full return gift-card settlement fields: POS and amount come from the return, expiry defaults to today plus the smallest remaining return-window days among the selected sales and must be strictly after today, and holder name stays optional (max 100 characters). The card is a return-origin card with no issuance sale. Success opens the card page in a new browser tab.
- Money refund of the difference reuses the full money-refund rules: a POS payment method assigned and active, excluding `GIFT_CARD`; default method from the first listed eligible sale; cash refund reduces expected cash; insufficient drawer cash rejects the return and stores nothing. Closed-register rejection still applies.
- Return history and detail show how a cheaper exchange compensated the difference, the difference amount, and, when relevant, the refund method or the created card.
- **BREAKING** for expected cash: a classic exchange SHALL NOT subtract the original cash-sale amount. Expected cash moves only when a cash difference is charged or a cash difference is refunded. No compensation and gift-card compensation leave expected cash unchanged. This also corrects same-price and dearer classic exchanges in the current session, where the original cash sale must remain in the drawer total.
- Gift-card-covered jewelry stays on the existing card exchange path. A cheaper gift-card exchange still returns value to the accounted remainder and does not create a new card.

## Capabilities

### New Capabilities

- None. The behavior stays inside classic returns, return-origin gift cards, and cash expected-cash.

### Modified Capabilities

- `returns-management`: Classic cheaper exchange gains the three difference compensations, gift-card and money-refund validation, history/detail fields, and the new-tab card link.
- `gift-cards`: A return-origin card can also be created for a classic cheaper-exchange difference, still with no issuance sale.
- `cash-register`: Expected cash adds a cash exchange difference, subtracts a cash refund of a cheaper-exchange difference, and no longer subtracts the original cash amount of a classic exchange.

## Impact

- **Backend**: classic exchange settlement, return-origin card creation for the difference, cash expected-cash formula, return DTOs, migration for difference compensation fields on the classic exchange.
- **Frontend**: cheaper-exchange choice on `/returns/new`, gift-card expiry/holder, refund method, new-tab card link, history and detail display. UI copy in Spanish.
- **Docs on apply**: `HU-EP5-008`, `Documentos/epicas.md`, `Documentos/modelo-de-datos.md`, returns and cash guides.
- **Tests**: backend `Method_Scenario_ExpectedResult`; frontend `should [behavior] when [condition]`; Playwright for the three cheaper-exchange compensations and for unchanged same-price, dearer, full refund, and full gift-card settlements.

## Out of Scope

- Gift-card exchange of covered jewelry, including creating a new card or refunding money when that replacement is cheaper.
- Refunding or exchanging a gift-card issuance sale.
- Compensating only part of the difference, or splitting the difference across methods.
- Changing the 30-day window, same-POS rule, mandatory category, multi-sale association, or same-product replacement rejection.
- Changing dashboard, sales-report, or commission economic amounts: a cheaper classic exchange still contributes the charged difference of 0.00 EUR, and a return-origin card still adds 0.00 EUR until redeemed.
- Recalculating monthly returns totals, which continue to use the returned sale value.
- Fiscal invoicing and a Customer master.

## Decisions recorded from clarification

- Scope is classic exchange of uncovered sales only.
- The operator chooses among none, gift card for the difference, and money refund of the difference.
- Money refund of the difference uses the same method, cash, open-register, and insufficient-cash rules as a full money refund.
- Expected cash stays unchanged for no compensation and for gift-card compensation, and decreases only by a cash refund of the difference.
- Accepted optional items: open the difference card in a new tab; show the compensation on return history and detail; default the cheaper-exchange choice to no compensation.
