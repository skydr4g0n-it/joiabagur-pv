"""Valid sample requests for enrich (slice B)."""

from __future__ import annotations

from typing import Any

from pydantic import BaseModel

from jbg_ai.api.schemas.enrich import EnrichResponse

V1_REQUESTS: list[tuple[str, str, dict[str, Any] | None]] = [
    (
        "POST",
        "/v1/enrich/products",
        {"products": [{"product_id": "P-0001", "sku": "JBG-0001", "name": "Anillo"}]},
    ),
]

RESPONSE_MODELS: dict[str, type[BaseModel]] = {
    "/v1/enrich/products": EnrichResponse,
}