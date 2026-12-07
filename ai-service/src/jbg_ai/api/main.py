"""FastAPI application factory for jpv-ai (slice B: enrich + health)."""

from __future__ import annotations

import logging
from typing import Any

from fastapi import FastAPI, Request

from jbg_ai.api.health_report import SimpleHealthProbe, cached_health_report
from jbg_ai.api.lifespan import build_lifespan
from jbg_ai.api.middleware import TraceIdMiddleware
from jbg_ai.api.routers import DOMAIN_ROUTERS
from jbg_ai.config import Settings, get_settings


def configure_logging(log_level: str) -> None:
    level = getattr(logging, log_level.upper(), logging.INFO)

    class TraceIdFilter(logging.Filter):
        def filter(self, record: logging.LogRecord) -> bool:
            if not hasattr(record, "trace_id"):
                record.trace_id = "-"
            return True

    handler = logging.StreamHandler()
    handler.setFormatter(
        logging.Formatter(
            fmt="%(asctime)s %(levelname)s trace_id=%(trace_id)s %(name)s %(message)s"
        )
    )
    handler.addFilter(TraceIdFilter())

    root = logging.getLogger()
    root.handlers.clear()
    root.addHandler(handler)
    root.setLevel(level)


def create_app(settings: Settings | None = None) -> FastAPI:
    resolved = settings or get_settings()
    configure_logging(resolved.log_level)

    app = FastAPI(
        title="jbg-ai",
        version=resolved.service_version,
        docs_url=None,
        redoc_url=None,
        lifespan=build_lifespan(resolved),
    )
    app.state.settings = resolved
    app.add_middleware(TraceIdMiddleware)

    @app.get("/health", tags=["health"], summary="Public liveness probe")
    async def health(request: Request) -> dict[str, Any]:
        probe = getattr(request.app.state, "health_probe", None) or SimpleHealthProbe(resolved)
        return await cached_health_report(request.app.state, resolved, probe)

    for router in DOMAIN_ROUTERS:
        app.include_router(router)

    return app