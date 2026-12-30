# Spec Delta

## ADDED Requirements

### Requirement: Cheaper classic exchange difference compensation
When a classic exchange replacement total is lower than the returned total, the system SHALL require one difference compensation: none, a new gift card for the difference, or a money refund of the difference. The difference SHALL be returned total minus replacement total. The operator SHALL NOT edit that amount. An omitted compensation on a cheaper exchange SHALL mean none. Same-price and dearer exchanges SHALL reject a gift-card or money compensation of a difference.

#### Scenario: Cheaper exchange defaults to no compensation
- **GIVEN** a returned total of 80.00 EUR
- **WHEN** the operator exchanges for replacements totaling 60.00 EUR and leaves compensation as none
- **THEN** the charged difference is 0.00 EUR
- **AND** no money is refunded
- **AND** no gift card is created
- **AND** the stored compensation is none with difference 20.00 EUR

#### Scenario: Cheaper exchange creates a gift card for the difference
- **GIVEN** a returned total of 80.00 EUR at POS A
- **WHEN** the operator exchanges for replacements totaling 60.00 EUR and chooses gift-card compensation with holder "Ana" and a valid expiry
- **THEN** the system creates a return-origin card on POS A for 20.00 EUR with holder "Ana"
- **AND** no issuance sale is created
- **AND** the charged difference is 0.00 EUR
- **AND** the result includes the card identifier for a new-tab link

#### Scenario: Gift-card compensation reuses expiry defaults
- **GIVEN** selected uncovered sales with 12 and 5 days remaining
- **AND** today is not the last valid default day
- **WHEN** the operator opens gift-card compensation on a cheaper exchange
- **THEN** the default expiry is today plus 5 days

#### Scenario: Zero remaining days defaults gift-card expiry to tomorrow
- **GIVEN** a selected sale with 0 days remaining
- **WHEN** the operator opens gift-card compensation on a cheaper exchange
- **THEN** the default expiry is the next UTC calendar day

#### Scenario: Gift-card compensation without expiry is rejected
- **GIVEN** a cheaper classic exchange
- **WHEN** the operator chooses gift-card compensation without an expiry date
- **THEN** the system returns 400 Bad Request
- **AND** no return, replacement sale, or gift card is stored

#### Scenario: Gift-card compensation with expiry today is rejected
- **GIVEN** a cheaper classic exchange
- **WHEN** the operator chooses gift-card compensation with expiry equal to today UTC
- **THEN** the system returns 400 Bad Request
- **AND** the message states that expiry must be after today
- **AND** nothing is stored

#### Scenario: Holder longer than 100 characters is rejected
- **GIVEN** a cheaper classic exchange
- **WHEN** the operator chooses gift-card compensation with a holder name of 101 characters
- **THEN** the system returns 400 Bad Request
- **AND** nothing is stored

#### Scenario: Optional holder may be omitted
- **GIVEN** a cheaper classic exchange
- **WHEN** the operator chooses gift-card compensation with a valid expiry and no holder
- **THEN** the card is created with a null holder
- **AND** the nominal amount equals the difference

#### Scenario: Difference of one cent can become a gift card
- **GIVEN** a returned total of 40.00 EUR
- **WHEN** the operator exchanges for replacements totaling 39.99 EUR and chooses gift-card compensation
- **THEN** the card nominal and spendable balance are 0.01 EUR

#### Scenario: Cheaper exchange refunds only the difference in money
- **GIVEN** a returned total of 80.00 EUR
- **WHEN** the operator exchanges for replacements totaling 60.00 EUR and chooses money refund with Bizum
- **THEN** the refunded amount is 20.00 EUR
- **AND** the stored refund method is Bizum
- **AND** the charged difference is 0.00 EUR
- **AND** no gift card is created

#### Scenario: Money refund of the difference defaults to the first listed sale method
- **GIVEN** eligible uncovered sales ordered as currently listed
- **AND** the first sale was paid with Bizum
- **WHEN** the operator opens money-refund compensation on a cheaper exchange
- **THEN** the refund method defaults to Bizum

#### Scenario: Money refund of the difference requires a selectable method
- **GIVEN** a cheaper classic exchange
- **WHEN** the operator chooses money refund without a payment method
- **THEN** the system returns 400 Bad Request
- **AND** nothing is stored

#### Scenario: Gift-card payment method cannot refund the difference
- **GIVEN** a cheaper classic exchange
- **WHEN** the operator chooses money refund with `GIFT_CARD`
- **THEN** the system returns 400 Bad Request
- **AND** nothing is stored

#### Scenario: Inactive or unassigned refund method is rejected
- **GIVEN** a cheaper classic exchange
- **WHEN** the operator chooses money refund with a method that is not assigned and active on the POS
- **THEN** the system returns 400 Bad Request
- **AND** nothing is stored

#### Scenario: Cash refund of the difference above expected cash is rejected
- **GIVEN** POS A with AllowCashRegister true, an open session, and expected cash 10.00 EUR
- **WHEN** the operator refunds a 20.00 EUR cheaper-exchange difference in cash
- **THEN** the system returns 400 Bad Request
- **AND** the message explains that there is not enough cash in the drawer
- **AND** no return, replacement sale, or cash movement is stored
- **AND** expected cash stays 10.00 EUR

#### Scenario: Same-price exchange hides difference compensation
- **GIVEN** a returned total of 80.00 EUR
- **WHEN** the operator exchanges for replacements totaling 80.00 EUR
- **THEN** the screen does not offer difference compensation
- **AND** a request that asks for gift-card or money compensation is rejected

#### Scenario: Dearer exchange hides difference compensation
- **GIVEN** a returned total of 80.00 EUR
- **WHEN** the operator exchanges for replacements totaling 120.00 EUR
- **THEN** the screen asks only for the 40.00 EUR charge method
- **AND** a request that asks for gift-card or money compensation of a difference is rejected

#### Scenario: Finding price can make an exchange cheaper
- **GIVEN** a returned total of 80.00 EUR
- **AND** a replacement whose finding-adjusted price is 60.00 EUR
- **WHEN** the operator selects that finding
- **THEN** the difference compensation choices appear for 20.00 EUR

#### Scenario: Multi-sale returned total uses the sum of snapshots
- **GIVEN** two uncovered sales returned at 40.00 EUR and 50.00 EUR
- **WHEN** the operator exchanges for replacements totaling 70.00 EUR and chooses gift-card compensation
- **THEN** the card nominal is 20.00 EUR

#### Scenario: Several cheaper replacements use the combined new total
- **GIVEN** a returned total of 80.00 EUR
- **WHEN** the operator exchanges for two replacements totaling 60.00 EUR and chooses money refund
- **THEN** the refunded amount is 20.00 EUR

#### Scenario: Success opens the difference card in a new tab
- **GIVEN** a cheaper classic exchange settled with gift-card compensation
- **WHEN** the return succeeds
- **THEN** the UI opens the created card page in a new browser tab

#### Scenario: Cheaper exchange gift-card compensation rejected while the register is closed
- **GIVEN** POS A with AllowCashRegister true and no open session
- **WHEN** the operator registers a cheaper classic exchange with gift-card compensation
- **THEN** the system returns 400 Bad Request
- **AND** the message is "Hay que abrir la caja antes de continuar."
- **AND** no return or gift card is stored

### Requirement: Cheaper exchange compensation is visible on history and detail
Return history and return detail SHALL show, for a classic exchange, the difference compensation, the difference amount, the refund method when the compensation is money, and the created card identifier when the compensation is a gift card.

#### Scenario: History and detail show gift-card compensation
- **GIVEN** a cheaper classic exchange compensated with a 20.00 EUR gift card
- **WHEN** an authorized user opens return history and the return detail
- **THEN** both show gift-card compensation, difference 20.00 EUR, and the card identifier

#### Scenario: History and detail show money compensation
- **GIVEN** a cheaper classic exchange compensated with a 20.00 EUR Bizum refund
- **WHEN** an authorized user opens return history and the return detail
- **THEN** both show money compensation, difference 20.00 EUR, and Bizum

#### Scenario: History and detail show no compensation
- **GIVEN** a cheaper classic exchange left with no compensation
- **WHEN** an authorized user opens return history and the return detail
- **THEN** both show no compensation and difference 20.00 EUR

## MODIFIED Requirements

### Requirement: Classic exchange settlement
A classic exchange SHALL accept one or more replacement products, each with quantity at least 1. Every replacement SHALL differ from the returned product. Returned sales SHALL restore stored components. Each replacement SHALL use the same component and price rules as a sale. A same-price exchange SHALL charge nothing. A cheaper exchange SHALL charge nothing and apply the chosen difference compensation. A dearer exchange SHALL charge only the difference with one POS payment method.

#### Scenario: Same price exchange charges nothing
- **GIVEN** a returned total of 80.00 EUR
- **WHEN** the operator exchanges for replacements totaling 80.00 EUR
- **THEN** the system creates the return and the replacement sales
- **AND** the charged difference is 0.00 EUR

#### Scenario: Cheaper exchange refunds nothing
- **GIVEN** a returned total of 80.00 EUR
- **WHEN** the operator exchanges for replacements totaling 60.00 EUR and leaves compensation as none
- **THEN** the charged difference is 0.00 EUR
- **AND** no money is refunded
- **AND** no gift card is created
- **AND** the screen offers none, gift card, or money refund for the 20.00 EUR difference, with none selected by default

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

### Requirement: Return History and Queries

The system SHALL provide return history with filtering capabilities, applying role-based access control for visibility. All list responses MUST eager-load the associated `Sale` entity for each `ReturnSale` so that sale date and payment method are always available without requiring a separate detail request. List and detail SHALL include classic-exchange difference compensation when the return is an exchange.

#### Scenario: View return history with filters

- **WHEN** authenticated user requests GET /api/returns
- **AND** applies optional filters (date range, product, point of sale, category)
- **THEN** system returns paginated list (max 50 per page)
- **AND** includes: returnId, returnDate, product (SKU, name), quantity, category, reason, user, pointOfSale, totalValue
- **AND** each entry's `associatedSales` array includes `saleDate` populated from the actual Sale entity (never a default/fallback date)
- **AND** a classic exchange entry includes difference compensation, difference amount, refund method when money, and card identifier when a gift card was created
- **AND** applies role-based POS filtering

#### Scenario: Associated sale date is always present in list response

- **WHEN** authenticated user requests GET /api/returns (list endpoint)
- **THEN** every `associatedSales[].saleDate` is a valid ISO 8601 timestamp matching the original sale's `SaleDate`
- **AND** the date is NEVER `0001-01-01T00:00:00` (DateTime.MinValue) regardless of query scope

#### Scenario: Default date range

- **WHEN** user requests return history without date range
- **THEN** system defaults to last 30 days
- **AND** displays returns within that period

#### Scenario: View return details

- **WHEN** user requests GET /api/returns/{id}
- **THEN** system returns full return details
- **AND** includes associated sales with quantities and prices
- **AND** includes photo URL if exists
- **AND** includes inventory movement reference
- **AND** a classic exchange includes difference compensation, difference amount, refund method when money, and card identifier when a gift card was created
- **AND** admin can view any return, operator can view only assigned POS returns

#### Scenario: Calculate total return value

- **WHEN** displaying return details or history
- **THEN** totalValue = SUM(ReturnSale.Quantity * ReturnSale.UnitPrice)
- **AND** value is displayed in Euro format (es-ES locale)
