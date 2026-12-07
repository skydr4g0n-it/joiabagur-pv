# ai-gateway-client (delta)

## ADDED Requirements

### Requirement: AiGateway can be disabled at startup

The .NET host SHALL register `IAiGatewayClient` and validate `AiGateway` options only when `AiGateway:Enabled` is `true`. When disabled, registration SHALL be skipped so the API starts without `AiGateway:BaseUrl` or `AiGateway:JwtSecret` configured.

#### Scenario: Production-safe boot without AI
- **GIVEN** configuration has `AiGateway:Enabled` = `false`
- **WHEN** the API application starts
- **THEN** startup completes successfully
- **AND** no HttpClient named for the AI gateway is registered

### Requirement: Enrich client uses dedicated timeout and no retry

The gateway enrich HttpClient SHALL use the configured `EnrichTimeoutMs` (default 120000) and SHALL NOT retry failed enrichment calls automatically, to avoid duplicate LLM spend.

#### Scenario: Timeout surfaces as gateway failure
- **GIVEN** `AiGateway:Enabled` is `true`
- **AND** `jpv-ai` does not respond within `EnrichTimeoutMs`
- **WHEN** enrich-batch invokes enrichment
- **THEN** the API returns a gateway failure to the caller
- **AND** the sales and inventory APIs remain unaffected

### Requirement: Service JWT matches jpv-ai

When enabled, the gateway SHALL sign an internal HS256 JWT using `AiGateway:JwtSecret`, which MUST match the `JWT_SECRET` environment variable on container `jpv-ai`.

#### Scenario: Mismatched secret yields 401 from AI
- **GIVEN** `AiGateway:JwtSecret` differs from `JWT_SECRET` on `jpv-ai`
- **WHEN** enrich-batch calls `/v1/enrich/products`
- **THEN** the AI service returns 401
- **AND** the API reports an AI gateway authentication failure

### Requirement: Base URL targets internal Docker DNS

In production, `AiGateway:BaseUrl` SHALL be set to `http://jpv-ai:8000` (container name on network `jpv-net`), not a public URL.

#### Scenario: API reaches AI on private network
- **GIVEN** both containers share `jpv-net`
- **AND** `AiGateway:BaseUrl` is `http://jpv-ai:8000`
- **WHEN** enrich-batch runs
- **THEN** HTTP traffic does not leave the EC2 host on a published AI port