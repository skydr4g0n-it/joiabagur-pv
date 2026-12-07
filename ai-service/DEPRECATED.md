# Deprecated — ai-service (jpv-ai)

This Python service provided LLM-based catalog enrichment. Production now uses **rule-based classification** in the .NET API (`CatalogClassification`).

- Do not deploy `jpv-ai` to production for catalog metadata.
- Local use only: `docker compose --profile ai-legacy up jpv-ai` from `backend/`.
- `AiGateway:Enabled` must remain `false` in production settings.