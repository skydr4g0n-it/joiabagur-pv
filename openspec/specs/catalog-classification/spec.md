# catalog-classification Specification

## Purpose
Derives structured jewelry attributes from product text using deterministic rules and stores them as a draft until a reviewer accepts.

## Requirements

### Requirement: Reference data seeds for piece types and vocabulary

The system SHALL seed `JewelryPieceType` and canonical vocabulary terms (materials, stones, chain, thread) with display names and synonym mappings equivalent to the former enrichment YAML (including distinct canonicals for “Oro” and “Baño de oro”).

#### Scenario: Piece types available after migration

- **WHEN** a database is created or migrated for this capability
- **THEN** at least the piece types anillo, pendientes, colgante, collar, and pulsera exist with stable codes
- **AND** administrators can list them via the vocabulary API

#### Scenario: Material synonyms resolve to one canonical

- **WHEN** the classifier analyzes text containing “925” or “plata de ley”
- **THEN** the proposed material resolves to the canonical “Plata” term
- **AND** “bañada en oro” resolves to “Baño de oro”, not “Oro”

### Requirement: Deterministic text classification

The system SHALL analyze product name and description (and SHALL NOT infer size labels from dimensions in the title). Analysis SHALL match vocabulary phrases longest-first on normalized text (case- and accent-insensitive).

#### Scenario: Single piece type from name

- **WHEN** an administrator triggers analyze for a product named “Anillo de plata con amatista”
- **THEN** the draft proposes piece type anillo
- **AND** proposes materials Plata and stone Amatista when those terms appear in text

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

The system SHALL expose administrator-only endpoints to analyze up to 50 products per batch and one product by id synchronously in the .NET API without calling external LLM services.

#### Scenario: Batch analyze success

- **WHEN** an administrator posts a batch analyze with 3 product ids
- **THEN** each product receives or updates a draft in Pending review status
- **AND** the response reports analyzed, skipped, and failed counts per product

#### Scenario: Unauthorized analyze

- **WHEN** an operator calls analyze endpoints
- **THEN** the system responds with 403 Forbidden

### Requirement: Legacy LLM catalog enrichment deprecated

The system SHALL NOT require the `jpv-ai` container for catalog classification. Existing AI gateway enrich endpoints for catalog SHALL be marked obsolete and SHALL NOT be registered in production configuration for this feature.

#### Scenario: Production API without AI gateway

- **WHEN** production runs with catalog classification enabled and AiGateway disabled
- **THEN** analyze and review endpoints remain operational
- **AND** no outbound HTTP call is made to `jpv-ai` during analyze
