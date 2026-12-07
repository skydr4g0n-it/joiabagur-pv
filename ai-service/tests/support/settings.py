"""In-process settings builder and token constants for tests."""

from __future__ import annotations

from typing import Any

from jbg_ai.config.settings import Settings

TEST_JWT_SECRET = "test-jwt-secret-0123456789abcdefghij"

TOKEN_POS_ID = "b0000000-0000-4000-8000-000000000002"
OTHER_POS_ID = "a0000000-0000-4000-8000-000000000001"
TOKEN_TRACE_ID = "trace-from-token"


def build_settings(**overrides: Any) -> Settings:
    values: dict[str, Any] = {
        "app_env": "test",
        "service_version": "0.1.0-test",
        "log_level": "WARNING",
        "jwt_secret": TEST_JWT_SECRET,
        "database_url": None,
        "stub_mode": True,
        "enable_dev_endpoints": False,
        "catalog_enrichment_llm_api_key": None,
        "catalog_enrichment_llm_model": None,
        "catalog_enrichment_llm_base_url": None,
        "catalog_enrichment_llm_concurrency": 8,
    }
    values.update(overrides)
    return Settings(**values)