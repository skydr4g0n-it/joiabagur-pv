# Spec Delta

## ADDED Requirements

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

## MODIFIED Requirements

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
