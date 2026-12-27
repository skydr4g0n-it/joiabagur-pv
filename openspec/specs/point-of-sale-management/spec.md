# point-of-sale-management Specification

## Purpose

Enable administrators to create, manage, and configure points of sale for multi-location retail operations. Points of sale represent physical business locations and serve as the foundation for inventory tracking, sales processing, and operator assignments. This capability provides role-based access control where administrators manage all locations while operators access only their assigned points of sale.

**Integration Points:**
- Integrates with `user-management` for operator assignments via UserPointOfSale
- Integrates with `payment-method-management` for payment method assignments
- Integrates with `access-control` for role-based permissions and point-of-sale-specific authorization
- Will integrate with future inventory, sales, and returns capabilities

**Deferred Documentation:** See `openspec/DEFERRED_TASKS.md` for system documentation tasks.

## Requirements

### Requirement: Point of Sale Creation

The system SHALL allow administrators to create new points of sale with complete information.

#### Scenario: Create point of sale successfully

- **WHEN** admin creates point of sale with valid data (name, code, address, phone, email)
- **THEN** system validates code is unique
- **AND** validates required fields are provided (name, code)
- **AND** creates point of sale with IsActive=true
- **AND** sets CreatedAt and UpdatedAt timestamps
- **AND** returns created point of sale data

#### Scenario: Create point of sale with duplicate code

- **WHEN** admin creates point of sale with existing code
- **THEN** system returns 409 Conflict
- **AND** provides message "El código de punto de venta ya está en uso"

#### Scenario: Create point of sale with missing required fields

- **WHEN** admin creates point of sale without name or code
- **THEN** system returns 400 Bad Request
- **AND** provides validation errors for each missing field

#### Scenario: Operator attempts to create point of sale

- **WHEN** operator attempts to create point of sale
- **THEN** system returns 403 Forbidden
- **AND** provides message "Acceso denegado"

### Requirement: Point of Sale Modification

The system SHALL allow administrators to modify existing point of sale information.

#### Scenario: Update point of sale information

- **WHEN** admin updates point of sale name, address, phone, or email
- **THEN** system validates changes are valid
- **AND** updates point of sale record
- **AND** sets UpdatedAt timestamp
- **AND** returns updated point of sale data

#### Scenario: Update point of sale code

- **WHEN** admin updates point of sale code
- **THEN** system validates new code is unique (excluding current point of sale)
- **AND** updates code if valid
- **AND** prevents update if code already exists

#### Scenario: Update non-existent point of sale

- **WHEN** admin attempts to update point of sale that doesn't exist
- **THEN** system returns 404 Not Found

### Requirement: Point of Sale Activation/Deactivation

The system SHALL allow administrators to control point of sale operational status.

#### Scenario: Activate point of sale

- **WHEN** admin activates inactive point of sale
- **THEN** system sets IsActive to true
- **AND** sets UpdatedAt timestamp
- **AND** allows assignments and operations on the point of sale

#### Scenario: Deactivate point of sale

- **WHEN** admin deactivates active point of sale
- **THEN** system validates no active assignments exist (optional business rule)
- **AND** sets IsActive to false
- **AND** sets UpdatedAt timestamp
- **AND** prevents new assignments and operations

#### Scenario: Deactivate point of sale with active assignments

- **WHEN** admin attempts to deactivate point of sale with active operator assignments
- **THEN** system returns 400 Bad Request
- **AND** provides message "No se puede desactivar punto de venta con operadores asignados activos"

### Requirement: Point of Sale Retrieval
The system SHALL provide appropriate point of sale information based on user roles, including manual sale price edit policy metadata and `AllowAdminSale` required by sales forms.

#### Scenario: Administrator views all points of sale

- **GIVEN** an authenticated administrator
- **WHEN** the administrator requests the list of points of sale
- **THEN** the system returns all points of sale (active and inactive)
- **AND** includes complete information (id, name, code, address, phone, email, isActive, allowManualPriceEdit, allowAdminSale, allowCashRegister)
- **AND** results are paginated

#### Scenario: Administrator views single point of sale

- **GIVEN** an authenticated administrator
- **WHEN** the administrator requests a specific point of sale by ID
- **THEN** the system returns complete point of sale information
- **AND** includes assigned operators and payment methods
- **AND** includes allowManualPriceEdit and allowAdminSale
- **AND** includes allowCashRegister

#### Scenario: Operator views assigned points of sale

- **GIVEN** an authenticated operator
- **WHEN** the operator requests points of sale
- **THEN** the system returns only points of sale where the operator has an active assignment and the point of sale is active
- **AND** includes basic information (id, name, code, address, allowManualPriceEdit, allowAdminSale, allowCashRegister)
- **AND** includes a point of sale whose AllowAdminSale is false when the operator is assigned to it

#### Scenario: Operator views unassigned point of sale

- **GIVEN** an authenticated operator
- **WHEN** the operator requests a specific point of sale they are not assigned to
- **THEN** the system returns 403 Forbidden
- **AND** provides message "No tiene acceso a este punto de venta"

### Requirement: Point of Sale Validation Rules

The system SHALL enforce validation rules for point of sale data.

#### Scenario: Code validation

- **WHEN** creating or updating point of sale
- **THEN** code must be at least 2 characters
- **AND** code must be alphanumeric with underscores and hyphens allowed
- **AND** code must be unique (case insensitive)

#### Scenario: Name validation

- **WHEN** creating or updating point of sale
- **THEN** name must be at least 2 characters
- **AND** name must not be empty

#### Scenario: Contact information validation

- **WHEN** email is provided
- **THEN** email must be valid format
- **WHEN** phone is provided
- **THEN** phone must be valid format (optional validation)

### Requirement: Point of Sale Assignment Management

The system SHALL manage assignments between points of sale and operators/payment methods.

#### Scenario: Assign operator to point of sale

- **WHEN** admin assigns operator to active point of sale
- **THEN** system creates UserPointOfSale record with IsActive=true
- **AND** sets AssignedAt timestamp
- **AND** operator gains access to point of sale operations

#### Scenario: Unassign operator from point of sale

- **WHEN** admin unassigns operator from point of sale
- **THEN** system sets UserPointOfSale.IsActive to false
- **AND** sets UnassignedAt timestamp
- **AND** preserves historical record
- **AND** operator loses access to point of sale

#### Scenario: Assign payment method to point of sale

- **WHEN** admin assigns active payment method to point of sale
- **THEN** system creates PointOfSalePaymentMethod record
- **AND** payment method becomes available for sales at that location

#### Scenario: Unassign payment method from point of sale

- **WHEN** admin unassigns payment method from point of sale
- **THEN** system marks PointOfSalePaymentMethod as inactive
- **AND** payment method is no longer available for new sales

### Requirement: Data Integrity and Constraints

The system SHALL maintain data integrity for point of sale operations.

#### Scenario: Prevent duplicate assignments

- **WHEN** admin attempts duplicate operator assignment
- **THEN** system returns 409 Conflict if active assignment exists
- **OR** reactivates existing assignment if inactive

#### Scenario: Cascade deactivation

- **WHEN** point of sale is deactivated
- **THEN** system may optionally deactivate related assignments
- **AND** prevents new assignments to deactivated point of sale

#### Scenario: Audit trail maintenance

- **WHEN** point of sale is modified
- **THEN** system maintains audit trail of changes
- **AND** preserves historical data for compliance

### Requirement: Manual Sale Price Edit Configuration

The system SHALL allow administrators to configure whether operators can manually edit sale prices per point of sale using the `AllowManualPriceEdit` boolean setting.

#### Scenario: Administrator enables manual sale price editing

- **WHEN** admin creates or updates a point of sale with AllowManualPriceEdit = true
- **THEN** system persists the configuration for that point of sale
- **AND** sales forms can use this flag to enable editable price input

#### Scenario: Administrator disables manual sale price editing

- **WHEN** admin creates or updates a point of sale with AllowManualPriceEdit = false
- **THEN** system persists the configuration for that point of sale
- **AND** sales forms use official product price only

#### Scenario: Operator attempts to modify manual price edit configuration

- **WHEN** operator attempts to create or update AllowManualPriceEdit for any point of sale
- **THEN** system returns 403 Forbidden
- **AND** preserves existing configuration value

### Requirement: Administrator Sale Availability Configuration

The system SHALL let administrators set `AllowAdminSale` on a point of sale. The value SHALL default to true on create and for rows that already exist. It SHALL stay independent of `IsActive`.

#### Scenario: Create defaults the flag to true

- **GIVEN** an authenticated administrator
- **WHEN** the administrator creates a point of sale without sending AllowAdminSale
- **THEN** the stored AllowAdminSale is true

#### Scenario: Administrator turns the flag off

- **GIVEN** an active point of sale with AllowAdminSale true
- **WHEN** an administrator updates that point of sale with AllowAdminSale false
- **THEN** the system stores AllowAdminSale false
- **AND** IsActive stays true

#### Scenario: Deactivation does not change the flag

- **GIVEN** a point of sale with AllowAdminSale true
- **WHEN** an administrator deactivates that point of sale
- **THEN** IsActive is false
- **AND** AllowAdminSale stays true

#### Scenario: Operator cannot change the flag

- **GIVEN** an authenticated operator
- **WHEN** the operator attempts to create or update AllowAdminSale
- **THEN** the system returns 403 Forbidden
- **AND** the stored value is unchanged

### Requirement: Administrator Sale Availability List Column

The points-of-sale management table SHALL show `AllowAdminSale` for each row.

#### Scenario: Administrator reads the flag from the list

- **GIVEN** one point of sale with AllowAdminSale true and another with AllowAdminSale false
- **WHEN** an administrator opens the points-of-sale list
- **THEN** each row shows its own AllowAdminSale value

### Requirement: Commission Tier Configuration Per Point Of Sale

The system SHALL allow administrators to define and replace the ordered list of annual sales commission tiers for a point of sale via nested APIs under that POS. Operators SHALL NOT read or modify tiers through these APIs.

#### Scenario: Administrator replaces commission tiers

- **GIVEN** an authenticated administrator and an existing point of sale
- **WHEN** the administrator sends `PUT /api/point-of-sales/{id}/commission-tiers` with a valid ordered list of tiers (min inclusive, max inclusive or null, commission percent)
- **THEN** the system replaces all existing tiers for that POS with the submitted list
- **AND** returns the persisted tiers

#### Scenario: Administrator retrieves commission tiers

- **GIVEN** an authenticated administrator and a POS with configured tiers
- **WHEN** the administrator requests `GET /api/point-of-sales/{id}/commission-tiers`
- **THEN** the system returns the ordered list of tiers for that POS

#### Scenario: Clear all tiers

- **GIVEN** an authenticated administrator and a POS with existing tiers
- **WHEN** the administrator sends `PUT` with an empty list
- **THEN** the system stores no tiers for that POS
- **AND** commission for that POS is treated as 0%

#### Scenario: Invalid overlapping or gapped ranges rejected

- **GIVEN** an authenticated administrator
- **WHEN** the submitted tiers overlap, leave a gap, do not start at 0, or have more than one open-ended max
- **THEN** the system returns 400 Bad Request
- **AND** does not modify existing tiers

#### Scenario: Operator cannot modify commission tiers

- **GIVEN** an authenticated operator
- **WHEN** the operator attempts `PUT /api/point-of-sales/{id}/commission-tiers`
- **THEN** the system returns 403 Forbidden
- **AND** existing tiers are unchanged

#### Scenario: Operator cannot read commission tiers

- **GIVEN** an authenticated operator
- **WHEN** the operator attempts `GET /api/point-of-sales/{id}/commission-tiers`
- **THEN** the system returns 403 Forbidden

### Requirement: Commission Tier Admin UI

The system SHALL provide an administrator-only UI on the points-of-sale management page to view and edit commission tiers for a selected POS. Min and max amount inputs SHALL accept whole euros in the UI while persisting decimal values via the API.

#### Scenario: Administrator opens commission configuration

- **GIVEN** an administrator on `/points-of-sale`
- **WHEN** the administrator chooses the action to manage commissions for a POS
- **THEN** the UI displays the current tiers (min, max, percent) and allows add, edit, remove, and save
- **AND** on successful save the tiers are persisted via the commission-tiers API

#### Scenario: Operator does not see commission configuration

- **GIVEN** an operator on `/points-of-sale`
- **WHEN** the page is displayed
- **THEN** no action to manage commission tiers is available

### Requirement: Component selection configuration
The system SHALL let an administrator set `AllowComponentSelection` on a point of sale. The value SHALL default to false on create and for existing rows. An operator SHALL NOT change it.

#### Scenario: Create defaults the flag to false
- **GIVEN** an authenticated administrator
- **WHEN** the administrator creates a point of sale without sending `AllowComponentSelection`
- **THEN** the stored value is false

#### Scenario: Administrator enables component selection
- **GIVEN** an authenticated administrator
- **WHEN** the administrator updates a point of sale with `AllowComponentSelection` true
- **THEN** the stored value is true
- **AND** a later read of that point of sale returns true

#### Scenario: Operator cannot change the flag
- **GIVEN** an authenticated operator
- **WHEN** the operator updates `AllowComponentSelection` for any point of sale
- **THEN** the system returns 403 Forbidden
- **AND** the stored value stays unchanged

### Requirement: Point of sale form pages
The system SHALL create and edit a point of sale on a dedicated page. Create SHALL use `/points-of-sale/new`. Edit SHALL use `/points-of-sale/:id/edit`. The list SHALL remain `/points-of-sale`.

#### Scenario: Administrator opens edit
- **GIVEN** an administrator on `/points-of-sale`
- **WHEN** the administrator chooses Editar for a point of sale
- **THEN** the browser opens `/points-of-sale/{id}/edit`
- **AND** the page shows that point of sale's name, code, address, phone, email, active state, and the four flags
- **AND** the code field is disabled
- **AND** no edit dialog is open

#### Scenario: Administrator opens create
- **GIVEN** an administrator on `/points-of-sale`
- **WHEN** the administrator chooses Nuevo Punto de Venta
- **THEN** the browser opens `/points-of-sale/new`
- **AND** the form is empty
- **AND** the code field is editable
- **AND** the active-state switch is absent

#### Scenario: Save returns to the list
- **GIVEN** an administrator on the edit page with a valid change
- **WHEN** the save succeeds
- **THEN** the browser returns to `/points-of-sale`
- **AND** the list shows the saved values

#### Scenario: Cancel returns without saving
- **GIVEN** an administrator on the edit page who has changed the name
- **WHEN** the administrator cancels
- **THEN** the browser returns to `/points-of-sale`
- **AND** the stored point of sale is unchanged

#### Scenario: Unknown point of sale
- **GIVEN** an administrator
- **WHEN** the administrator opens `/points-of-sale/{id}/edit` for an id the API does not return
- **THEN** the page shows an error and a control that returns to `/points-of-sale`
- **AND** the page does not offer save

#### Scenario: Operator cannot open the form
- **GIVEN** an operator
- **WHEN** the operator requests `/points-of-sale/new` or `/points-of-sale/{id}/edit`
- **THEN** the form is not shown

#### Scenario: List actions stay on the list
- **GIVEN** an administrator on `/points-of-sale`
- **WHEN** the list is shown
- **THEN** Asignar Operadores, Métodos de Pago, and Comisiones open from that page
- **AND** Editar does not open a dialog

### Requirement: Administrator sale switch copy
The point-of-sale form SHALL title `AllowAdminSale` «Disponible para el administrador». The help text SHALL be «Un administrador puede vender y emitir tarjetas regalo aquí cuando el punto de venta está activo. Un operador asignado puede hacerlo aunque el interruptor esté apagado.»

#### Scenario: Edit page shows the administrator sale copy
- **GIVEN** an administrator on `/points-of-sale/{id}/edit`
- **WHEN** the form is shown
- **THEN** the `AllowAdminSale` title is «Disponible para el administrador»
- **AND** the help text is «Un administrador puede vender y emitir tarjetas regalo aquí cuando el punto de venta está activo. Un operador asignado puede hacerlo aunque el interruptor esté apagado.»

### Requirement: Component selection switch copy
The point-of-sale form SHALL title `AllowComponentSelection` «Elegir el componente al vender». The help text SHALL be «En un colgante, una pulsera o unos pendientes se elige el componente o ninguno, y el precio suma su diferencia. Apagado, no hay selector y se descuenta el componente asociado al precio oficial.»

#### Scenario: Edit page shows the component selection copy
- **GIVEN** an administrator on `/points-of-sale/{id}/edit`
- **WHEN** the form is shown
- **THEN** the `AllowComponentSelection` title is «Elegir el componente al vender»
- **AND** the help text is «En un colgante, una pulsera o unos pendientes se elige el componente o ninguno, y el precio suma su diferencia. Apagado, no hay selector y se descuenta el componente asociado al precio oficial.»

### Requirement: Manual price switch copy
The point-of-sale form SHALL title `AllowManualPriceEdit` «Precio editable en la venta». The help text SHALL be «Quien vende aquí puede escribir un precio distinto del oficial más la diferencia del componente. Apagado, el precio queda fijo.»

#### Scenario: Edit page shows the manual price copy
- **GIVEN** an administrator on `/points-of-sale/{id}/edit`
- **WHEN** the form is shown
- **THEN** the `AllowManualPriceEdit` title is «Precio editable en la venta»
- **AND** the help text is «Quien vende aquí puede escribir un precio distinto del oficial más la diferencia del componente. Apagado, el precio queda fijo.»

### Requirement: Cash register management configuration
The system SHALL let administrators set `AllowCashRegister` on a point of sale. The value SHALL default to false on create and for rows that already exist. It SHALL stay independent of `IsActive`. An operator SHALL NOT change it. The flag SHALL NOT be turned off while that point of sale has an open cash session.

#### Scenario: Create defaults the flag to false
- **GIVEN** an authenticated administrator
- **WHEN** the administrator creates a point of sale without sending AllowCashRegister
- **THEN** the stored AllowCashRegister is false

#### Scenario: Administrator turns the flag on
- **GIVEN** a point of sale with AllowCashRegister false
- **WHEN** an administrator updates that point of sale with AllowCashRegister true
- **THEN** the system stores AllowCashRegister true

#### Scenario: Operator cannot change the flag
- **GIVEN** an authenticated operator
- **WHEN** the operator attempts to create or update AllowCashRegister
- **THEN** the system returns 403 Forbidden
- **AND** the stored value is unchanged

#### Scenario: Flag cannot be turned off while the session is open
- **GIVEN** a point of sale with AllowCashRegister true and an open cash session
- **WHEN** an administrator updates that point of sale with AllowCashRegister false
- **THEN** the system returns 400 Bad Request
- **AND** AllowCashRegister stays true

### Requirement: Cash register switch copy
The point-of-sale form SHALL title `AllowCashRegister` «Gestión de caja». The help text SHALL be «Hay que abrir la caja para vender, emitir o canjear tarjetas y registrar devoluciones. Al cerrar se cuenta el efectivo.»

#### Scenario: Edit page shows the cash register copy
- **GIVEN** an administrator on `/points-of-sale/{id}/edit`
- **WHEN** the form is shown
- **THEN** the `AllowCashRegister` title is «Gestión de caja»
- **AND** the help text is «Hay que abrir la caja para vender, emitir o canjear tarjetas y registrar devoluciones. Al cerrar se cuenta el efectivo.»
