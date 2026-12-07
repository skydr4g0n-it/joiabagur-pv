"""Frozen enrich route answers with its declared model (stub mode)."""

from __future__ import annotations

from typing import Any

import pytest
from fastapi.testclient import TestClient

from support.sample_requests import RESPONSE_MODELS, V1_REQUESTS


@pytest.mark.parametrize(("method", "path", "body"), V1_REQUESTS)
def test_frozen_route_answers_with_its_declared_model(
    client: TestClient,
    auth_headers: dict[str, str],
    forbid_network: None,
    method: str,
    path: str,
    body: dict[str, Any] | None,
) -> None:
    response = (
        client.get(path, headers=auth_headers)
        if method == "GET"
        else client.post(path, json=body, headers=auth_headers)
    )

    assert response.status_code == 200, response.text
    RESPONSE_MODELS[path].model_validate(response.json())


def test_enrichment_returns_one_profile_per_product_with_confidence(
    client: TestClient, auth_headers: dict[str, str]
) -> None:
    response = client.post(
        "/v1/enrich/products",
        json={
            "products": [
                {"product_id": "P-1", "sku": "JBG-1", "name": "Anillo"},
                {"product_id": "P-2", "sku": "JBG-2"},
            ]
        },
        headers=auth_headers,
    )

    profiles = response.json()["profiles"]

    assert [profile["product_id"] for profile in profiles] == ["P-1", "P-2"]
    for profile in profiles:
        assert isinstance(profile["materials"]["value"], list)
        assert 0.0 <= profile["materials"]["confidence"] <= 1.0
        for field in ("title", "description", "family_id"):
            assert profile[field] is None or "confidence" in profile[field]