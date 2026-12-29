# Spec Delta

## ADDED Requirements

### Requirement: Classic return settlement choice
After eligible sales without gift-card coverage are selected, the system SHALL require one settlement: money refund, new gift card, or exchange. The settled amount SHALL be the sum of unit price times returned quantity. A request that mixes covered and uncovered sales SHALL be rejected.

#### Scenario: Multi-sale amount is the sum of returned lines
- **GIVEN** two uncovered sales of the same product at 40.00 EUR and 50.00 EUR
- **WHEN** the user returns 1 unit from each sale
- **THEN** the settled amount is 90.00 EUR

#### Scenario: Mixed covered and uncovered sales are rejected
- **GIVEN** one uncovered sale and one sale with gift-card coverage
- **WHEN** the user submits both in one classic settlement
- **THEN** the system returns 400 Bad Request
- **AND** does not create a return or change stock

### Requirement: Money refund settlement
A money refund SHALL require a payment method assigned and active on the POS, excluding `GIFT_CARD`. The default SHALL be the method of the first sale in the eligible list. If that method is not selectable, the operator SHALL choose another. A cash refund SHALL reduce expected cash when cash-register management is on.

#### Scenario: Default method is the first listed sale
- **GIVEN** eligible uncovered sales ordered as currently listed
- **AND** the first sale was paid with Bizum
- **WHEN** the operator opens money refund
- **THEN** the payment method defaults to Bizum

#### Scenario: Cash refund reduces expected cash
- **GIVEN** POS A with AllowCashRegister true, an open session, and expected cash 80.00 EUR
- **WHEN** the operator refunds 30.00 EUR in cash
- **THEN** the return is stored
- **AND** expected cash is 50.00 EUR

#### Scenario: Cash refund above expected cash is rejected
- **GIVEN** POS A with AllowCashRegister true, an open session, and expected cash 20.00 EUR
- **WHEN** the operator tries to refund 20.01 EUR in cash
- **THEN** the system returns 400 Bad Request
- **AND** the message explains that there is not enough cash in the drawer
- **AND** no return is stored
- **AND** expected cash stays 20.00 EUR

### Requirement: Gift card settlement
A gift-card settlement SHALL be allowed at every active POS. POS and amount SHALL come from the return. Expiry SHALL default to today plus the smallest remaining return-window days among the selected sales, and SHALL be strictly after today. Holder name SHALL stay optional. The system SHALL create the card with no revenue sale. The success result SHALL include a link that opens the card page in a new browser tab.

#### Scenario: Return creates a card without a day sale
- **GIVEN** an uncovered return whose settled amount is 75.00 EUR at POS A
- **WHEN** the operator confirms gift-card settlement with holder "Ana"
- **THEN** the system creates a card on POS A for 75.00 EUR with holder "Ana"
- **AND** no sale is added to that day's sales total
- **AND** the result includes the card identifier for a new-tab link

#### Scenario: Default expiry uses the shortest remaining window
- **GIVEN** selected sales with 12 and 5 days remaining
- **AND** today is not the last valid default day
- **WHEN** the operator opens gift-card settlement
- **THEN** the default expiry is today plus 5 days

#### Scenario: Zero remaining days defaults to tomorrow
- **GIVEN** a selected sale with 0 days remaining
- **WHEN** the operator opens gift-card settlement
- **THEN** the default expiry is the next UTC calendar day

### Requirement: Classic exchange settlement
A classic exchange SHALL accept one or more replacement products, each with quantity at least 1. Every replacement SHALL differ from the returned product. Returned sales SHALL restore stored components. Each replacement SHALL use the same component and price rules as a sale. If the new total is less than or equal to the returned total, the system SHALL charge nothing and SHALL refund nothing. If the new total is higher, the system SHALL charge only the difference with one POS payment method.

#### Scenario: Same price exchange charges nothing
- **GIVEN** a returned total of 80.00 EUR
- **WHEN** the operator exchanges for replacements totaling 80.00 EUR
- **THEN** the system creates the return and the replacement sales
- **AND** the charged difference is 0.00 EUR

#### Scenario: Cheaper exchange refunds nothing
- **GIVEN** a returned total of 80.00 EUR
- **WHEN** the operator exchanges for replacements totaling 60.00 EUR
- **THEN** the charged difference is 0.00 EUR
- **AND** no money is refunded
- **AND** the screen states that the difference is not returned

#### Scenario: Dearer exchange charges only the difference
- **GIVEN** a returned total of 80.00 EUR
- **WHEN** the operator exchanges for replacements totaling 120.00 EUR paid in cash
- **THEN** the charged difference is 40.00 EUR
- **AND** expected cash increases by 40.00 EUR when cash-register management is on

#### Scenario: Same product replacement is rejected
- **GIVEN** a return of product P
- **WHEN** the only replacement is product P
- **THEN** the system returns 400 Bad Request
- **AND** does not create a return or replacement sale

#### Scenario: Replacement pendant uses finding price
- **GIVEN** a POS with AllowComponentSelection true
- **AND** a new colgante whose official price is 100.00 and whose default Cadena has master sale price 10.00
- **AND** another in-stock Cadena has master sale price 20.00
- **WHEN** the operator exchanges for that colgante and selects the dearer Cadena
- **THEN** the replacement sale price is 110.00
- **AND** that Cadena quantity decreases by the replacement quantity

### Requirement: Covered sales stay exchange-only
A jewelry sale with gift-card coverage SHALL NOT use money refund, new gift card, or classic exchange. The eligible list SHALL include that sale, identify the gift card, and offer only the existing gift-card exchange. The issuance sale SHALL stay excluded.

#### Scenario: Covered sale is listed and marked
- **GIVEN** a sale with gift-card coverage and code GC-ABC123
- **WHEN** the user requests eligible sales for that product and POS
- **THEN** the sale appears in the list
- **AND** the list shows that it was bought with gift card GC-ABC123
- **AND** classic settlements are not offered for that sale

## MODIFIED Requirements

### Requirement: Eligible Sales Query

The system SHALL provide an endpoint to query sales eligible for return association, filtering by product, point of sale, and 30-day window, calculating remaining available quantities. Gift card issuance sales SHALL be excluded. Jewelry sales with gift-card coverage SHALL be included and marked with the gift card code.

#### Scenario: Query eligible sales for product

- **WHEN** user requests eligible sales for product at specific POS
- **THEN** system returns sales matching criteria:
  - Same ProductId
  - Same PointOfSaleId
  - SaleDate within last 30 days
  - Available quantity > 0 (Sale.Quantity - already returned quantity)
  - Not a gift card issuance sale
- **AND** results include: saleId, saleDate, originalQuantity, availableForReturn, unitPrice, paymentMethod
- **AND** a covered sale also includes the gift card code
- **AND** results ordered by SaleDate descending (most recent first)

#### Scenario: Calculate available quantity per sale

- **WHEN** sale has Quantity = 5
- **AND** previous returns have used 2 units from this sale (SUM of ReturnSale.Quantity)
- **THEN** availableForReturn = 3
- **AND** sale appears in eligible list with available = 3

#### Scenario: Exclude fully returned sales

- **WHEN** sale has Quantity = 2
- **AND** previous returns have used all 2 units
- **THEN** availableForReturn = 0
- **AND** sale does NOT appear in eligible sales list

#### Scenario: No eligible sales found

- **WHEN** product has no sales at POS within 30 days
- **OR** all sales are fully returned
- **THEN** system returns empty list
- **AND** frontend displays: "No hay ventas elegibles para devolución"

#### Scenario: Exclude a sale linked to a gift card

- **GIVEN** a sale within 30 days at the requested POS with available quantity
- **AND** that sale has gift-card coverage
- **WHEN** the user requests eligible sales for that product and POS
- **THEN** the sale is present in the list
- **AND** the sale is marked with its gift card code
- **AND** classic money refund, gift-card settlement, and classic exchange are not offered for that sale

#### Scenario: Exclude a gift card issuance sale

- **GIVEN** a gift card issuance sale within 30 days at the requested POS
- **WHEN** the user requests eligible sales for the system gift-card product at that POS
- **THEN** that issuance sale is absent from the list

### Requirement: Classic returns require an open cash register when enabled
When a point of sale has `AllowCashRegister = true` and no open cash session, the system SHALL reject classic return registration, including money refund, gift-card settlement, and classic exchange. The message SHALL be "Hay que abrir la caja antes de continuar." A gift-card settlement or a non-cash refund SHALL NOT change expected cash. A cash refund or a cash exchange difference SHALL change expected cash.

#### Scenario: Return rejected while the register is closed
- **GIVEN** an assigned operator and POS A with AllowCashRegister true and no open session
- **WHEN** the operator registers a classic return at POS A
- **THEN** the system returns 400 Bad Request
- **AND** the message is "Hay que abrir la caja antes de continuar."
- **AND** no return is stored

#### Scenario: Return succeeds while the register is open and does not change cash
- **GIVEN** POS A with AllowCashRegister true, an open session, and expected cash 40.00 EUR
- **WHEN** an assigned operator registers a valid classic money refund paid by a non-cash method at POS A
- **THEN** the system creates the return
- **AND** expected cash stays 40.00 EUR
