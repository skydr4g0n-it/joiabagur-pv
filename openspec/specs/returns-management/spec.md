# returns-management Specification

## Purpose

Process customer returns against prior sales within policy rules, restore inventory, and record categorized refund transactions.

## Requirements

### Requirement: Return Registration with Sale Association

The system SHALL allow administrators and operators to register product returns by associating them with one or more original sales from the same point of sale within a 30-day window. Returns automatically increment stock and create inventory movement records. A jewelry sale with gift-card coverage SHALL NOT be accepted by this classic return flow. The gift card issuance sale SHALL NOT be accepted by this classic return flow.

#### Scenario: Create return associated with single sale

- **WHEN** authenticated user (admin or operator) selects product to return
- **AND** selects point of sale (operator: from assigned POS only)
- **AND** system displays eligible sales (same product, same POS, within 30 days, with available quantity)
- **AND** user selects one sale and enters quantity to return (<= available quantity)
- **AND** user selects return category (required)
- **AND** optionally enters reason text
- **AND** optionally attaches photo
- **THEN** system creates Return record with total quantity
- **AND** creates ReturnSale record linking return to sale with quantity and price snapshot
- **AND** creates InventoryMovement record with type "Return" (positive quantity change)
- **AND** updates Inventory.Quantity atomically (increment by returned quantity)
- **AND** returns success with return ID

#### Scenario: Create return associated with multiple sales

- **WHEN** user selects product to return with quantity > available in single sale
- **AND** system shows multiple eligible sales with available quantities
- **AND** user selects multiple sales and distributes return quantity across them
- **AND** total distributed quantity equals requested return quantity
- **AND** each sale's distributed quantity <= that sale's available quantity
- **THEN** system creates Return record with total quantity
- **AND** creates multiple ReturnSale records (one per selected sale)
- **AND** each ReturnSale stores quantity and price snapshot from respective Sale.Price
- **AND** creates single InventoryMovement with total quantity change
- **AND** returns success

#### Scenario: Partial return from multi-unit sale

- **WHEN** original sale has Quantity = 5
- **AND** user creates return with Quantity = 2
- **THEN** system creates Return with Quantity = 2
- **AND** ReturnSale records quantity = 2 from that sale
- **AND** sale still has 3 units available for future returns
- **AND** stock increments by 2

#### Scenario: Reject return exceeding available quantity

- **WHEN** user attempts to return quantity > total available across eligible sales
- **THEN** system returns 400 Bad Request
- **AND** displays error: "Cantidad a devolver excede las unidades disponibles. Disponible: X"
- **AND** does not create return record

#### Scenario: Reject return outside 30-day window

- **WHEN** user attempts to associate return with sale older than 30 days
- **THEN** sale does not appear in eligible sales list
- **AND** if all sales are outside window, system displays: "No hay ventas elegibles para devolución en los últimos 30 días"

#### Scenario: Reject return at different point of sale

- **WHEN** user attempts to create return at POS different from sale's POS
- **THEN** system returns 400 Bad Request
- **AND** displays error: "La devolución debe realizarse en el mismo punto de venta de la venta original"

#### Scenario: Reject return with already-returned quantity

- **WHEN** sale has Quantity = 3
- **AND** previous return already used 2 units from this sale
- **THEN** eligible sales shows available = 1 for this sale
- **AND** user cannot return more than 1 unit from this sale

#### Scenario: Reject classic return of a gift-card-linked sale

- **GIVEN** a product sale with gift-card coverage
- **WHEN** the user submits that sale to the classic return endpoint
- **THEN** the system returns 400 Bad Request
- **AND** does not create a return or change stock

#### Scenario: Reject classic return of a gift card issuance sale

- **GIVEN** a sale that is the issuance sale of a gift card
- **WHEN** the user submits that sale to the classic return endpoint
- **THEN** the system returns 400 Bad Request
- **AND** does not create a return or change stock

### Requirement: Return Category Classification

The system SHALL require a return category for every return, enabling analytics and pattern detection. Categories are predefined and mandatory, while free-text reason remains optional.

#### Scenario: Select mandatory return category

- **WHEN** user creates return
- **THEN** system requires selection of one category from: Defectuoso, TamañoIncorrecto, NoSatisfecho, Otro
- **AND** return cannot be submitted without category selection
- **AND** category is stored in Return.ReturnCategory

#### Scenario: Add optional reason text

- **WHEN** user creates return
- **AND** optionally enters reason text (max 500 characters)
- **THEN** reason is stored in Return.Reason
- **AND** reason appears in return history and details

#### Scenario: Create return without reason text

- **WHEN** user creates return without entering reason
- **THEN** Return.Reason is stored as null
- **AND** return is created successfully with category only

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

### Requirement: Covered sales stay exchange-only
A jewelry sale with gift-card coverage SHALL NOT use money refund, new gift card, or classic exchange. The eligible list SHALL include that sale, identify the gift card, and offer only the existing gift-card exchange. The issuance sale SHALL stay excluded.

#### Scenario: Covered sale is listed and marked
- **GIVEN** a sale with gift-card coverage and code GC-ABC123
- **WHEN** the user requests eligible sales for that product and POS
- **THEN** the sale appears in the list
- **AND** the list shows that it was bought with gift card GC-ABC123
- **AND** classic settlements are not offered for that sale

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

### Requirement: Transaction-Based Return Processing

The system SHALL ensure atomic consistency between return creation, sale association, and inventory updates using database transactions, preventing orphaned returns or stock mismatches.

#### Scenario: Atomic return and inventory update

- **WHEN** return is created
- **THEN** system begins database transaction
- **AND** creates Return record
- **AND** creates ReturnSale record(s) with price snapshots
- **AND** creates ReturnPhoto record if photo provided
- **AND** creates InventoryMovement with type "Return" and positive QuantityChange
- **AND** updates Inventory.Quantity += returned quantity
- **AND** commits transaction only if all operations succeed

#### Scenario: Rollback on failure

- **WHEN** any step in return creation fails
- **THEN** system rolls back entire transaction
- **AND** Return record is not persisted
- **AND** Inventory.Quantity remains unchanged
- **AND** returns error to user

#### Scenario: Concurrent return conflict

- **WHEN** two users attempt to return last available unit from same sale simultaneously
- **AND** User A's return commits first
- **THEN** User B's validation fails at transaction commit
- **AND** User B receives error: "La cantidad disponible cambió. Por favor, recargue las ventas elegibles."

### Requirement: Return Photo Support

The system SHALL allow optional photo attachment to returns for documentation purposes (e.g., photo of defective product), following the same compression and storage patterns as sale photos.

#### Scenario: Attach photo to return

- **WHEN** user creates return with photo
- **THEN** system compresses photo (JPEG 80%, max 1920x1920, <= 2MB)
- **AND** uploads to storage via IFileStorageService
- **AND** creates ReturnPhoto record with FilePath, FileName, FileSize, MimeType
- **AND** photo is accessible via pre-signed URL in return details

#### Scenario: Create return without photo

- **WHEN** user creates return without attaching photo
- **THEN** ReturnPhoto record is not created
- **AND** return is created successfully

#### Scenario: Photo upload failure rollback

- **WHEN** return creation succeeds but photo upload fails
- **THEN** system rolls back entire transaction
- **AND** return is not created
- **AND** returns error to user

### Requirement: Returns Authorization and Access Control

The system SHALL enforce role-based access control for return operations, with operators restricted to their assigned points of sale.

#### Scenario: Operator creates return at assigned POS

- **WHEN** authenticated operator attempts to create return
- **AND** point of sale is assigned to operator via UserPointOfSale
- **THEN** system allows return creation
- **AND** operator can only select from eligible sales at assigned POS

#### Scenario: Operator rejected at unassigned POS

- **WHEN** operator attempts to create return at POS not assigned to them
- **THEN** system returns 403 Forbidden
- **AND** POS does not appear in operator's POS selection

#### Scenario: Administrator creates return at any POS

- **WHEN** authenticated administrator creates return
- **THEN** system allows return at any point of sale
- **AND** admin can view and select from all points of sale

#### Scenario: Operator views only assigned POS returns

- **WHEN** operator requests return history
- **THEN** system filters results to returns from assigned points of sale only
- **AND** returns from unassigned POS are not visible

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

### Requirement: Inventory Movement Integration

The system SHALL create InventoryMovement records with type "Return" when returns are registered, maintaining complete audit trail and updating stock quantities.

#### Scenario: Create inventory movement on return

- **WHEN** return is successfully created
- **THEN** system creates InventoryMovement record:
  - MovementType = "Return"
  - QuantityChange = +returned quantity (positive, stock increases)
  - QuantityBefore = stock before return
  - QuantityAfter = stock after return
  - ReturnId = reference to created return
  - UserId = user who registered return
  - MovementDate = return date
- **AND** updates Inventory.Quantity atomically

#### Scenario: Movement appears in inventory history

- **WHEN** administrator views inventory movement history
- **THEN** return movements appear with type "Return"
- **AND** show positive quantity change
- **AND** link to return details is available

### Requirement: Return restores the sold component
When a return includes a sale that stored a component, the system SHALL increase that component's inventory at the sale's point of sale by the returned quantity, in the same transaction as the product stock increase. One returned product unit SHALL restore one component unit. A sale with no stored component SHALL NOT change component stock. The restore SHALL run even when `AllowComponentSelection` is now false.

#### Scenario: Partial return restores the same number of chains
- **GIVEN** a sale of 3 colgantes that stored a Cadena
- **WHEN** a user returns 2 units of that sale through the classic return flow
- **THEN** the product stock increases by 2
- **AND** that Cadena's stock at the same point of sale increases by 2

#### Scenario: Two sales restore two different components
- **GIVEN** one returned sale that stored Hilo A for 1 unit
- **AND** another returned sale that stored Hilo B for 1 unit
- **WHEN** both are included in the same return
- **THEN** Hilo A increases by 1
- **AND** Hilo B increases by 1

#### Scenario: A sale without a component restores only the product
- **GIVEN** a sale that stored no component
- **WHEN** a user returns that sale
- **THEN** the product stock increases by the returned quantity
- **AND** no component inventory quantity changes

#### Scenario: Restore after the flag is turned off
- **GIVEN** a sale that stored a Cadena
- **AND** the point of sale now has `AllowComponentSelection` false
- **WHEN** a user returns that sale
- **THEN** that Cadena's stock increases by the returned quantity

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
