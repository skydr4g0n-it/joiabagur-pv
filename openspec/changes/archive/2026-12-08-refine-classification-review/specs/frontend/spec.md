# Spec Delta

## MODIFIED Requirements

### Requirement: Catalog classification admin navigation

The frontend SHALL expose catalog classification under the Productos module with user-facing Spanish labels “Clasificación de catálogo” and “Revisión de clasificación”. The frontend SHALL NOT use “IA”, “enrichment”, or “perfil IA” in labels for this feature. On `/products/catalog` the control that enters selection mode SHALL read «Clasificación automática», and the control that runs analysis SHALL read «Empezar clasificación».

#### Scenario: Review route under products

- **WHEN** an administrator opens the Productos section
- **THEN** a menu entry leads to the classification review queue
- **AND** the route is not nested only under Configuración

#### Scenario: Catalog batch action label

- **WHEN** an administrator is not in selection mode on the product catalog
- **THEN** the entry control reads «Clasificación automática»
- **WHEN** the administrator has selected at least one product
- **THEN** the run control reads «Empezar clasificación»

### Requirement: Classification vocabulary from API

The review and product classification UI SHALL load piece types from the backend API. Materiales, Piedras, Cadena, and Hilo SHALL search active components of that kind from the backend. The UI SHALL NOT keep a static list of those options for validation.

#### Scenario: Review dropdown matches server vocabulary

- **WHEN** the review form loads
- **THEN** the piece-type options match the vocabulary API response
- **AND** Collar, Cinturón, Diadema, and Broche are absent
- **AND** submitting a component that is not an active component of that kind is prevented client-side and rejected server-side

### Requirement: Simplified review fields

The classification review UI SHALL edit piece type and the tag fields Materiales, Piedras, Cadena, and Hilo. Assigned tags and suggested tags SHALL use different background colors. The UI SHALL NOT show the product description. The UI SHALL NOT present size, color, style, or occasion fields for this feature.

#### Scenario: No size field in review

- **WHEN** an administrator opens the classification review screen
- **THEN** no size or talla field is shown for classification
- **AND** no description block is shown

#### Scenario: Two tag colors

- **GIVEN** one material is already assigned and another is only suggested
- **WHEN** the administrator views Materiales
- **THEN** the two tags have different background colors
