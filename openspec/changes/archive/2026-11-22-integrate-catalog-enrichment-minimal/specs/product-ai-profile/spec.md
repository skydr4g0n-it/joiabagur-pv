# product-ai-profile (delta)

## ADDED Requirements

### Requirement: ProductAiProfile stores proposed jewelry attributes

The system SHALL persist one `ProductAiProfile` per product with structured fields including `PieceType`, `MaterialsJson`, `StoneType`, `SizeLabel`, `ColorTagsJson`, `StyleTagsJson`, `OccasionTagsJson`, per-field confidence and source JSON, `ProposedProfileJson`, `SourceHash`, `ReviewStatus`, and `ReviewOrigin`. The entity SHALL live in schema `public` only.

#### Scenario: Enrich-batch creates or updates profile
- **GIVEN** an administrator submits enrich-batch for product IDs
- **AND** `AiGateway:Enabled` is `true`
- **WHEN** the AI service returns proposed profiles
- **THEN** the API persists `ProductAiProfile` rows
- **AND** hybrid review policy sets `ReviewStatus` per field rules

#### Scenario: Source hash skips unchanged re-enrich
- **GIVEN** a product already has an approved profile
- **AND** enrich-batch is called without force
- **AND** `SourceHash` matches current product inputs
- **WHEN** enrich-batch runs
- **THEN** the product is reported as skipped without overwriting approved values

### Requirement: Enrich-batch is administrator-only

The API SHALL expose `POST /api/ai/catalog/enrich-batch` only to users with the Administrator role.

#### Scenario: Operator is forbidden
- **GIVEN** an authenticated operator
- **WHEN** they call enrich-batch
- **THEN** the API returns 403 Forbidden

### Requirement: Gateway disabled blocks enrichment

When `AiGateway:Enabled` is `false`, enrich-batch SHALL NOT call `jpv-ai` and SHALL return a clear error indicating the AI gateway is disabled.

#### Scenario: Disabled gateway
- **GIVEN** `AiGateway:Enabled` is `false`
- **WHEN** an administrator calls enrich-batch
- **THEN** the request fails with a configuration or service-unavailable response
- **AND** no partial profiles are written