# inventory-management Specification

## Purpose

Manage per-POS product assignment, stock quantities, movements, imports, and adjustments while preserving audit history.

## Requirements
### Requirement: Product Assignment to Points of Sale

The system SHALL allow administrators to assign products from the global catalog to specific points of sale, creating Inventory records with initial quantity 0. The presence of an active Inventory record (IsActive = true) determines product visibility for operators assigned to that point of sale, regardless of quantity.

#### Scenario: Assign single product to point of sale

- **WHEN** administrator assigns a product to a point of sale
- **AND** product exists in global catalog
- **AND** product is not already assigned to that point of sale
- **THEN** system creates Inventory record with Quantity = 0 and IsActive = true
- **AND** product becomes visible to operators assigned to that point of sale
- **AND** system returns success message

#### Scenario: Bulk assignment of multiple products

- **WHEN** administrator selects multiple products
- **AND** assigns them to a point of sale
- **THEN** system creates Inventory records for all selected products
- **AND** all products become visible to operators
- **AND** system returns count of assigned products

#### Scenario: Prevent duplicate assignment

- **WHEN** administrator attempts to assign product already assigned to point of sale
- **THEN** system returns error message indicating product is already assigned
- **AND** no duplicate record is created

#### Scenario: Prevent assignment of inactive product

- **WHEN** administrator attempts to assign product with IsActive = false
- **THEN** system returns error message
- **AND** no Inventory record is created

#### Scenario: Reassign previously unassigned product

- **WHEN** product has Inventory record with IsActive = false
- **AND** administrator assigns it to the same point of sale
- **THEN** system reactivates existing record (IsActive = true)
- **AND** preserves previous quantity (maintains historical accuracy)
- **AND** product becomes visible to operators

### Requirement: Product Unassignment from Points of Sale

The system SHALL allow administrators to unassign products from points of sale using soft delete (IsActive = false), preserving historical data for audit purposes. Products can only be unassigned when quantity is 0.

#### Scenario: Unassign product with zero quantity

- **WHEN** administrator unassigns product with Quantity = 0
- **THEN** system sets IsActive = false on Inventory record
- **AND** product becomes invisible to operators
- **AND** historical record is preserved for audit
- **AND** system returns success message

#### Scenario: Prevent unassignment with stock

- **WHEN** administrator attempts to unassign product with Quantity > 0
- **THEN** system returns error: "No se puede desasignar un producto con stock. Ajuste la cantidad a 0 primero."
- **AND** product remains assigned (IsActive = true)

#### Scenario: View assigned products by point of sale

- **WHEN** administrator selects a point of sale
- **THEN** system returns list of products assigned to that point of sale
- **AND** displays current quantity for each product
- **AND** indicates products with Quantity = 0 visually

### Requirement: Stock Import from Excel

The system SHALL allow administrators to import stock adjustments from Excel for a UI-selected point of sale, with implicit assignment, signed quantities, and all-or-nothing validation that rejects the file when any row would make stock negative.

#### Scenario: Import stock for existing inventory (positive quantity)

- **GIVEN** a product already has an Inventory record for the selected point of sale
- **WHEN** administrator imports Excel with a row containing a positive Quantity for that product's SKU
- **THEN** system adds imported quantity to existing quantity
- **AND** creates InventoryMovement record with type "Import" and positive QuantityChange
- **AND** updates Inventory.Quantity and LastUpdatedAt

#### Scenario: Import stock with negative quantity (stock decrease)

- **GIVEN** a product has an Inventory record with Quantity = 10 at the selected point of sale
- **WHEN** administrator imports Excel with a row containing Quantity = -3 for that product's SKU
- **THEN** system subtracts 3 from existing quantity (resulting in 7)
- **AND** creates InventoryMovement record with type "Import" and QuantityChange = -3
- **AND** sets QuantityBefore = 10 and QuantityAfter = 7
- **AND** updates Inventory.LastUpdatedAt

#### Scenario: Reject import when negative quantity would cause negative stock

- **GIVEN** a product has an Inventory record with Quantity = 2 at the selected point of sale
- **WHEN** administrator imports Excel with a row containing Quantity = -5 for that product's SKU
- **THEN** system validates all rows before committing any changes
- **AND** returns error for that row: "Fila {row}: El stock resultante para '{SKU}' sería negativo (actual: 2, cambio: -5, resultado: -3)."
- **AND** no Inventory or InventoryMovement records are modified
- **AND** the entire import is rejected (no partial application)

#### Scenario: Reject import when multiple rows for different products cause negative stock

- **GIVEN** product A has Quantity = 5 and product B has Quantity = 1
- **WHEN** administrator imports Excel with Quantity = -3 for product A (valid) and Quantity = -4 for product B (invalid)
- **THEN** system returns an error for the product B row
- **AND** does not apply the product A change either (all-or-nothing)

#### Scenario: Implicit assignment via import (positive quantity only)

- **GIVEN** a product exists in the global catalog but is not assigned to the selected point of sale
- **WHEN** administrator imports Excel with a positive Quantity for that product's SKU
- **THEN** system creates Inventory record with the imported quantity
- **AND** sets IsActive = true (implicit assignment)
- **AND** creates InventoryMovement record with type "Import"
- **AND** product becomes visible to operators
- **AND** system indicates implicit assignment occurred

#### Scenario: Reject negative quantity for unassigned product

- **GIVEN** a product exists in the global catalog but has no Inventory record at the selected point of sale
- **WHEN** administrator imports Excel with a negative Quantity for that product's SKU
- **THEN** system returns error for that row indicating stock would be negative (current stock is 0)
- **AND** does not create an Inventory record

#### Scenario: Zero quantity row produces no stock change

- **GIVEN** a product has an Inventory record at the selected point of sale
- **WHEN** administrator imports Excel with Quantity = 0 for that product's SKU
- **THEN** system does not modify the Inventory quantity
- **AND** does not create an InventoryMovement record
- **AND** the row is silently skipped (no error, no warning)

#### Scenario: Handle invalid SKU in import

- **WHEN** Excel contains SKU not found in global catalog
- **THEN** system validates file before import
- **AND** returns error listing invalid SKUs with format: "Row X: SKU 'ABC-123' not found in catalog"
- **AND** groups all SKU errors together
- **AND** does not import invalid records
- **AND** suggests verifying product was imported in EP1

#### Scenario: Excel format validation

- **WHEN** administrator uploads Excel file
- **THEN** system validates required columns (SKU, Quantity) with exact column name matching
- **AND** validates Quantity is a valid integer (positive, negative, or zero)
- **AND** validates SKU exists in Product catalog
- **AND** validates all rows before processing any
- **AND** shows all validation errors with detailed format (row number, field name, error message)
- **AND** groups errors by type (missing columns, invalid data, business rule violations)
- **AND** shows preview of file contents before import confirmation
- **AND** processes valid rows only after user confirmation

#### Scenario: Download Excel template

- **WHEN** administrator requests stock import template
- **THEN** system provides downloadable Excel template file via GET /api/inventory/import-template endpoint
- **AND** template contains exact column headers: "SKU" and "Quantity" (header row protected/locked)
- **AND** template includes example rows with both positive and negative quantity samples
- **AND** template includes data validation rules (Quantity must be a whole number, SKU text format)
- **AND** template includes instructions explaining: positive values add stock, negative values subtract stock, final stock cannot be negative
- **AND** template has proper formatting (bold headers, number format for Quantity column)

#### Scenario: Template accessible from help documentation

- **WHEN** administrator accesses help or documentation pages
- **THEN** template download link is available
- **AND** link provides same template as import page

#### Scenario: Import confirmation with summary

- **WHEN** file validation passes and administrator clicks import
- **THEN** system shows confirmation dialog with summary
- **AND** displays total rows to process
- **AND** displays breakdown (e.g., "X products will have stock added, Y products will have stock subtracted, Z products will be assigned")
- **AND** requires explicit confirmation before processing

### Requirement: Stock Visualization by Point of Sale

The system SHALL allow administrators and operators to view stock for a specific point of sale, with operators restricted to their assigned points of sale only.

#### Scenario: Administrator views stock by point of sale

- **WHEN** administrator selects a point of sale
- **THEN** system returns list of products with current stock quantities
- **AND** displays SKU, product name, and quantity
- **AND** includes products with Quantity = 0

#### Scenario: Operator views stock for assigned point of sale

- **WHEN** operator requests stock view
- **THEN** system allows selection only from assigned points of sale
- **AND** returns products with Inventory records (IsActive = true) for selected point of sale
- **AND** displays SKU, product name, and quantity

#### Scenario: Operator cannot access unassigned point of sale

- **WHEN** operator attempts to view stock for point of sale not assigned to them
- **THEN** system returns 403 Forbidden
- **AND** point of sale does not appear in selection list

### Requirement: Centralized Stock View

The system SHALL allow administrators to view consolidated stock across all points of sale, showing total quantity per product and breakdown by location.

#### Scenario: View total stock per product

- **WHEN** administrator requests centralized stock view
- **THEN** system aggregates quantities across all points of sale per product
- **AND** displays total quantity for each product
- **AND** provides expandable breakdown by point of sale

#### Scenario: View stock breakdown by location

- **WHEN** administrator expands product in centralized view
- **THEN** system shows quantity per point of sale
- **AND** displays point of sale name and quantity

### Requirement: Manual Inventory Adjustment

The system SHALL allow administrators to manually adjust inventory quantities with reason tracking, generating audit trail entries. Adjustments can only be performed on products already assigned to the point of sale.

#### Scenario: Successful manual adjustment

- **WHEN** administrator adjusts inventory quantity
- **AND** product is assigned to point of sale (IsActive = true)
- **AND** provides adjustment amount and reason (max 500 characters)
- **THEN** system updates Inventory.Quantity
- **AND** creates InventoryMovement record with type "Adjustment"
- **AND** records reason, QuantityBefore, QuantityAfter, and QuantityChange
- **AND** updates Inventory.LastUpdatedAt

#### Scenario: Prevent negative stock

- **WHEN** administrator attempts adjustment that would result in negative quantity
- **THEN** system validates before applying adjustment
- **AND** returns error: "El stock no puede ser negativo"
- **AND** does not update Inventory or create movement record

#### Scenario: Adjustment requires assigned product

- **WHEN** administrator attempts adjustment for product not assigned to point of sale
- **THEN** system returns error: "El producto no está asignado a este punto de venta"
- **AND** suggests using assignment functionality first

#### Scenario: Reason is required for adjustment

- **WHEN** administrator attempts adjustment without reason
- **THEN** system validates reason field is provided
- **AND** returns validation error if reason is empty

### Requirement: Adjust page waits for a point of sale

The system SHALL show `/inventory/adjust` with no point of sale selected and SHALL NOT load inventory until the administrator selects one.

#### Scenario: Open the adjust page

- **GIVEN** an administrator opens `/inventory/adjust`
- **WHEN** the page finishes loading points of sale
- **THEN** the point of sale control has no selection
- **AND** the system has not requested that point of sale's inventory

#### Scenario: Change the selected point of sale

- **GIVEN** the administrator has loaded one point of sale and entered deltas or a reason
- **WHEN** the administrator selects a different point of sale
- **THEN** the page loads that point of sale's active assignments
- **AND** every delta is 0, the local filter is empty, and the reason is empty

### Requirement: Adjust page lists assigned stock

The system SHALL load every active inventory row for the selected point of sale, including quantity 0, before the administrator edits deltas.

#### Scenario: Include quantity zero

- **GIVEN** a point of sale has active products with quantity 12, 0, and 3
- **WHEN** the administrator selects that point of sale on `/inventory/adjust`
- **THEN** the loaded list contains the products with quantity 12, 0, and 3
- **AND** each delta starts at 0

### Requirement: Local filter on the adjust list

The system SHALL filter the loaded adjust list in the browser by product name or SKU. Hidden rows SHALL keep the delta already entered.

#### Scenario: Filter hides rows only

- **GIVEN** the adjust list is fully loaded
- **AND** one product has a non-zero delta
- **WHEN** the administrator types a name or SKU that hides that product
- **THEN** the table shows only products whose name or SKU contains that text
- **AND** the hidden product keeps its delta

### Requirement: Clear every adjust delta

The system SHALL provide a control that sets every loaded delta to 0, including products hidden by the local filter.

#### Scenario: Clear hidden deltas

- **GIVEN** a product hidden by the local filter has a non-zero delta
- **WHEN** the administrator clears every delta
- **THEN** every loaded product has delta 0, including the hidden product

### Requirement: Adjust deltas and one reason

The system SHALL treat each delta as an integer quantity change. A delta of 0 SHALL NOT be submitted. One reason SHALL apply to every submitted line and SHALL be required, with a maximum of 500 characters.

#### Scenario: Submit only non-zero deltas

- **GIVEN** product A has delta 2, product B has delta 0, and product C has delta -1
- **AND** the reason is non-empty and at most 500 characters
- **WHEN** the administrator confirms the batch
- **THEN** the request includes A and C and omits B
- **AND** the same reason is stored on each resulting movement

#### Scenario: Block an empty reason

- **GIVEN** at least one delta is non-zero
- **WHEN** the reason is empty or only whitespace
- **THEN** the form does not open confirmation
- **AND** no adjustment request is sent

### Requirement: Block a negative adjust result in the form

The system SHALL NOT open confirmation when any loaded delta would make that product's stock negative.

#### Scenario: Negative result on a hidden row

- **GIVEN** a product has quantity 3 and delta -5, including when the local filter hides that row
- **WHEN** the administrator tries to apply the adjustment
- **THEN** the form does not open confirmation
- **AND** no adjustment request is sent

### Requirement: Confirm a batch adjustment

The system SHALL commit a batch only after the administrator confirms a summary of how many products have a non-zero delta and the sum of those deltas. Dismissing the summary SHALL leave stock unchanged.

#### Scenario: Confirm before any stock changes

- **GIVEN** the administrator has entered at least one non-zero delta and a valid reason
- **AND** no loaded delta would make stock negative
- **WHEN** the administrator asks to apply the adjustment
- **THEN** the system shows the product count and the sum of the non-zero deltas
- **AND** stock is unchanged until the administrator confirms

#### Scenario: Dismiss leaves stock unchanged

- **GIVEN** the confirmation summary is open
- **WHEN** the administrator dismisses it
- **THEN** no stock and no inventory movement changes

#### Scenario: Success opens the stock view

- **GIVEN** the administrator confirms a valid batch
- **WHEN** the batch commits
- **THEN** the browser goes to the stock view

### Requirement: Atomic batch stock adjustment

The system SHALL apply a confirmed batch for one point of sale in one transaction. Each applied line SHALL update quantity and create one InventoryMovement of type Adjustment with the shared reason, QuantityBefore, QuantityAfter, and QuantityChange. Lines SHALL NOT create or reactivate an assignment.

#### Scenario: Apply several lines together

- **GIVEN** product A has quantity 10 and product B has quantity 4 at the same point of sale
- **AND** both are actively assigned
- **WHEN** an administrator commits a batch of +5 for A and -1 for B with reason "Conteo"
- **THEN** A has quantity 15 and B has quantity 3
- **AND** each line has one Adjustment movement with reason "Conteo"
- **AND** QuantityBefore, QuantityAfter, and QuantityChange match that line

#### Scenario: Reject the whole batch when one line would be negative

- **GIVEN** product A has quantity 10 and product B has quantity 2
- **WHEN** an administrator submits +1 for A and -5 for B in the same batch
- **THEN** the system returns HTTP 400 with "El stock no puede ser negativo"
- **AND** A and B keep their quantities
- **AND** the batch creates no InventoryMovement

#### Scenario: Reject the whole batch when one product is not assigned

- **GIVEN** product A is actively assigned and product B has no active inventory at that point of sale
- **WHEN** an administrator submits a non-zero delta for A and for B in the same batch
- **THEN** the system returns HTTP 400 with "El producto no está asignado a este punto de venta"
- **AND** product A quantity is unchanged
- **AND** the batch creates no InventoryMovement

#### Scenario: Reject an empty or zero-only batch

- **GIVEN** the request has no lines, or every line has quantity change 0
- **WHEN** an administrator submits the batch
- **THEN** the system returns HTTP 400
- **AND** stock and movements are unchanged

#### Scenario: Reject a duplicate product

- **GIVEN** the same product id appears on two lines
- **WHEN** an administrator submits the batch
- **THEN** the system returns HTTP 400
- **AND** stock and movements are unchanged

#### Scenario: Reject a missing or too long reason

- **GIVEN** a batch has at least one non-zero line
- **WHEN** the reason is empty or longer than 500 characters
- **THEN** the system returns HTTP 400
- **AND** stock and movements are unchanged

#### Scenario: Roll back when a line fails after validation

- **GIVEN** a batch has two valid lines
- **WHEN** applying the second line fails
- **THEN** the first line's quantity and movement are not kept

#### Scenario: Operator cannot commit a batch

- **GIVEN** the caller is an operator
- **WHEN** the operator submits a batch adjustment
- **THEN** the system returns HTTP 403
- **AND** stock is unchanged

### Requirement: Inventory Movement History

The system SHALL provide complete audit trail of all inventory movements with filtering capabilities, allowing administrators to track all changes to stock quantities. Movement history defaults to last 30 days if no date range is specified.

#### Scenario: View movement history with filters

- **WHEN** administrator requests movement history
- **AND** applies filters (product, point of sale, date range)
- **THEN** system returns paginated list of movements matching filters
- **AND** displays movement type, quantity change, quantity before/after, user, date, and reason
- **AND** orders results by MovementDate descending

#### Scenario: Default date range for movement history

- **WHEN** administrator requests movement history without specifying date range
- **THEN** system defaults to last 30 days from current date
- **AND** displays movements within that date range

#### Scenario: Filter by product

- **WHEN** administrator filters by specific product
- **THEN** system returns movements for that product across all points of sale
- **OR** filters by product and specific point of sale if both provided

#### Scenario: Filter by date range

- **WHEN** administrator provides date range filter
- **THEN** system returns movements within specified date range
- **AND** uses MovementDate for filtering

#### Scenario: Pagination for large result sets

- **WHEN** movement history query returns many results
- **THEN** system applies pagination (max 50 items per page)
- **AND** returns total count for pagination controls

### Requirement: Stock Validation

The system SHALL enforce non-negative stock validation at application level, preventing any operation that would result in negative inventory quantities.

#### Scenario: Validate stock before sale

- **WHEN** system processes sale that would reduce stock below zero
- **THEN** system validates available stock before completing sale
- **AND** returns error if insufficient stock
- **NOTE**: This requirement will be referenced by sales-management capability (EP3)

#### Scenario: Validate stock before adjustment

- **WHEN** administrator attempts adjustment
- **THEN** system calculates resulting quantity
- **AND** validates result >= 0 before applying change
- **AND** returns error if validation fails

### Requirement: Automatic Inventory Movement Creation on Sale

The system SHALL automatically create InventoryMovement records when sales are registered, updating stock quantities and maintaining full audit trail. This operation must occur within the same database transaction as the sale creation to ensure data consistency.

#### Scenario: Create movement on successful sale

- **WHEN** a sale is successfully registered via sales-management capability
- **AND** the sale reduces product stock by specified quantity
- **THEN** system creates InventoryMovement record with type "Sale"
- **AND** sets QuantityBefore to current stock
- **AND** sets QuantityChange to negative quantity sold (e.g., -2 for selling 2 units)
- **AND** sets QuantityAfter to new stock quantity
- **AND** links movement to Sale via SaleId
- **AND** records User who performed the sale
- **AND** sets MovementDate to sale timestamp
- **AND** updates Inventory.Quantity atomically in same transaction

#### Scenario: Rollback on transaction failure

- **WHEN** sale creation or inventory movement creation fails
- **THEN** system rolls back entire transaction
- **AND** ensures sale record is not created if inventory update fails
- **AND** ensures inventory is not updated if sale creation fails
- **AND** returns error to calling service

### Requirement: Stock Availability Validation Service

The system SHALL provide a shared service (IStockValidationService) for validating product stock availability before sales, ensuring products are assigned to the point of sale and have sufficient quantity.

#### Scenario: Validate sufficient stock and assignment

- **WHEN** sales-management capability validates stock before creating sale
- **AND** product has Inventory record at point of sale with IsActive = true
- **AND** current Quantity >= requested quantity
- **THEN** validation service returns success
- **AND** includes current available quantity in response

#### Scenario: Reject sale for unassigned product

- **WHEN** sales-management attempts to validate stock for product
- **AND** product has no Inventory record at point of sale
- **OR** Inventory record has IsActive = false
- **THEN** validation service returns error: "El producto no está asignado a este punto de venta"
- **AND** prevents sale from proceeding

#### Scenario: Reject sale for insufficient stock

- **WHEN** sales-management validates stock for product
- **AND** product is assigned (IsActive = true)
- **AND** current Quantity < requested quantity
- **THEN** validation service returns error: "Stock insuficiente. Disponible: X, Solicitado: Y"
- **AND** includes available quantity in error message
- **AND** prevents sale from proceeding

#### Scenario: Low stock warning after sale

- **WHEN** validation service is called with checkThreshold = true
- **AND** stock after sale would be <= MinimumThreshold (if configured)
- **THEN** validation returns success with lowStockWarning flag
- **AND** includes remaining stock quantity
- **NOTE**: Warning does not block sale, only informs

#### Scenario: Validate stock for multiple units

- **WHEN** sale includes quantity > 1
- **THEN** validation service checks current stock >= total quantity requested
- **AND** applies same validation rules as single unit sales

### Requirement: Transferable origin stock

The system SHALL let an administrator list active inventory at an active origin point of sale with quantity greater than 0. Each page SHALL contain at most 50 items and SHALL include SKU, product name, product id, and current quantity.

#### Scenario: List products that can move

- **GIVEN** an active origin point of sale has products with quantity 12, 3, and 0
- **WHEN** an administrator requests the transferable stock for that point of sale
- **THEN** the response includes the products with quantity 12 and 3
- **AND** omits the product with quantity 0
- **AND** returns at most 50 items on the requested page together with the total count

#### Scenario: Reject an inactive origin

- **GIVEN** the origin point of sale is inactive
- **WHEN** an administrator requests its transferable stock
- **THEN** the system returns HTTP 400
- **AND** the error is "El punto de venta no está activo"

#### Scenario: Operator cannot list transferable stock

- **GIVEN** the caller is an operator
- **WHEN** the operator requests transferable stock
- **THEN** the system returns HTTP 403

### Requirement: Transfer quantity editing

The system SHALL load every page of transferable origin stock before editing. The administrator SHALL filter that loaded list locally by product name or SKU. Each quantity to move SHALL start at 0 and SHALL be an integer from 0 through the displayed origin quantity.

#### Scenario: Local filter hides rows only

- **GIVEN** the origin list is fully loaded
- **WHEN** the administrator types a name or SKU in the search box
- **THEN** the table shows only products whose name or SKU contains that text
- **AND** hidden products keep the quantity to move already entered

#### Scenario: Reject a quantity above origin stock in the form

- **GIVEN** a product shows origin quantity 4
- **WHEN** the administrator enters 5 as the quantity to move
- **THEN** the form rejects the value
- **AND** does not include that value in a commit

### Requirement: Fill or clear every transfer quantity

The system SHALL provide "Mover todo el stock" and "Poner a cero". Both actions SHALL apply to every loaded origin product, including products hidden by the local filter.

#### Scenario: Fill every row with origin stock

- **GIVEN** some products are hidden by the local filter and their quantity to move is 0
- **WHEN** the administrator chooses "Mover todo el stock"
- **THEN** every loaded product, including hidden ones, has quantity to move equal to its origin quantity

#### Scenario: Clear every row

- **GIVEN** one or more products have a quantity to move greater than 0, including products hidden by the filter
- **WHEN** the administrator chooses "Poner a cero"
- **THEN** every loaded product has quantity to move 0

### Requirement: Transfer confirmation summary

The system SHALL commit a transfer only after the administrator confirms a summary of products with quantity greater than 0, the sum of those quantities, and how many of those products are not actively assigned at the destination.

#### Scenario: Confirm before any stock changes

- **GIVEN** the administrator has entered quantities greater than 0
- **WHEN** the administrator asks to apply the transfer
- **THEN** the system shows that summary
- **AND** stock is unchanged until the administrator confirms

#### Scenario: Dismiss leaves stock unchanged

- **GIVEN** the confirmation summary is open
- **WHEN** the administrator dismisses it
- **THEN** no stock and no inventory movement changes

### Requirement: Atomic transfer between points of sale

The system SHALL apply a confirmed transfer in one transaction from an active origin to a different active destination. Lines with quantity 0 SHALL NOT change stock. If any line requests more than the origin quantity at commit time, the system SHALL apply no line.

#### Scenario: Move selected quantities

- **GIVEN** origin quantity is 12 for product A and 3 for product B
- **AND** the confirmed request moves 5 of A and 0 of B
- **WHEN** the transfer commits
- **THEN** origin quantity of A is 7 and destination quantity of A increases by 5
- **AND** product B quantities are unchanged
- **AND** the origin assignment of A stays active

#### Scenario: Reject the same point of sale

- **GIVEN** origin and destination are the same point of sale
- **WHEN** the administrator submits the transfer
- **THEN** the system returns HTTP 400 with "El origen y el destino deben ser distintos"
- **AND** stock is unchanged

#### Scenario: Reject an inactive destination

- **GIVEN** the destination point of sale is inactive
- **WHEN** the administrator submits the transfer
- **THEN** the system returns HTTP 400 with "El punto de venta no está activo"
- **AND** stock is unchanged

#### Scenario: Reject when nothing will move

- **GIVEN** every submitted quantity is 0
- **WHEN** the administrator submits the transfer
- **THEN** the system returns HTTP 400 with "No hay productos que trasladar"
- **AND** creates no inventory movement

#### Scenario: Reject the whole transfer when origin stock no longer covers a line

- **GIVEN** the form showed quantity 10 for a product
- **AND** origin quantity is 4 when the transfer commits
- **AND** another product in the same request would still fit
- **WHEN** the administrator confirms a request of 10 for the short product
- **THEN** the system returns HTTP 400 naming that SKU, the available quantity, and the requested quantity
- **AND** neither product changes stock or movements

#### Scenario: Operator cannot commit a transfer

- **GIVEN** the caller is an operator
- **WHEN** the operator submits a transfer
- **THEN** the system returns HTTP 403
- **AND** stock is unchanged

### Requirement: Assign the product at the destination

When a moved quantity is greater than 0 and the destination has no active inventory for that product, the system SHALL assign the product at the destination and then add the quantity. An existing inactive inventory row for that product and destination SHALL be reactivated. The system SHALL NOT create a second inventory row for the same product and point of sale.

#### Scenario: Create destination inventory

- **GIVEN** the product has no inventory row at the destination
- **AND** the confirmed quantity to move is 5
- **WHEN** the transfer commits
- **THEN** the destination has an active inventory row with quantity 5
- **AND** the product is visible to operators of that point of sale

#### Scenario: Reactivate an unassigned destination row

- **GIVEN** the destination inventory row exists with IsActive false and quantity 0
- **AND** the confirmed quantity to move is 2
- **WHEN** the transfer commits
- **THEN** that same row is active with quantity 2

#### Scenario: Add to an existing destination assignment

- **GIVEN** the destination already has an active quantity of 4
- **AND** the confirmed quantity to move is 2
- **WHEN** the transfer commits
- **THEN** the destination quantity is 6
- **AND** no additional inventory row is created

### Requirement: Paired transfer movements

For each product with a moved quantity greater than 0, the system SHALL write two movements of type Transfer that share one transfer identifier for the whole operation: a negative change at the origin and an equal positive change at the destination.

#### Scenario: Record the pair

- **GIVEN** a confirmed move of 5 units
- **WHEN** the transfer commits
- **THEN** the origin movement has QuantityChange -5 and type Transfer
- **AND** the destination movement has QuantityChange 5 and type Transfer
- **AND** both movements store the same transfer identifier, the same user, and QuantityBefore and QuantityAfter for their own inventory

### Requirement: Transfer movement reason

The origin reason SHALL be "Traslado a {destination name}". The destination reason SHALL be "Traslado desde {origin name}". An optional note SHALL be appended as " — {note}" only when each resulting reason is at most 500 characters. Movement history SHALL show type Transfer as "Traslado".

#### Scenario: Store the optional note

- **GIVEN** the administrator entered a note that keeps both reasons within 500 characters
- **WHEN** the transfer commits
- **THEN** both reasons end with " — " and that note

#### Scenario: Reject a note that does not fit

- **GIVEN** appending the note would make a reason longer than 500 characters
- **WHEN** the administrator submits the transfer
- **THEN** the system returns HTTP 400 with "El motivo supera 500 caracteres"
- **AND** stock is unchanged

#### Scenario: History shows Traslado

- **GIVEN** a transfer movement exists
- **WHEN** an administrator opens the inventory movement history
- **THEN** that movement's type is shown as "Traslado"
- **AND** the reason names the other point of sale

### Requirement: Product transfer moves the default finding
A product transfer SHALL move the same quantity of the associated Hilo, Cadena, or Aros in the same transaction. That finding is the only assigned component of the matching kind, or the default when several are assigned. A product with none SHALL move only its own stock. Short origin stock SHALL change nothing and SHALL return a specific error. A destination without an active row SHALL gain one, reactivating an inactive row instead of inserting a second.

#### Scenario: A pendant transfer takes its default chain with it
- **GIVEN** origin stock of 4 for Colgante X and 5 for its default Cadena A
- **AND** the confirmed transfer moves 2 of Colgante X
- **WHEN** the transfer commits
- **THEN** origin product quantity is 2 and destination product quantity increases by 2
- **AND** origin Cadena A quantity is 3 and destination Cadena A quantity increases by 2

#### Scenario: The component moves when selection is off
- **GIVEN** origin and destination both have `AllowComponentSelection` false
- **AND** the product has a default Aros with enough origin quantity
- **WHEN** the transfer of that pendientes commits
- **THEN** the same quantity of that Aros moves with the product

#### Scenario: The only thread moves even when it is not marked default
- **GIVEN** a pulsera with one assigned Hilo that is not marked default
- **AND** that Hilo has enough origin quantity
- **WHEN** the transfer commits
- **THEN** the same quantity of that Hilo moves with the product

#### Scenario: A product without a finding moves alone
- **GIVEN** an anillo with no Hilo, Cadena, or Aros assignment
- **WHEN** a transfer of that anillo commits
- **THEN** no component inventory quantity changes

#### Scenario: Short component stock returns a specific error
- **GIVEN** Colgante X whose associated finding is Cadena A
- **AND** the transfer requests 2 of Colgante X
- **AND** Cadena A has origin quantity 1
- **WHEN** the administrator confirms the transfer
- **THEN** the system returns HTTP 400 with "No hay stock suficiente de 'Cadena A' para trasladar 'Colgante X'. Disponible: 1, Solicitado: 2."
- **AND** no product quantity and no component quantity changes

#### Scenario: Several products sharing a short component name it in the error
- **GIVEN** two products in one transfer whose associated finding is Cadena A
- **AND** the requested product quantities sum to 5
- **AND** Cadena A has origin quantity 4
- **WHEN** the administrator confirms the transfer
- **THEN** the system returns HTTP 400 with "No hay stock suficiente de 'Cadena A'. Disponible: 4, Solicitado: 5."
- **AND** no product quantity and no component quantity changes

#### Scenario: Several findings and no default reject the transfer
- **GIVEN** Colgante X has two assigned Cadenas and no default
- **WHEN** the administrator confirms a transfer of Colgante X
- **THEN** the system returns HTTP 400 with "El producto 'Colgante X' tiene más de un componente de tipo Fornitura de colgante y ninguno está marcado como predeterminado."
- **AND** no product quantity and no component quantity changes

#### Scenario: Destination receives a new component row
- **GIVEN** the destination has no inventory row for the product's default Hilo
- **WHEN** a transfer of that pulsera commits
- **THEN** the destination has one active row for that Hilo
- **AND** its quantity equals the moved product quantity

