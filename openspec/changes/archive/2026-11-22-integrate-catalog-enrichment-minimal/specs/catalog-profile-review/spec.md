# catalog-profile-review (delta)

## ADDED Requirements

### Requirement: Administrators review AI profiles in Spanish UI

The frontend SHALL provide an administrator-only profile review page listing products with pending or routed profiles, showing field-level values, sources, and confidence. The UI SHALL support approve, reject, bulk approve by field, and restore rejected profile actions via the backend review API.

#### Scenario: Admin opens review queue
- **GIVEN** an administrator is logged in
- **WHEN** they navigate to the profile review page
- **THEN** the page loads pending profiles with pagination (max 50 per page)
- **AND** operators cannot access the route

#### Scenario: Approve updates review status
- **GIVEN** a profile in `Pending` status
- **WHEN** the administrator approves the profile
- **THEN** `ReviewStatus` becomes `Approved`
- **AND** a success toast is shown in Spanish

### Requirement: Catalog admin can trigger enrichment

The product catalog admin UI SHALL allow selecting products and invoking enrich-batch, showing per-product outcomes and errors.

#### Scenario: Enrich selected products
- **GIVEN** an administrator selects products in the catalog view
- **WHEN** they confirm "Generar metadatos IA"
- **THEN** the client calls enrich-batch
- **AND** displays counters for enriched, skipped, and failed items

### Requirement: Family review is not offered

The frontend SHALL NOT expose family suggestion review or family batch UI in this change.

#### Scenario: No family review navigation
- **GIVEN** an administrator uses the application menu
- **WHEN** they browse catalog AI features
- **THEN** no link to family-review is present