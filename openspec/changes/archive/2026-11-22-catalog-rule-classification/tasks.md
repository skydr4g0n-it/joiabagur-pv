# Tasks

## 1. Data model and seeds

- [x] 1.1 Add domain entities/enums (`JewelryPieceType`, vocabulary terms/synonyms, slim draft entity, `ProductComponentKind`, `Product.JewelryPieceTypeId`) and EF configurations; verify `dotnet build` succeeds.
- [x] 1.2 Add migration with seeds from former enrichment vocabulary (piece types, materials, stones, baño de oro vs oro) and slim/drop obsolete draft columns; verify migration applies on empty test database via integration factory.
- [x] 1.3 Add integration test `ProductCatalogClassificationSchemaTests` asserting FK restrict, unique draft per product, and seed row counts; verify `dotnet test --filter ProductCatalogClassificationSchemaTests`.

## 2. Rule classifier (Application)

- [x] 2.1 Implement text normalizer and longest-phrase vocabulary matcher in Application; verify unit tests for Plata/925, Baño de oro vs Oro, and multi-stone extraction.
- [x] 2.2 Implement `CatalogClassificationService` (analyze single/batch, source hash skip, pending draft persistence); verify `CatalogClassificationServiceTests` with in-memory or test DB.
- [x] 2.3 Implement vocabulary query service for API; verify unit test returns same canonicals as seeds.

## 3. Review and accept (Application + API)

- [x] 3.1 Implement review queue, record review, reject/restore mirroring existing patterns without LLM fields; verify `ProfileReviewController` replacement integration tests renamed to classification.
- [x] 3.2 Implement accept with `JewelryPieceTypeId`, component resolve/create (canonical description), merge-only assignments, piece-type/kind validation; verify `CatalogClassificationAcceptTests` covers manual assignment preserved and duplicate skip.
- [x] 3.3 Add `CatalogClassificationController` under `/api/products/catalog-classification`, mark `AiCatalogController` enrich endpoints `[Obsolete]`, disable gateway registration when feature enabled; verify integration tests return 403 for operators and no HTTP handler called for AI gateway in analyze tests.
- [x] 3.4 Remove size and tag fields from classification DTOs/validators; verify validator tests reject oversize removed fields.

## 4. Product and component APIs

- [x] 4.1 Extend product list/detail DTOs with `JewelryPieceTypeId`/`DisplayName` and classification status filter; verify `ProductsControllerTests` filter by pending/sin clasificar.
- [x] 4.2 Extend component master DTOs and CRUD with `Kind`; verify component master integration tests for kind persistence.

## 5. Frontend

- [x] 5.1 Add `catalog-classification.service.ts`, routes `/products/classification-review`, update `menu.config.tsx` and catalog labels (“Analizar clasificación”); verify Vitest `catalog-classification.service.test.ts` and routing smoke test.
- [x] 5.2 Refactor review page: remove size/tags/stratum UI, load vocabulary from API, Spanish copy “Clasificación de catálogo”; verify Vitest review form tests.
- [x] 5.3 Add analyze action on product edit page with pending banner/link; verify Vitest or Playwright `should analyze single product when admin clicks analyze on edit`.
- [x] 5.4 Remove or deprecate `ai-catalog.service` enrich calls and static `materials-vocabulary` usage for classification; verify frontend `npm run build` succeeds.

## 6. Deploy and legacy AI deprecation

- [x] 6.1 Update `backend/docker-compose.yml`, GitHub `deploy-aws-ec2.yml`, and `Documentos/Guias/deploy-aws-production.md` to omit `jpv-ai` from production path; add compose profile `ai-legacy` optional; verify workflow YAML lint / dry review.
- [x] 6.2 Add `README`/`DEPRECATED.md` notices in `ai-service/` and obsolete attributes in .NET AI gateway types; verify production `appsettings` defaults `AiGateway:Enabled=false`.
- [x] 6.3 Update `Documentos/modelo-de-datos.md` and `Documentos/epicas.md` with new entities and Historia stub per procedimiento; verify links in epicas Notas section.

## 7. Regression gates

- [x] 7.1 Run focused backend tests for classification and product/component areas; verify all pass locally.
- [x] 7.2 Run frontend unit tests for catalog and review; verify pass.
- [x] 7.3 Run Playwright smoke for admin catalog batch analyze + accept one product (or document manual QA steps in change `qa.md` if Playwright deferred); verify recorded pass criteria.

## Workflow follow-up

- Sync delta specs to `openspec/specs/` and update Documentos per archive guidance after implementation review.
- Archive change with `openspec validate --strict` when ready.