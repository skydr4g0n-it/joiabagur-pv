# catalog-classification Specification

## Purpose
Derives structured jewelry attributes from product text using deterministic rules and stores them as a draft until a reviewer accepts.

## Requirements

### Requirement: Reference data seeds for piece types and vocabulary

The system SHALL seed `JewelryPieceType` and canonical vocabulary terms (materials, stones, chain, thread) with display names and synonym mappings equivalent to the former enrichment YAML (including distinct canonicals for “Oro” and “Baño de oro”). The material vocabulary SHALL NOT include `perla`. The stone vocabulary SHALL include `perla`.

#### Scenario: Piece types available after migration

- **WHEN** a database is created or migrated for this capability
- **THEN** the selectable piece types are anillo, pendientes, colgante, pulsera, tobillera, cadena, gemelos, and llavero
- **AND** collar, cinturon, diadema, and broche are not in the selectable list
- **AND** every product whose piece type was collar now references colgante

#### Scenario: Material synonyms resolve to one canonical

- **WHEN** the classifier analyzes text containing “925” or “plata de ley”
- **THEN** the proposed material resolves to the canonical “Plata” term
- **AND** “bañada en oro” resolves to “Baño de oro”, not “Oro”

#### Scenario: Perla is only a stone

- **WHEN** the classifier analyzes text containing “perla” or “pearl”
- **THEN** the proposal includes stone Perla
- **AND** the proposal does not include a material Perla

### Requirement: Deterministic text classification

The system SHALL analyze product name and description (and SHALL NOT infer size labels from dimensions in the title). Analysis SHALL match vocabulary phrases longest-first on normalized text (case- and accent-insensitive). The words collar and gargantilla SHALL resolve to piece type colgante.

#### Scenario: Single piece type from name

- **WHEN** an administrator triggers analyze for a product named “Anillo de plata con amatista”
- **THEN** the draft proposes piece type anillo
- **AND** proposes materials Plata and stone Amatista when those terms appear in text

#### Scenario: Collar text proposes colgante

- **WHEN** an administrator analyzes a product named “Collar de plata”
- **THEN** the draft proposes piece type colgante
- **AND** the draft does not propose piece type collar

#### Scenario: Chain and thread only for eligible piece types

- **WHEN** analyze runs for a product with piece type anillo in the proposal
- **THEN** the proposal SHALL NOT include chain or thread components
- **WHEN** analyze runs for a colgante whose text mentions “cadena”
- **THEN** the proposal MAY include a chain term

#### Scenario: Idempotent analyze with source hash

- **WHEN** analyze is invoked with `force=false` and the product name, description, and collection inputs are unchanged since the last analyze
- **THEN** the system skips re-analysis and returns the existing draft
- **WHEN** `force=true`
- **THEN** the system re-runs rules and replaces the proposal snapshot

### Requirement: Batch and single analyze APIs

The system SHALL expose administrator-only endpoints to analyze up to 5000 products per batch and one product by id synchronously in the .NET API without calling external LLM services.

#### Scenario: Batch analyze success

- **WHEN** an administrator posts a batch analyze with 3 product ids
- **THEN** each product receives or updates a draft in Pending review status
- **AND** the response reports analyzed, skipped, and failed counts per product

#### Scenario: Batch at the new ceiling

- **WHEN** an administrator posts a batch analyze with 5000 product ids
- **THEN** the API accepts the request
- **WHEN** an administrator posts 5001 product ids
- **THEN** the API returns 400 Bad Request

#### Scenario: Unauthorized analyze

- **WHEN** an operator calls analyze endpoints
- **THEN** the system responds with 403 Forbidden

### Requirement: Analyze creates or reactivates component masters

When analysis proposes a canonical term and no component with that description exists, the system SHALL create an active component with that canonical description, the kind for the term, and null prices. When an inactive component has the same description and the same kind, the system SHALL set it active and use that id. When a component with that description exists with a different kind, the system SHALL NOT create a duplicate and SHALL record the product as failed for that analyze.

#### Scenario: Missing stone is created before review

- **GIVEN** no component is described «Amatista»
- **WHEN** analysis proposes stone Amatista
- **THEN** an active component «Amatista» with kind Piedra and null prices exists
- **AND** the pending draft references that component id

#### Scenario: Inactive match is reactivated

- **GIVEN** an inactive component «Plata» with kind Material
- **WHEN** analysis proposes material Plata
- **THEN** that same component becomes active
- **AND** no second Plata component is created

#### Scenario: Reject leaves the new master

- **GIVEN** analysis created component «Cuarzo»
- **WHEN** an administrator rejects the draft
- **THEN** component «Cuarzo» stays active with null prices

### Requirement: Legacy LLM catalog enrichment deprecated

The system SHALL NOT require the `jpv-ai` container for catalog classification. Existing AI gateway enrich endpoints for catalog SHALL be marked obsolete and SHALL NOT be registered in production configuration for this feature.

#### Scenario: Production API without AI gateway

- **WHEN** production runs with catalog classification enabled and AiGateway disabled
- **THEN** analyze and review endpoints remain operational
- **AND** no outbound HTTP call is made to `jpv-ai` during analyze
