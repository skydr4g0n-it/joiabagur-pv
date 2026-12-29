# Proposal

## Why

A classic return today only restores stock. The shop cannot record whether the customer received money back, a new gift card, or a replacement product, and a cash refund does not move the drawer. Creating a gift card or a replacement as an ordinary sale would also inflate that day's sales.

## What Changes

- After the operator selects the product, POS, eligible sales, quantities, and return category, a sale without gift-card coverage offers three settlements: full money refund, full refund as a new gift card, or exchange for one or more other products.
- The settled amount is the sum of `unit price × returned quantity` across the selected sales. Partial quantities stay allowed. Multi-sale returns stay allowed.
- Money refund uses a POS payment method. The default is the payment method of the first eligible sale in the current list (oldest sale date first). If that method is `GIFT_CARD` or is not selectable, the operator must choose a real POS method. A cash refund reduces expected cash when cash-register management is on. If expected cash is lower than the refund, the system rejects the return with an explanatory error and stores nothing.
- Gift-card settlement is available at every active POS. The operator sets expiry (default: today plus the smallest remaining return-window days among the selected sales, and never today or earlier) and an optional holder. POS and amount are fixed from the return. The card is created without a revenue sale, so the amount is not a sale of that day. The result includes a link that opens the card page in a new tab. Later redemption of that card counts as jewelry revenue, because no issuance income was recorded.
- Classic exchange accepts one or more replacement products, each with quantity. Replacement products must differ from the returned product. Component restore and replacement pricing follow the existing sale and gift-card exchange rules, including `AllowComponentSelection`. Same price or a cheaper replacement charges nothing and refunds nothing; the screen states that a cheaper exchange does not return the difference. A dearer replacement charges only the difference with a POS payment method. Cash difference increases expected cash. Replacement sales are kept for stock and trace, but daily sales, reports, dashboard, and commission count only the charged difference.
- **BREAKING** for cash-register behavior: a classic cash refund or a cash exchange difference now changes expected cash. The previous rule that classic returns never change expected cash no longer holds.
- Jewelry with gift-card coverage keeps the current card flow: only exchange, spendable balance is not reactivated, accounted remainder is used in full or in part on a dearer exchange, and any uncovered excess is charged like a normal exchange. The exchange screen requires a payment method only when the remainder does not cover the new total. Covered sales are shown as bought with that gift card and are not offered the three classic settlements. The gift-card issuance sale stays outside this flow.
- Gift-card exchange keeps the current coverage workaround for monthly net, reports, commissions, and cash. Today's sales total for a gift-card exchange uses the cash charged that day, not replacement price minus coverage.

## Capabilities

### New Capabilities

- None. Settlement stays inside returns, gift cards, cash, and the existing revenue capabilities.

### Modified Capabilities

- `returns-management`: Classic returns gain the three settlements, cash-refund cash movement, return-origin gift cards, and multi-product classic exchange. Covered jewelry stays exchange-only and is identified as a gift-card purchase.
- `gift-cards`: A return can create a card with no issuance sale. Gift-card exchange asks for a payment method only when cash is due. Spendable balance stays non-reactivable.
- `cash-register`: Expected cash subtracts a cash refund and adds a cash exchange difference. A cash refund that exceeds expected cash is rejected. Classic returns that do not pay cash still leave expected cash unchanged.
- `sales-management`: Replacement sales from a classic exchange exist for stock and history linkage, and are excluded from ordinary sale totals except for the charged difference.
- `dashboard-analytics`: Today, week, month, trends, and payment mix count classic-exchange difference and gift-card-exchange cash due, and do not count a return-origin gift card as a sale.
- `sales-reports`: Aggregates use the same economic amounts as the dashboard for classic exchange and return-origin cards.
- `pos-commission-tiers`: Year-to-date and commission use those same economic amounts.

## Impact

- **Backend**: return settlement, return-origin gift card without issuance sale, classic exchange operation with cash due, cash expected-cash formula, dashboard/report/commission queries. New migration for settlement fields and exchange operation.
- **Frontend**: return wizard settlements, gift-card result link, classic exchange product picker with finding choice, gift-card exchange payment method only when cash is due. UI copy in Spanish.
- **Docs on apply**: EP5 stories in `Documentos/epicas.md` (`HU-EP5-001` and following unused `HU-EP5-006+`), `Documentos/modelo-de-datos.md`, cash and returns guides.
- **Tests**: backend `Method_Scenario_ExpectedResult`; frontend `should [behavior] when [condition]`; Playwright for refund, gift-card settlement, classic exchange, and gift-card exchange cash-due.

## Out of Scope

- Refunding or exchanging a gift-card issuance sale.
- Cash or card refund of an amount that was covered by a gift card, and reactivating spendable balance.
- A per-POS switch that disables gift cards.
- Splitting one settlement across several payment methods.
- Changing the 30-day window, same-POS rule, mandatory category, or multi-sale association.
- Fiscal invoicing and a Customer master.

## Assumptions recorded for review

The clarification pass stopped before every edge was confirmed. These defaults are in the specs unless review changes them:

- Classic exchange rejects a replacement that is the same product as the returned product, matching gift-card exchange.
- One classic settlement cannot mix gift-card-covered sales with uncovered sales.
- Covered sales stay on the gift-card exchange path; the classic return screen identifies them and does not offer refund or a new card.
- Replacement quantities are independent of returned quantities; only the money totals are compared.
