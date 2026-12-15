# Spec Delta

## ADDED Requirements

### Requirement: Point of sale form pages
The system SHALL create and edit a point of sale on a dedicated page. Create SHALL use `/points-of-sale/new`. Edit SHALL use `/points-of-sale/:id/edit`. The list SHALL remain `/points-of-sale`.

#### Scenario: Administrator opens edit
- **GIVEN** an administrator on `/points-of-sale`
- **WHEN** the administrator chooses Editar for a point of sale
- **THEN** the browser opens `/points-of-sale/{id}/edit`
- **AND** the page shows that point of sale's name, code, address, phone, email, active state, and the three flags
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
