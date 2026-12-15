# Spec Delta

## MODIFIED Requirements

### Requirement: Classification vocabulary from API

The review and product classification UI SHALL load piece types from the backend API. Materiales, Piedras, Fornitura de colgante, Fornitura de pulsera/tobillera, and Aros SHALL search active components of that kind from the backend. The UI SHALL NOT keep a static list of those options for validation.

#### Scenario: Review dropdown matches server vocabulary

- **GIVEN** the vocabulary API has returned the selectable piece types
- **WHEN** the review form loads
- **THEN** the piece-type options match the vocabulary API response
- **AND** Collar, Cinturón, Diadema, and Broche are absent
- **AND** submitting a component that is not an active component of that kind is prevented client-side and rejected server-side

### Requirement: Simplified review fields

The classification review UI SHALL edit piece type and the tag fields Materiales, Piedras, Fornitura de colgante, Fornitura de pulsera/tobillera, and Aros. It SHALL show all of those fields for every piece type. Assigned tags and suggested tags SHALL use different background colors. The UI SHALL NOT show the product description. The UI SHALL NOT present size, color, style, or occasion fields for this feature.

#### Scenario: No size field in review

- **GIVEN** a pending classification
- **WHEN** an administrator opens the classification review screen
- **THEN** no size or talla field is shown for classification
- **AND** no description block is shown

#### Scenario: Two tag colors

- **GIVEN** one material is already assigned and another is only suggested
- **WHEN** the administrator views Materiales
- **THEN** the two tags have different background colors

#### Scenario: Every piece type shows every finding field

- **GIVEN** a pending product whose piece type is anillo
- **WHEN** an administrator opens that review
- **THEN** the fields Materiales, Piedras, Fornitura de colgante, Fornitura de pulsera/tobillera, and Aros are all shown
- **AND** the titles Cadena and Hilo are absent

## ADDED Requirements

### Requirement: Finding labels on inventory and sale choice
The component inventory page SHALL name the tracked kinds «Fornitura de colgante», «Fornitura de pulsera/tobillera», and Aros. The sale empty choice SHALL read «Sin fornitura de colgante» for a colgante, «Sin fornitura de pulsera/tobillera» for a pulsera, and «Sin aros» for pendientes.

#### Scenario: Inventory page names the findings
- **GIVEN** an administrator
- **WHEN** the administrator opens the component inventory page
- **THEN** the page describes the stock as fornitura de colgante, fornitura de pulsera/tobillera, and aros
- **AND** the search placeholder is «Fornitura de colgante»

#### Scenario: Pendant sale offers the empty finding
- **GIVEN** a colgante sale whose point of sale allows component selection
- **AND** at least one in-stock Cadena is offered
- **WHEN** the operator opens the component choice
- **THEN** one option reads «Sin fornitura de colgante»

#### Scenario: Bracelet sale offers the empty finding
- **GIVEN** a pulsera sale whose point of sale allows component selection
- **AND** at least one in-stock Hilo is offered
- **WHEN** the operator opens the component choice
- **THEN** one option reads «Sin fornitura de pulsera/tobillera»
