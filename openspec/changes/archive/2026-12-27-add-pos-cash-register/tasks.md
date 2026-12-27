# Tasks

## 1. Data model and POS flag

- [x] 1.1 Add `PointOfSale.AllowCashRegister` default false, `CashMovement`, `CashDiscrepancy`, and `GiftCardExchangeOperation.PointOfSaleId` plus `PaymentMethodId`. Persist the exchange operation on every successful exchange, including when the idempotency key is absent. Create the EF migration. Verify with `dotnet build` from `backend` and by reading the migration for the new columns, tables, and default false.
- [x] 1.2 Expose `allowCashRegister` on POS create, update, list, and get. Reject operator writes with 403. Reject turning the flag off while a session is open with 400. Verify with `dotnet test --filter "FullyQualifiedName~PointOfSale"` from `backend`: `Create_WithoutAllowCashRegister_DefaultsFalse`, `Update_OperatorSetsAllowCashRegister_Forbidden`, and `Update_DisableAllowCashRegisterWhileOpen_BadRequest`.

## 2. Cash register service and expected cash

- [x] 2.1 Implement open, adjust, close, status, and paginated history. Opening stores the physical count. First opening skips the last-close check. Later mismatch returns 409 until confirm with a non-empty comment, then stores `CashDiscrepancy` without changing cash. Adjustments require an open session, a reason, and cannot make expected cash negative. Close uses session expected cash. Verify with `dotnet test --filter "FullyQualifiedName~CashRegister"` from `backend`: `Open_FirstSession_AcceptsCountedAmount`, `Open_CountDiffersFromLastCloseWithoutComment_BadRequest`, `Open_CountDiffersFromLastCloseWithComment_StoresDiscrepancyAndKeepsCount`, `Adjust_WhenClosed_BadRequest`, `Close_CountDiffersWithoutComment_BadRequest`, and `GetHistory_OperatorUnassignedPos_Forbidden`.
- [x] 2.2 Compute expected cash from the last opening window: cash product sales minus coverage, excluding exchange-created sales; cash issuance; cash exchange `CashDue`; cash-in minus cash-out. Classic returns do not change the total. Two sessions on the same day stay separate. Verify with `dotnet test --filter "FullyQualifiedName~CashRegister"` from `backend`: `ExpectedCash_CashRemainderAfterGiftCard_AddsRemainderOnly`, `ExpectedCash_CashIssuance_AddsFaceValue`, `ExpectedCash_CashExchangeDue_AddsCashDueOnly`, `ExpectedCash_CardSale_DoesNotAdd`, `ExpectedCash_ClassicReturn_Unchanged`, and `ExpectedCash_SecondSessionSameDay_IgnoresFirstSessionSales`.

## 3. Closed-register gate

- [x] 3.1 Call the shared gate from single sale, bulk checkout, gift-card issuance, gift-card exchange, and classic return. When `AllowCashRegister` is true and no session is open, return 400 "Hay que abrir la caja antes de continuar." Reassignment stays allowed. Flag off does not block. Verify with `dotnet test --filter "FullyQualifiedName~CashRegister|FullyQualifiedName~Sales|FullyQualifiedName~GiftCard|FullyQualifiedName~Return"` from `backend`: `CreateSale_CashRegisterClosed_BadRequest`, `CreateBulkSales_CashRegisterClosed_BadRequest`, `Issue_CashRegisterClosed_BadRequest`, `Exchange_CashRegisterClosed_BadRequest`, `CreateReturn_CashRegisterClosed_BadRequest`, `Reassign_CashRegisterClosed_Succeeds`, and `CreateSale_CashRegisterFlagOff_Succeeds`.

## 4. Frontend cash page, flag, and banner

- [x] 4.1 Add `AllowCashRegister` to the POS form with title «Gestión de caja» and the help text from the POS spec. Show the flag on create and edit. Verify with `npm test -- src/pages/points-of-sale` from `frontend`: `should show the cash register copy when the edit page opens` and `should default cash register management to off when creating a point of sale`.
- [x] 4.2 Add route `/cash`, menu «Caja» for admin and operator, current cash, open/adjust/close, leftover-session close-then-open, history with discrepancy highlight, and EUR `es-ES` amounts. Operators only see assigned POS. Verify with `npm test -- src/pages/cash` from `frontend`: `should show expected cash when the register is open`, `should show last close amount when the register is closed`, `should require a comment when confirming an opening discrepancy`, and `should highlight a closing discrepancy when history loads`.
- [x] 4.3 Show a persistent Layout 8 banner when the POS in use has the flag on and the register is closed or a session is still open. Disable submit on sale, cart, gift-card issue, exchange, and return while closed, and show the API message if the call still happens. Verify with `npm test -- src/pages/sales src/pages/gift-cards src/pages/returns src/components/layouts` from `frontend`: `should show the closed register banner when cash management is on and the register is closed`, `should block sale submit when the register is closed`, and `should hide the cash banner when cash management is off`.
- [x] 4.4 Cover open, cash-in, close with discrepancy, and blocked sale in Playwright. Verify with `npm run test:e2e -- e2e/cash-register.spec.ts` from `frontend`.

## 5. Documentation

- [x] 5.1 Add EP8 historias for the cash-register flag, open/close/adjust, discrepancy review, and closed-register gate, following `Documentos/Procedimientos/Procedimiento-UserStories.md`, and link them from `Documentos/epicas.md`. Update `Documentos/modelo-de-datos.md` with `AllowCashRegister`, `CashMovement`, and `CashDiscrepancy`. Add `Documentos/Guias/caja.md` in Spanish. Note that a later returns change must subtract cash refunds from expected cash. Verify by reading those files and confirming the new historia links exist and the returns follow-up is written down.

## 6. Integration check

- [x] 6.1 Run `dotnet test` from `backend` and `npm test` from `frontend`. Verify both commands exit 0.

## Workflow follow-up

- Archive the change after review, including spec sync and Documentos sync.
