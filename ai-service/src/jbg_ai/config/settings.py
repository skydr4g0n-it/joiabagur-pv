"""Runtime settings for jpv-ai slice B (enrich + health)."""

from __future__ import annotations

from functools import lru_cache

from pydantic import Field, field_validator
from pydantic_settings import BaseSettings, SettingsConfigDict

DEFAULT_CATALOG_ENRICHMENT_LLM_MODEL = "xai/grok-4.7"


class Settings(BaseSettings):
    model_config = SettingsConfigDict(env_file=None, extra="ignore")

    app_env: str = Field(validation_alias="APP_ENV")
    service_version: str = Field(validation_alias="SERVICE_VERSION")
    log_level: str = Field(default="INFO", validation_alias="LOG_LEVEL")
    jwt_secret: str = Field(validation_alias="JWT_SECRET")
    jwt_ttl_seconds: int = Field(default=300, validation_alias="JWT_TTL_SECONDS")
    stub_mode: bool = Field(default=False, validation_alias="STUB_MODE")
    enable_dev_endpoints: bool = Field(default=False, validation_alias="ENABLE_DEV_ENDPOINTS")
    database_url: str | None = Field(default=None, validation_alias="DATABASE_URL")

    catalog_enrichment_llm_api_key: str | None = Field(
        default=None,
        validation_alias="CATALOGENRICHMENT_LLM_API_KEY",
        description="Catalog enrichment provider key (LiteLLM). Not required when STUB_MODE is true.",
    )
    catalog_enrichment_llm_model: str | None = Field(
        default=None,
        validation_alias="CATALOGENRICHMENT_LLM_MODEL",
    )
    catalog_enrichment_llm_base_url: str | None = Field(
        default=None,
        validation_alias="CATALOGENRICHMENT_LLM_BASE_URL",
    )
    catalog_enrichment_llm_concurrency: int = Field(
        default=8,
        validation_alias="CATALOGENRICHMENT_LLM_CONCURRENCY",
    )

    @field_validator("jwt_secret", mode="after")
    @classmethod
    def jwt_not_blank(cls, value: str) -> str:
        if not value.strip():
            raise ValueError("jwt_secret must not be blank")
        return value

    @field_validator("catalog_enrichment_llm_concurrency", mode="before")
    @classmethod
    def coerce_concurrency(cls, value: object) -> int:
        if value in (None, ""):
            return 8
        return int(value)  # type: ignore[arg-type]


@lru_cache
def get_settings() -> Settings:
    return Settings()  # type: ignore[call-arg]


def canonical_openapi_settings() -> Settings:
    return Settings(
        app_env="local",
        service_version="0.1.0",
        jwt_secret="canonical-jwt-secret-0123456789ab",
        stub_mode=True,
        enable_dev_endpoints=False,
    )