"""Constants for the C09 enrichment pipeline."""

from __future__ import annotations

PROMPT_VERSION = "enrichment/v2"
DEFAULT_CATALOG_ENRICHMENT_LLM_MODEL = "xai/grok-4.7"
DEFAULT_CATALOG_ENRICHMENT_LLM_CONCURRENCY = 8
# Back-compat aliases for ported SVL unit tests that reference the old names.
DEFAULT_RAG_LLM_MODEL = DEFAULT_CATALOG_ENRICHMENT_LLM_MODEL
DEFAULT_RAG_LLM_CONCURRENCY = DEFAULT_CATALOG_ENRICHMENT_LLM_CONCURRENCY
# Provider-call retries for 429 / 5xx. Distinct from the one parse retry.
# LiteLLM's own num_retries is pinned to 0 so two layers do not stack.
MAX_ENRICH_PROVIDER_ATTEMPTS = 4
ENRICH_BACKOFF_BASE_SECONDS = 2.0

CONFIDENCE_RULE = 1.0
CONFIDENCE_SPAN = 0.85
CONFIDENCE_NO_SPAN = 0.45
CONFIDENCE_ABSENT = 0.20

RESIDUAL_STONE = "piedra"
