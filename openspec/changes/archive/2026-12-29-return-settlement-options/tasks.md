# Tasks

## 1. Data model and migration

- [x] 1.1 Add `Return` settlement fields, `ClassicExchangeOperation`, nullable `GiftCard.IssuanceSaleId`, and `GiftCard.Origin`, then verify the EF migration builds and existing cards default to purchase origin
- [x] 1.2 Update `Documentos/modelo-de-datos.md` for the new return settlement, classic exchange operation, and return-origin card fields, and verify the documented fields match the migration

## 2. Classic return settlements

- [x] 2.1 Extend eligible-sale listing to include covered jewelry with gift-card code and keep issuance sales excluded; verify `GetEligibleSales_CoveredSale_IncludesGiftCardCode` and `GetEligibleSales_IssuanceSale_Excluded`
- [x] 2.2 Implement money-refund settlement with default method from the first listed sale and reject mixed covered/uncovered selections; verify `CreateReturn_MoneyRefund_StoresMethod` and `CreateReturn_MixedCoverage_Rejected`
- [x] 2.3 Implement gift-card settlement that creates a return-origin card with no issuance sale and default expiry rules; verify `CreateReturn_GiftCardSettlement_CreatesCardWithoutSale` and `CreateReturn_ZeroDaysRemaining_ExpiryTomorrow`
- [x] 2.4 Implement classic exchange for one or more different products, finding restore/plan, same-or-cheaper zero charge, and dearer difference; verify `CreateReturn_ExchangeSamePrice_CashDueZero`, `CreateReturn_ExchangeCheaper_NoRefund`, `CreateReturn_ExchangeDearer_ChargesDifference`, and `CreateReturn_ExchangeSameProduct_Rejected`
- [x] 2.5 Update return history/detail DTOs with settlement type, refund method, card id, and exchange cash due; verify `GetReturnById_GiftCardSettlement_IncludesCardId`

## 3. Cash register

- [x] 3.1 Subtract classic cash refunds and add classic-exchange cash due in expected cash, and reject a cash refund above expected cash; verify `ExpectedCash_ClassicCashRefund_Decreases`, `ExpectedCash_ClassicExchangeCashDue_AddsDifference`, and `CreateReturn_CashRefundExceedsExpected_Rejected`
- [x] 3.2 Keep non-cash refunds and gift-card settlements from changing expected cash; verify `ExpectedCash_ClassicGiftCardSettlement_Unchanged`

## 4. Gift cards

- [x] 4.1 Allow gift-card exchange without a selectable payment method when cash due is 0 and persist `GIFT_CARD` on those replacement sales; verify `Exchange_RemainderCoversUpgrade_PaymentMethodNotRequired` and `Exchange_CashDuePositive_PaymentMethodRequired`
- [x] 4.2 Redeem a return-origin card with existing one-use rules; verify `Redeem_ReturnOriginCard_SpendableGoesToZero`

## 5. Revenue, dashboard, reports, commission

- [x] 5.1 Add a shared economic-amount helper that counts classic-exchange difference, gift-card-exchange cash due, and full jewelry amount on return-origin redemption; verify unit tests for those three cases
- [x] 5.2 Use that helper in dashboard today/week/month totals; verify `Dashboard_GiftCardExchangeLaterDay_AddsCashDueOnly`, `Dashboard_ClassicSamePriceExchange_AddsZero`, and `Dashboard_ReturnOriginCard_AddsZero`
- [x] 5.3 Use that helper in sales-report `totalAmount` and commission YTD; verify `SalesReport_ClassicExchange_CountsDifferenceOnly` and `Commission_ReturnOriginCard_AddsNothingUntilRedeemed`

## 6. Frontend

- [x] 6.1 Extend `/returns/new` with settlement choice, default refund method, cash-shortage error, gift-card expiry/holder, and new-tab card link; verify frontend tests `should default refund method to the first listed sale when money refund is selected` and `should open the created gift card in a new tab when gift-card settlement succeeds`
- [x] 6.2 Add classic exchange product lines with finding choice and cheaper-exchange notice; verify `should state that a cheaper exchange does not refund the difference when replacement total is lower`
- [x] 6.3 Mark covered eligible sales with the gift-card code and route them to gift-card exchange; verify `should show the gift card code when an eligible sale has coverage`
- [x] 6.4 Hide gift-card exchange payment method when preview cash due is 0 and subtract accounted remainder in the preview; verify `should hide payment method when accounted remainder covers the exchange`
- [x] 6.5 Add Playwright coverage for cash refund, gift-card settlement, classic exchange, and gift-card exchange with zero cash due, and verify those specs pass

## 7. Documentation and integration

- [x] 7.1 Add EP5 stories `HU-EP5-006` onward and update `Documentos/epicas.md`, returns/cash/gift-card guides, and verify the new stories are linked from the epic
- [x] 7.2 Run backend tests for returns, cash, gift cards, dashboard, reports, and commission, plus frontend unit tests and the new Playwright specs, and verify they pass

## Workflow follow-up

- Archive the change after review, including spec sync and Documentos sync.
- Verify the archived result.
