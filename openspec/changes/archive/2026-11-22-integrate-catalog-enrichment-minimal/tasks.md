# Tasks

## 1. Scaffold ai-service (minimal)

- [x] 1.1 Add `ai-service/` tree ported from SVL (enrichment, api auth, enrich router, config, prompts, vocab YAML, tests) and rename settings to `CATALOGENRICHMENT_LLM_*`; verify `pytest ai-service/tests/enrichment` passes with `STUB_MODE=true`
- [x] 1.2 Mount only enrich + health (+ auth deps) in `create_app` for slice B; verify `tests/api` enrich contract tests pass without DATABASE_URL
- [x] 1.3 Add `ai-service/Dockerfile` build in CI-friendly form; verify `docker build -f ai-service/Dockerfile ai-service` succeeds locally

## 2. Backend domain and migration

- [x] 2.1 Port `ProductAiProfile` entity, enums, EF configuration, and migration from SVL; verify migration applies on empty local DB
- [x] 2.2 Port review policy, repositories, `ProductAiProfileService`, enrich-batch DTOs/validator; verify unit tests `ProductAiProfileServiceTests` pass
- [x] 2.3 Add `AiGatewayServiceCollectionExtensions` with `Enabled` gate (no IndexFeed, no AgentAssist); verify `AiGatewayRegistrationTests` pass when disabled

## 3. Backend API

- [x] 3.1 Port `AiCatalogController` enrich-batch and profile review endpoints (exclude family suggestion routes); verify integration tests with fake gateway
- [x] 3.2 Wire `Program.cs` with `AddAiGateway` only; default `appsettings` has `AiGateway:Enabled=false`; verify API starts without AI SSM vars
- [x] 3.3 Expose catalog list DTO fields for AI review status; verify products list integration test includes badge data

## 4. Frontend (es-ES)

- [x] 4.1 Port `profile-review` page, types, services, hooks, and routes (admin only); verify Vitest `profile-review.test.tsx` passes
- [x] 4.2 Extend admin catalog with enrich-batch action and status badges; verify Vitest or component tests for catalog enrich flow
- [x] 4.3 Add navigation entry for profile review (no family-review link); verify route guard blocks operators

## 5. Local Docker

- [x] 5.1 Add `jpv-ai` service to `backend/docker-compose.yml` on `jpv-network`, container name `jpv-ai`, port `8001:8000` for dev; document `AiGateway:BaseUrl=http://localhost:8001` in backend README snippet
- [x] 5.2 Verify manual smoke: STUB enrich-batch from local API against compose `jpv-ai`

## 6. Terraform and SSM

- [x] 6.1 Add ECR repository `jpv-ai` and extend GitHub OIDC policy for push; verify `terraform plan` is clean
- [x] 6.2 Add SSM parameter definitions (or documented manual list) for `AiGateway__Enabled`, `AiGateway__BaseUrl`, `AiGateway__JwtSecret`, `CATALOGENRICHMENT_LLM_*`, `AI__STUB_MODE`, optional `Ecr__AiRepository`; verify EC2 role can read `/jpv/prod/*`
- [x] 6.3 Evaluate `ec2_instance_type` for dual-container headroom; document decision in `Documentos/Guias/deploy-aws-production.md`

## 7. Production deploy script and CI

- [x] 7.1 Update `terraform/templates/user_data.sh` with multi-container `jpv-deploy.sh` (legacy path when `AiGateway__Enabled` ≠ `true`, network `jpv-net`, containers `jpv-api` + `jpv-ai`); verify script shellcheck or peer review
- [x] 7.2 Extend `.github/workflows/deploy-aws-ec2.yml` to build/push `jpv-ai` and invoke deploy with both ECR URIs/tags; verify workflow YAML syntax
- [x] 7.3 Add runbook section: one-time SSM patch of `/usr/local/bin/jpv-deploy.sh` on live EC2 (user_data ignore_changes); verify checklist matches design

## 8. Grok validation

- [x] 8.1 Configure dev/staging with `CATALOGENRICHMENT_LLM_MODEL=xai/grok-4.7` and real key; run enrich-batch on ≥10 products and record parse success rate
- [x] 8.2 If schema failures occur, add `max_tokens` or LiteLLM JSON validation fallback in `LiteLlmEnrichClient` and re-run spike; document outcome in change folder `qa.md` if needed

## 9. Documentation

- [x] 9.1 Update `Documentos/modelo-de-datos.md` with `ProductAiProfile`; verify fields match migration
- [x] 9.2 Update `Documentos/Guias/deploy-aws-production.md` architecture diagram (jpv-api + jpv-ai); verify SSM table matches §6.2
- [x] 9.3 Add user story Historia(s) under EP1/EP12 pattern in `Documentos/epicas.md` links after HU files created per Procedimiento-UserStories.md

## 10. Integration validation

- [x] 10.1 Run backend test suite and frontend unit tests; verify all green (scoped enrichment checks: [qa.md](./qa.md#automated-checks-tasks-101--enrichment-scope))
- [x] 10.2 Run `openspec validate integrate-catalog-enrichment-minimal --strict` and fix any spec issues

## Workflow follow-up

- After prod smoke with `AiGateway:Enabled=true`, run `/opsx-sync` then `/opsx-archive` per project archive guidance.
- Execute phased prod rollout: Enabled=false deploy → jpv-ai STUB → Grok key → Enabled=true.