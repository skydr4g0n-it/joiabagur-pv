# catalog-classification-review Specification

## Purpose
Lets administrators review rule-based proposals, correct them within closed vocabularies, and publish accepted data to products and component assignments.

## Requirements

### Requirement: Human review required before publication

The system SHALL place every new or updated draft in Pending status until an administrator explicitly accepts or rejects it. The system SHALL NOT auto-approve classification fields based on confidence alone.

#### Scenario: Pending after analyze

- **WHEN** analyze completes for a product
- **THEN** the draft ReviewStatus is Pending
- **AND** the product list shows a pending classification badge for administrators

#### Scenario: Accept publishes piece type

- **WHEN** an administrator accepts a review with piece type colgante
- **THEN** the product’s `JewelryPieceTypeId` is set to colgante
- **AND** the draft ReviewStatus becomes Approved

### Requirement: Closed vocabulary on review edits

The system SHALL reject a review submission that names a piece type outside the selectable piece-type list, or a component id that is missing, inactive, or of a different kind than the field it was submitted in.

#### Scenario: Invalid material rejected

- **WHEN** an administrator submits a review with material “Titanio” and no component id
- **THEN** the API returns 400 Bad Request
- **AND** no product or assignment data is updated

#### Scenario: Piece type versus component kind validation

- **WHEN** an administrator accepts a Cadena component for a product whose accepted piece type is anillo
- **THEN** the API returns 400 Bad Request with a field-level error
- **WHEN** piece type is colgante
- **THEN** Cadena is allowed

### Requirement: Component resolution on accept

On accept the system SHALL resolve each selected material, stone, chain, and thread entry by component id. The system SHALL NOT create a component from free text during accept. A selected id SHALL refer to an active component whose kind matches the field.

#### Scenario: Auto-create canonical material

- **WHEN** accept includes material “Baño de oro” and no component id
- **THEN** the API returns 400 Bad Request
- **AND** no master is created during accept

#### Scenario: Reuse existing master

- **WHEN** accept includes the id of the active master “Plata”
- **THEN** no duplicate master is created
- **AND** that component id is used for the assignment

#### Scenario: Multiple stones

- **WHEN** accept includes the ids of stones Amatista and Cuarzo
- **THEN** no new masters are created
- **AND** the system adds assignments for those ids when they are missing

### Requirement: Review fields are component tags

The review screen SHALL edit piece type plus Materiales, Piedras, Fornitura de colgante, Fornitura de pulsera/tobillera, and Aros. It SHALL show all of those fields for every piece type. Each of those fields SHALL be a tag picker limited to active components of that kind. The screen SHALL NOT show the product description.

#### Scenario: Description is not on the review card

- **GIVEN** a pending product whose description is «2007»
- **WHEN** an administrator opens that review
- **THEN** the card shows the SKU and the link to the product sheet
- **AND** the text «2007» is not shown

#### Scenario: Picker rejects free text

- **GIVEN** a review field for one component kind
- **WHEN** an administrator types a label that matches no active component of that kind
- **THEN** the screen does not add a tag

#### Scenario: Anillo still shows every finding field

- **GIVEN** a pending product whose piece type is anillo
- **WHEN** an administrator opens that review
- **THEN** Materiales, Piedras, Fornitura de colgante, Fornitura de pulsera/tobillera, and Aros are all shown

### Requirement: Assigned and suggested tags

Each classification field SHALL list every component of that kind already assigned to the product and every component of that kind suggested by the current analysis. The API SHALL mark each entry as assigned or suggested. An entry that is both assigned and suggested SHALL be marked assigned only.

#### Scenario: Existing and new stones

- **GIVEN** the product already has stone «Amatista» assigned
- **AND** the analysis suggests «Cuarzo», which is not assigned
- **WHEN** the administrator opens the review
- **THEN** Piedras shows Amatista as assigned and Cuarzo as suggested

#### Scenario: Reviewer adds a searched component

- **GIVEN** active material «Acero» is not assigned and was not suggested
- **WHEN** the administrator adds Acero from search
- **THEN** the tag is shown as suggested

### Requirement: Accept matches the selected classification components

On accept, for kinds Material, Piedra, Cadena, and Hilo, the product’s assignments of those kinds SHALL equal the selected component ids. Missing rows are added. Unselected rows of those kinds are deleted. Otros is untouched.

#### Scenario: Cleared material is removed

- **GIVEN** the product has material «Oro» assigned and a labor component «Hora trabajo» with kind Otros
- **WHEN** accept submits no material ids and leaves Oro off the selection
- **THEN** the Oro assignment is deleted
- **AND** the «Hora trabajo» assignment is unchanged

### Requirement: New classification assignment uses master prices

A classification assignment created on accept SHALL use quantity 1. Its prices SHALL copy the master, or 0 when the master price is null.

#### Scenario: New material is added

- **GIVEN** «Plata» is selected and is not assigned
- **WHEN** the administrator accepts
- **THEN** a Plata assignment is created with quantity 1
- **AND** its prices match the master, or 0 when the master price is null

### Requirement: Kept classification assignment is unchanged

Accept SHALL NOT change quantity or prices of an assignment that remains selected.

#### Scenario: Kept assignment keeps overrides

- **GIVEN** Plata is already assigned with override prices
- **WHEN** accept still includes Plata
- **THEN** that assignment’s quantity and prices stay as they were

### Requirement: Review queue API and pagination

The system SHALL provide a paginated review queue for Pending drafts ordered for administrator review, with page size at most 50.

#### Scenario: Queue lists pending items

- **WHEN** an administrator requests the review queue with status Pending
- **THEN** each item includes product name, description excerpt, proposed fields, and draft id
- **AND** results respect pagination limits
