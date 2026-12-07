# catalog-enrichment-pipeline (delta)

## ADDED Requirements

### Requirement: Catalog enrichment uses CATALOGENRICHMENT LLM settings

The `jpv-ai` enrichment pipeline SHALL read provider configuration from environment variables `CATALOGENRICHMENT_LLM_API_KEY`, `CATALOGENRICHMENT_LLM_MODEL`, `CATALOGENRICHMENT_LLM_CONCURRENCY`, and optional `CATALOGENRICHMENT_LLM_BASE_URL`. It SHALL NOT require `JPV_RAG_LLM_*` names for enrichment. When `STUB_MODE` is enabled, the pipeline SHALL NOT call any LLM provider.

#### Scenario: Stub mode uses fixtures
- **GIVEN** `STUB_MODE` is `true`
- **WHEN** an authenticated client calls `POST /v1/enrich/products`
- **THEN** the handler returns deterministic stub profiles
- **AND** no provider API is invoked

#### Scenario: Real mode requires enrichment API key
- **GIVEN** `STUB_MODE` is `false`
- **AND** `CATALOGENRICHMENT_LLM_API_KEY` is absent
- **WHEN** an authenticated client calls `POST /v1/enrich/products`
- **THEN** the service responds with an explicit configuration error
- **AND** no invented profiles are returned

#### Scenario: Default model is xAI Grok for production config
- **GIVEN** `STUB_MODE` is `false`
- **AND** `CATALOGENRICHMENT_LLM_API_KEY` is set
- **AND** `CATALOGENRICHMENT_LLM_MODEL` is `xai/grok-4.7`
- **WHEN** enrichment runs for a valid product input
- **THEN** the completion uses LiteLLM with `temperature` 0
- **AND** `usage.model` in the response identifies `xai/grok-4.7`

### Requirement: Extraction honors closed vocabularies and size rules

The pipeline SHALL apply deterministic size extraction on product name then description (never SKU) before the model call. It SHALL validate `piece_type`, `materials`, `stone_type`, and tag fields against closed vocabularies. Values outside vocabulary SHALL be discarded with warnings, not persisted in the proposed profile.

#### Scenario: Size from name is rule-sourced
- **GIVEN** a product name contains canonical size token `S`
- **AND** the SKU does not contain a size token
- **WHEN** enrichment runs
- **THEN** `size_label` is proposed with `source` `rule` and confidence `1.0`

### Requirement: Enrichment does not require PostgreSQL

For this capability slice, `POST /v1/enrich/products` SHALL complete without an active `DATABASE_URL` session. The enrich handler SHALL NOT read or write the application database.

#### Scenario: Health and enrich without database URL
- **GIVEN** `DATABASE_URL` is unset
- **AND** `STUB_MODE` is `true`
- **WHEN** the service receives `GET /health` and a valid enrich request
- **THEN** both requests succeed without database connectivity