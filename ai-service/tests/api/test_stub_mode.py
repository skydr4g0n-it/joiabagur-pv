"""Enrich route with stubs off requires CATALOGENRICHMENT_LLM_API_KEY."""

from __future__ import annotations

from collections.abc import Callable

from fastapi.testclient import TestClient

from jbg_ai.api.main import create_app
from support.settings import build_settings


def test_enrich_returns_503_without_key_when_stub_off(issue_token: Callable[..., str]) -> None:
    app = create_app(build_settings(stub_mode=False, catalog_enrichment_llm_api_key=None))
    headers = {"Authorization": f"Bearer {issue_token()}"}

    with TestClient(app) as client:
        response = client.post(
            "/v1/enrich/products",
            json={"products": [{"product_id": "P-1", "sku": "JBG-1", "name": "Anillo"}]},
            headers=headers,
        )

    assert response.status_code == 503
    assert "CATALOGENRICHMENT_LLM_API_KEY" in response.json()["detail"]