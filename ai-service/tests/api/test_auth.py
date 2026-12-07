"""Internal service token tests for enrich (slice B)."""

from __future__ import annotations

from collections.abc import Callable
from typing import Any

import pytest
from fastapi.testclient import TestClient

from jbg_ai.api.auth import decode_service_token
from support.sample_requests import V1_REQUESTS
from support.settings import TEST_JWT_SECRET, TOKEN_POS_ID

ENRICH_BODY = {
    "products": [{"product_id": "P-0001", "sku": "JBG-0001", "name": "Anillo"}],
}


@pytest.mark.parametrize(("method", "path", "body"), V1_REQUESTS)
def test_request_without_token_is_rejected(
    client: TestClient, method: str, path: str, body: dict[str, Any] | None
) -> None:
    response = client.post(path, json=body) if method == "POST" else client.get(path)
    assert response.status_code == 401


def test_valid_token_is_accepted(client: TestClient, auth_headers: dict[str, str]) -> None:
    response = client.post("/v1/enrich/products", json=ENRICH_BODY, headers=auth_headers)
    assert response.status_code == 200


def test_catalog_token_without_pos_is_accepted_on_enrich(
    client: TestClient, issue_token: Callable[..., str]
) -> None:
    token = issue_token(pos_id=None)
    response = client.post(
        "/v1/enrich/products",
        json=ENRICH_BODY,
        headers={"Authorization": f"Bearer {token}"},
    )
    assert response.status_code == 200


def test_catalog_route_still_rejects_a_token_missing_the_other_claims(
    client: TestClient, issue_token: Callable[..., str]
) -> None:
    token = issue_token(user_id=None)
    response = client.post(
        "/v1/enrich/products",
        json=ENRICH_BODY,
        headers={"Authorization": f"Bearer {token}"},
    )
    assert response.status_code == 401


def test_decode_service_token_exposes_every_claim(issue_token: Callable[..., str]) -> None:
    token = issue_token(user_id="u-42", role="Admin", pos_id=TOKEN_POS_ID, trace_id="t-9")
    principal = decode_service_token(token, TEST_JWT_SECRET)
    assert principal.user_id == "u-42"
    assert principal.role == "Admin"
    assert principal.pos_id == TOKEN_POS_ID
    assert principal.trace_id == "t-9"