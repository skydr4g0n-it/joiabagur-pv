# Tasks

## 1. Data model and migration

- [x] 1.1 Add classic-exchange difference amount, compensation, refund method, and gift-card id, then verify the EF migration builds and existing exchange rows read as compensation none
- [x] 1.2 Update `Documentos/modelo-de-datos.md` for those classic-exchange fields and verify the documented fields match the migration

## 2. Classic cheaper-exchange compensation

- [x] 2.1 Persist cheaper-exchange compensation none by default, including omitted compensation, and verify `CreateReturn_ExchangeCheaperNone_StoresDifferenceWithoutRefundOrCard` and `CreateReturn_ExchangeCheaperOmittedCompensation_TreatedAsNone`
- [x] 2.2 Create a return-origin gift card for the difference with expiry and optional holder, and verify `CreateReturn_ExchangeCheaperGiftCard_CreatesDifferenceCardWithoutSale`, `CreateReturn_ExchangeCheaperGiftCard_AllowsNullHolder`, and `CreateReturn_ExchangeCheaperGiftCard_OneCentDifference`
- [x] 2.3 Reject invalid gift-card compensation and verify `CreateReturn_ExchangeCheaperGiftCardMissingExpiry_Rejected`, `CreateReturn_ExchangeCheaperGiftCardExpiryToday_Rejected`, and `CreateReturn_ExchangeCheaperGiftCardHolderTooLong_Rejected`
- [x] 2.4 Refund only the difference with the same money-refund method rules and verify `CreateReturn_ExchangeCheaperMoneyRefund_RefundsDifferenceOnly`, `CreateReturn_ExchangeCheaperMoneyRefundMissingMethod_Rejected`, `CreateReturn_ExchangeCheaperMoneyRefundGiftCardMethod_Rejected`, and `CreateReturn_ExchangeCheaperMoneyRefundInactiveMethod_Rejected`
- [x] 2.5 Reject gift-card or money compensation when the exchange is same-price or dearer, and verify `CreateReturn_ExchangeSamePriceCompensation_Rejected` and `CreateReturn_ExchangeDearerCompensation_Rejected`
- [x] 2.6 Keep multi-sale snapshots, multiple replacements, and finding prices in the difference, and verify `CreateReturn_ExchangeCheaperMultiSale_CardUsesSnapshotSum`, `CreateReturn_ExchangeCheaperTwoReplacements_RefundsCombinedDifference`, and `CreateReturn_ExchangeCheaperFindingPrice_UsesPlannedTotal`
- [x] 2.7 Keep existing exchange guards and stock effects, and verify `CreateReturn_ExchangeSamePrice_CashDueZero`, `CreateReturn_ExchangeDearer_ChargesDifference`, `CreateReturn_ExchangeSameProduct_Rejected`, `CreateReturn_ExchangeCheaper_RestoresReturnedStockAndDecrementsReplacement`, and `CreateReturn_MixedCoverage_Rejected`
- [x] 2.8 Return compensation fields on history and detail and verify `GetReturnsHistory_ExchangeCheaperGiftCard_IncludesCompensation`, `GetReturnById_ExchangeCheaperMoneyRefund_IncludesMethodAndDifference`, and `GetReturnById_ExchangeCheaperNone_IncludesDifference`

## 3. Gift cards

- [x] 3.1 Redeem a cheaper-exchange difference card with existing one-use rules and verify `Redeem_ExchangeDifferenceCard_SpendableGoesToZero` and `GetGiftCard_ExchangeDifferenceCard_HasNoIssuanceSale`
- [x] 3.2 Keep gift-card exchange downgrade on accounted remainder and verify `Exchange_CoveredDowngrade_RestoresRemainderWithoutNewCard`

## 4. Cash register

- [x] 4.1 Stop subtracting the original cash-sale amount of a classic exchange and verify `ExpectedCash_SameSessionSamePriceExchange_KeepsOriginalCashSale` and `ExpectedCash_SameSessionDearerCashExchange_AddsOnlyCashDue`
- [x] 4.2 Leave expected cash unchanged for cheaper none and gift-card compensation, including a previous-session cash sale, and verify `ExpectedCash_CheaperExchangeNone_Unchanged`, `ExpectedCash_CheaperExchangeGiftCard_Unchanged`, and `ExpectedCash_PreviousSessionCheaperExchangeNone_Unchanged`
- [x] 4.3 Subtract only a cash refund of the difference, reject insufficient cash, keep non-cash refunds unchanged, and reject a closed register; verify `ExpectedCash_CheaperExchangeCashRefund_DecreasesByDifferenceOnly`, `CreateReturn_CheaperExchangeCashRefundExceedsExpected_Rejected`, `ExpectedCash_CheaperExchangeNonCashRefund_Unchanged`, and `CreateReturn_CheaperExchangeGiftCardClosedRegister_Rejected`
- [x] 4.4 Keep existing cash refunds, full gift-card settlement, and gift-card exchange cash due, and verify `ExpectedCash_ClassicCashRefund_Decreases`, `ExpectedCash_ClassicGiftCardSettlement_Unchanged`, and `ExpectedCash_CashExchangeDue_AddsCashDueOnly`

## 5. Frontend return flow

- [x] 5.1 Show none, gift card, and money refund only when the replacement total is lower, defaulting to none, and verify `should default cheaper exchange compensation to none when replacement total is lower` and `should hide difference compensation when replacement total is equal or higher`
- [x] 5.2 Reuse gift-card expiry defaults and holder on cheaper gift-card compensation, and verify `should default cheaper gift-card expiry to the smallest remaining window when gift-card compensation is selected` and `should open the difference gift card in a new tab when cheaper gift-card compensation succeeds`
- [x] 5.3 Reuse refund-method defaults on cheaper money compensation and verify `should default cheaper money refund method to the first listed sale when money compensation is selected`
- [x] 5.4 Show compensation, difference, method, and card on return history and detail, and verify `should show cheaper exchange compensation on return detail when the return is an exchange`
- [x] 5.5 Keep existing full money-refund and full gift-card settlement screens working and verify `should default refund method to the first listed sale when money refund is selected` and `should open the created gift card in a new tab when gift-card settlement succeeds`
- [x] 5.6 Add Playwright coverage for cheaper none, cheaper gift card, cheaper money refund, same-price exchange, dearer exchange, full money refund, and full gift-card settlement, and verify those specs pass

## 6. Documentation

- [x] 6.1 Update `HU-EP5-008`, `Documentos/epicas.md`, and `Documentos/Guias/caja.md` for the three cheaper-exchange compensations and the expected-cash rule, and verify the story remains linked from the epic

## 7. Integration

- [x] 7.1 Run backend tests for returns, gift cards, cash, dashboard, reports, and commission, plus frontend unit tests and the Playwright settlement specs, and verify they pass without changing dashboard or report economic amounts

## Workflow follow-up

- Archive the change after review, including spec sync and Documentos sync.
- Verify the archived result.