# Spec Delta

## MODIFIED Requirements

### Requirement: Sale without selection uses the associated finding
When `AllowComponentSelection` is false, a pulsera, colgante, or pendientes SHALL charge the official price and decrement its associated finding with the product. That finding is the only component of the matching kind, or the default when several are assigned. The sale SHALL store it with delta 0. A return SHALL restore it. A product with none SHALL change only product stock.

#### Scenario: The only thread is consumed without a selector
- **GIVEN** a point of sale with `AllowComponentSelection` false
- **AND** a pulsera with one assigned Hilo that is not marked default and has quantity 5
- **AND** the official price is 25.00
- **WHEN** an operator sells 2 units
- **THEN** the sale price is 25.00
- **AND** the sale stores that Hilo and delta 0.00
- **AND** the Hilo quantity becomes 3
- **AND** the product quantity decreases by 2

#### Scenario: Several chains use the default
- **GIVEN** a point of sale with `AllowComponentSelection` false
- **AND** a colgante with two assigned Cadenas, one of them marked default
- **WHEN** an operator sells 1 unit and the default has quantity
- **THEN** the sale stores the default Cadena and delta 0.00
- **AND** only the default Cadena quantity decreases by 1

#### Scenario: Several findings and no default are rejected
- **GIVEN** a point of sale with `AllowComponentSelection` false
- **AND** a colgante named Colgante X with two assigned Cadenas and no default
- **WHEN** an operator sells it
- **THEN** the system returns 400 Bad Request with "El producto 'Colgante X' tiene más de un componente de tipo Fornitura de colgante y ninguno está marcado como predeterminado."
- **AND** product stock and component stock stay unchanged

#### Scenario: Several threads and no default name the bracelet finding
- **GIVEN** a point of sale with `AllowComponentSelection` false
- **AND** a pulsera named Pulsera X with two assigned Hilos and no default
- **WHEN** an operator sells it
- **THEN** the system returns 400 Bad Request with "El producto 'Pulsera X' tiene más de un componente de tipo Fornitura de pulsera/tobillera y ninguno está marcado como predeterminado."
- **AND** product stock and component stock stay unchanged

#### Scenario: Short component stock names the component
- **GIVEN** a point of sale with `AllowComponentSelection` false
- **AND** the associated Hilo "Hilo rojo" has quantity 1
- **WHEN** an operator sells 2 pulseras
- **THEN** the system returns 400 Bad Request with "Stock insuficiente de 'Hilo rojo'. Disponible: 1, Solicitado: 2."
- **AND** product stock and component stock stay unchanged

#### Scenario: A return restores the associated finding
- **GIVEN** a sale made with selection off that stored Hilo "Hilo rojo" for 2 units
- **WHEN** a user returns 1 unit
- **THEN** the product quantity increases by 1
- **AND** "Hilo rojo" quantity increases by 1
