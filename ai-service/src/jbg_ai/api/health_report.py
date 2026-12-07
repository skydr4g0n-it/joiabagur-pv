"""Minimal enriched health report for slice B (no database probe)."""

from __future__ import annotations

import time
from dataclasses import dataclass, field
from datetime import UTC, datetime
from typing import Any, Protocol

from jbg_ai.config.settings import Settings

HEALTH_CACHE_TTL_SECONDS = 10.0
DATABASE_NOT_CONFIGURED = "not_configured"


class HealthProbe(Protocol):
    async def check(self) -> dict[str, Any]: ...


@dataclass
class SimpleHealthProbe:
    settings: Settings

    async def check(self) -> dict[str, Any]:
        if not self.settings.database_url:
            return {"database": DATABASE_NOT_CONFIGURED}
        return {"database": "not_checked"}


@dataclass
class _HealthCache:
    expires_at: float = 0.0
    payload: dict[str, Any] = field(default_factory=dict)


async def cached_health_report(
    app_state: Any, settings: Settings, probe: HealthProbe
) -> dict[str, Any]:
    cache: _HealthCache = getattr(app_state, "_health_cache", None) or _HealthCache()
    app_state._health_cache = cache
    now = time.monotonic()
    if now < cache.expires_at and cache.payload:
        return cache.payload

    details = await probe.check()
    payload = {
        "status": "OK",
        "service": "jbg-ai",
        "version": settings.service_version,
        "environment": settings.app_env,
        "timestamp": datetime.now(tz=UTC).isoformat(),
        **details,
    }
    cache.payload = payload
    cache.expires_at = now + HEALTH_CACHE_TTL_SECONDS
    return payload