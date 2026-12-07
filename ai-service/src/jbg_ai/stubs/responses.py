"""Deterministic enrichment stub responses (slice B)."""

from __future__ import annotations

from jbg_ai.api.auth import ServicePrincipal
from jbg_ai.api.schemas.common import Usage
from jbg_ai.api.schemas.enrich import (
    EnrichRequest,
    EnrichResponse,
    ProposedList,
    ProposedProfile,
    ProposedText,
)

VARIANTS_PER_FAMILY = 3
STUB_WARNING = "stub_response: deterministic fixture, no model or index was called"
STUB_PROMPT_VERSION = "stub"

_MATERIALS_CYCLE: tuple[tuple[str, ...], ...] = (
    ("plata",),
    ("oro", "circonita"),
    ("acero",),
    ("plata", "perla"),
)
_PIECE_TYPE_CYCLE: tuple[str, ...] = ("anillo", "collar", "pendiente", "pulsera")
_STONE_TYPE_CYCLE: tuple[str | None, ...] = (None, "circonita", None, "perla", "ninguna")
_SIZE_LABEL_CYCLE: tuple[str, ...] = ("S", "M", "L")
_COLOR_TAG_CYCLE: tuple[tuple[str, ...], ...] = (("dorado",), ("plateado",), ("dorado", "blanco"))
_TAG_CONFIDENCE_CYCLE: tuple[float, ...] = (0.92, 0.45, 0.87, 0.63)


def _materials(index: int) -> list[str]:
    return list(_MATERIALS_CYCLE[index % len(_MATERIALS_CYCLE)])


def _variant_label(index: int) -> str | None:
    labels: tuple[str | None, ...] = ("18 mm", "20 mm", "22 mm", None)
    return labels[index % len(labels)]


def enrich_products_stub(request: EnrichRequest, principal: ServicePrincipal) -> EnrichResponse:
    profiles: list[ProposedProfile] = []
    for index, product in enumerate(request.products):
        materials = _materials(index)
        title = (product.name or f"Pieza {product.sku}").strip()
        size_is_rule = index % 4 == 0
        tag_confidence = _TAG_CONFIDENCE_CYCLE[index % len(_TAG_CONFIDENCE_CYCLE)]

        profiles.append(
            ProposedProfile(
                product_id=product.product_id,
                sku=product.sku,
                title=ProposedText(value=title, confidence=0.81, source="inferred"),
                description=ProposedText(
                    value=f"{title} en {', '.join(materials)}.",
                    confidence=0.64,
                    source="inferred",
                ),
                piece_type=ProposedText(
                    value=_PIECE_TYPE_CYCLE[index % len(_PIECE_TYPE_CYCLE)],
                    confidence=0.88,
                    source="inferred",
                ),
                materials=ProposedList(value=materials, confidence=0.72, source="inferred"),
                stone_type=(
                    ProposedText(value=stone, confidence=0.61, source="inferred")
                    if (stone := _STONE_TYPE_CYCLE[index % len(_STONE_TYPE_CYCLE)]) is not None
                    else None
                ),
                size_label=ProposedText(
                    value=_SIZE_LABEL_CYCLE[index % len(_SIZE_LABEL_CYCLE)],
                    confidence=1.0 if size_is_rule else 0.57,
                    source="rule" if size_is_rule else "inferred",
                ),
                color_tags=ProposedList(
                    value=list(_COLOR_TAG_CYCLE[index % len(_COLOR_TAG_CYCLE)]),
                    confidence=tag_confidence,
                    source="inferred",
                ),
                style_tags=ProposedList(
                    value=["marino", "verano"], confidence=tag_confidence, source="inferred"
                ),
                occasion_tags=ProposedList(
                    value=["regalo"], confidence=tag_confidence, source="inferred"
                ),
                family_id=ProposedText(
                    value=f"F-{index // VARIANTS_PER_FAMILY:03d}",
                    confidence=0.55,
                    source="inferred",
                ),
                variant_label=(
                    ProposedText(value=variant, confidence=0.58, source="inferred")
                    if (variant := _variant_label(index)) is not None
                    else None
                ),
                warnings=[STUB_WARNING],
            )
        )
    return EnrichResponse(
        profiles=profiles,
        usage=Usage(),
        prompt_version=STUB_PROMPT_VERSION,
        trace_id=principal.trace_id,
    )