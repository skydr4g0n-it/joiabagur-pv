"""Domain routers mounted in slice B."""

from jbg_ai.api.routers import enrich

DOMAIN_ROUTERS = (enrich.router,)

__all__ = ["DOMAIN_ROUTERS", "enrich"]