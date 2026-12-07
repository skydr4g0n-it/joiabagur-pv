# Spec Delta

## ADDED Requirements

### Requirement: Product jewelry piece type after classification accept

The system SHALL store an approved jewelry piece type on `Product` as nullable `JewelryPieceTypeId` referencing the seeded lookup table.

#### Scenario: Product without classification

- **WHEN** a product has never been accepted through classification
- **THEN** `JewelryPieceTypeId` is null
- **AND** administrators can filter the catalog for “sin clasificar”

#### Scenario: Piece type visible on product detail

- **WHEN** an administrator opens product detail after accept
- **THEN** the UI displays the piece type display name from the lookup table

### Requirement: Catalog classification actions

The product catalog admin UI SHALL offer batch classification analyze for selected products and SHALL display classification review status badges (pending, approved, rejected, not analyzed).

#### Scenario: Batch analyze from catalog

- **WHEN** an administrator selects products and chooses “Analizar clasificación”
- **THEN** the frontend calls the batch analyze API
- **AND** shows a summary toast with analyzed and skipped counts

#### Scenario: Filter by classification state

- **WHEN** an administrator filters the catalog by pending classification
- **THEN** only products with pending drafts appear

### Requirement: Single-product analyze from edit form

The product create/edit admin UI SHALL provide an action to analyze classification for the current product without returning to the catalog grid.

#### Scenario: Analyze on edit page

- **WHEN** an administrator clicks analyze on the product edit page
- **THEN** the draft is created or refreshed
- **AND** a link or banner directs to the review queue for that product when status is Pending