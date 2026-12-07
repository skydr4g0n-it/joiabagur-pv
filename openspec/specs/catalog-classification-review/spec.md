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

The system SHALL reject review submissions that include piece types, materials, stones, chain, or thread values outside the seeded vocabulary.

#### Scenario: Invalid material rejected

- **WHEN** an administrator submits a review with material “Titanio” not in vocabulary
- **THEN** the API returns 400 Bad Request
- **AND** no product or assignment data is updated

#### Scenario: Piece type versus component kind validation

- **WHEN** an administrator accepts Cadena for a product whose accepted piece type is anillo
- **THEN** the API returns 400 Bad Request with a field-level error
- **WHEN** piece type is colgante
- **THEN** Cadena is allowed

### Requirement: Component resolution on accept

On accept, for each approved material, stone, chain, or thread term the system SHALL resolve an active `ProductComponent` with matching Kind and canonical Description (case-insensitive). If none exists, the system SHALL create one with the canonical Description and Kind and null master prices unless the reviewer selected an existing component id.

#### Scenario: Auto-create canonical material

- **WHEN** accept includes material “Baño de oro” and no matching master exists
- **THEN** a new ProductComponent is created with Description exactly “Baño de oro”, Kind Material
- **AND** a new assignment is added if not already present

#### Scenario: Reuse existing master

- **WHEN** accept includes material Plata and master “Plata” exists
- **THEN** no duplicate master is created
- **AND** the existing component id is used for assignment

#### Scenario: Multiple stones

- **WHEN** accept includes stones Amatista and Cuarzo
- **THEN** the system creates or reuses two Piedra components
- **AND** creates up to two new assignments when missing

### Requirement: Merge-only assignment promotion

The system SHALL add assignments for accepted components but SHALL NOT remove or modify quantities or prices of existing assignments created manually before accept.

#### Scenario: Manual assignment preserved

- **WHEN** a product already has manual assignment “Hora trabajo”
- **AND** accept adds material Plata
- **THEN** both assignments exist after accept
- **AND** the manual assignment is unchanged

#### Scenario: Duplicate prevention

- **WHEN** accept would add Plata but Plata is already assigned
- **THEN** no duplicate assignment row is created

### Requirement: Review queue API and pagination

The system SHALL provide a paginated review queue for Pending drafts ordered for administrator review, with page size at most 50.

#### Scenario: Queue lists pending items

- **WHEN** an administrator requests the review queue with status Pending
- **THEN** each item includes product name, description excerpt, proposed fields, and draft id
- **AND** results respect pagination limits
