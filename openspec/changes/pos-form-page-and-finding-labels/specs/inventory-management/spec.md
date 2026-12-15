# Spec Delta

## MODIFIED Requirements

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
