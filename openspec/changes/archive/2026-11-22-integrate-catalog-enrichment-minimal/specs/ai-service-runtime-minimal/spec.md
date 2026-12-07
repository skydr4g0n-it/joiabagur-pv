# ai-service-runtime-minimal (delta)

## ADDED Requirements

### Requirement: jpv-ai container exposes enrich and health only in slice B

The production `jpv-ai` image SHALL run the FastAPI application on port 8000 with authenticated `POST /v1/enrich/products` and unauthenticated `GET /health`. Indexing scheduler, index feed drain, retrieval, assist, and agent routes SHALL NOT be required for this deployment slice (MAY be omitted from the mounted router set or left inert without configuration).

#### Scenario: Container has no published host port
- **GIVEN** production deploy script starts `jpv-ai`
- **WHEN** `docker ps` is inspected on EC2
- **THEN** the `jpv-ai` container has no host port mapping
- **AND** `jpv-api` can resolve `jpv-ai` on `jpv-net`

### Requirement: JWT auth on enrich routes

`POST /v1/enrich/products` SHALL require a valid internal service JWT with catalog scope (no `pos_id` required), consistent with SVL C03/C08 auth.

#### Scenario: Missing JWT is rejected
- **GIVEN** a request without `Authorization: Bearer`
- **WHEN** `POST /v1/enrich/products` is called
- **THEN** the response status is 401

### Requirement: STUB_MODE supports CI without provider keys

The image SHALL support `STUB_MODE=true` for automated tests and smoke deploys without `CATALOGENRICHMENT_LLM_API_KEY`.

#### Scenario: CI uses stub
- **GIVEN** `STUB_MODE=true`
- **WHEN** enrichment contract tests run
- **THEN** tests pass without network access to xAI