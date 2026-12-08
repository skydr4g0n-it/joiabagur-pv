# Spec Delta

## MODIFIED Requirements

### Requirement: Catalog classification actions

The product catalog admin UI SHALL offer batch classification analyze for selected products and SHALL display classification review status badges (pending, approved, rejected, not analyzed). The entry control SHALL be labeled «Clasificación automática». The run control SHALL be labeled «Empezar clasificación». While selection mode is on, the UI SHALL offer «Seleccionar todos los filtrados», which selects every product matching the current search, classification filter, and inactive filter, on every page. The catalog list itself SHALL stay paginated at a maximum of 50 rows per page.

#### Scenario: Batch analyze from catalog

- **WHEN** an administrator selects products and chooses «Empezar clasificación»
- **THEN** the frontend calls the batch analyze API with those ids
- **AND** shows a summary toast with analyzed and skipped counts

#### Scenario: Select every filtered product

- **GIVEN** the active filter matches 80 products across two pages
- **WHEN** the administrator chooses «Seleccionar todos los filtrados»
- **THEN** all 80 ids are selected
- **AND** the grid still shows at most 50 rows

#### Scenario: Filter by classification state

- **WHEN** an administrator filters the catalog by pending classification
- **THEN** only products with pending drafts appear
