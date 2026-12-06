import json
import httpx
import pytest
from fastapi.testclient import TestClient

from app.core.config import Settings, get_settings
from app.main import app
from app.routers.explain import get_llm_client
from app.schemas.explain import CheckInputItem, LlmExplainOutput, RuleExplanationItem
from app.services.explainer import UngroundedExplanationError, validate_explanation_grounding
from app.services.llm_client import LlmClient

client = TestClient(app)


def _valid_headers() -> dict[str, str]:
    return {"X-Service-Key": get_settings().ai_service_key}


def _mock_llm(status_code: int, payload: dict) -> LlmClient:
    def handler(request: httpx.Request) -> httpx.Response:
        return httpx.Response(status_code, json=payload)

    settings = Settings(
        llm_provider="groq",
        llm_model="llama-3.3-70b-versatile",
        llm_api_key="fake-key",
        llm_max_retries=0,
    )
    return LlmClient(settings=settings, transport=httpx.MockTransport(handler))


def test_explain_requires_service_key() -> None:
    response = client.post(
        "/explain/check",
        json={
            "checks": [
                {
                    "rule_name": "Fibre Totals 100%",
                    "rule_type": "CompositionTotals100",
                    "severity": "Blocking",
                    "result": "Fail",
                    "reason_code": "COMPOSITION_NOT_100",
                    "details": "Fibre percentages sum to 80%.",
                }
            ]
        },
    )
    assert response.status_code == 401


def test_explain_skips_llm_when_all_checks_pass() -> None:
    def fail_on_http_call(request: httpx.Request) -> httpx.Response:
        raise AssertionError("LLM should not be called when all checks pass")

    client_that_fails_on_call = LlmClient(
        settings=Settings(
            llm_provider="groq",
            llm_model="llama-3.3-70b-versatile",
            llm_api_key="fake-key",
        ),
        transport=httpx.MockTransport(fail_on_http_call),
    )

    app.dependency_overrides[get_llm_client] = lambda: client_that_fails_on_call
    try:
        response = client.post(
            "/explain/check",
            headers=_valid_headers(),
            json={
                "checks": [
                    {
                        "rule_name": "Fibre Totals 100%",
                        "rule_type": "CompositionTotals100",
                        "severity": "Blocking",
                        "result": "Pass",
                        "reason_code": "OK",
                        "details": "Totals 100%.",
                    }
                ]
            },
        )
    finally:
        app.dependency_overrides.clear()

    assert response.status_code == 200
    body = response.json()
    assert body["explanations"] == []
    assert body["used_fallback"] is False


def test_explain_returns_grounded_explanation() -> None:
    llm_json = json.dumps(
        {
            "summary": "Your product cannot be approved until the missing GOTS certificate is uploaded.",
            "explanations": [
                {
                    "rule_type": "ClaimNeedsEvidence",
                    "rule_name": "Organic Cotton Claim Evidence",
                    "plain_explanation": "You claimed OrganicCotton, so a verified GOTS certificate is required.",
                    "next_actions": [
                        "Upload a valid GOTS certificate from your cotton supplier.",
                        "Ask an auditor to verify the uploaded certificate.",
                    ],
                }
            ],
        }
    )

    app.dependency_overrides[get_llm_client] = lambda: _mock_llm(
        200, {"choices": [{"message": {"content": llm_json}}]}
    )
    try:
        response = client.post(
            "/explain/check",
            headers=_valid_headers(),
            json={
                "product_name": "Classic Organic Polo",
                "checks": [
                    {
                        "rule_name": "Organic Cotton Claim Evidence",
                        "rule_type": "ClaimNeedsEvidence",
                        "severity": "Blocking",
                        "result": "Fail",
                        "reason_code": "MISSING_CLAIM_CERT",
                        "details": "No verified GOTS certificate linked to OrganicCotton claim.",
                    }
                ],
            },
        )
    finally:
        app.dependency_overrides.clear()

    assert response.status_code == 200
    body = response.json()
    assert body["used_fallback"] is False
    assert len(body["explanations"]) == 1
    assert body["explanations"][0]["rule_type"] == "ClaimNeedsEvidence"


def test_explain_falls_back_when_llm_hallucinates_rule() -> None:
    hallucinated_json = json.dumps(
        {
            "summary": "Failed because of TimelineConsistent.",
            "explanations": [
                {
                    "rule_type": "InventedFakeRule",
                    "rule_name": "Fake Carbon Tax Rule",
                    "plain_explanation": "You missed a carbon fee.",
                    "next_actions": ["Pay fee."],
                }
            ],
        }
    )

    app.dependency_overrides[get_llm_client] = lambda: _mock_llm(
        200, {"choices": [{"message": {"content": hallucinated_json}}]}
    )
    try:
        response = client.post(
            "/explain/check",
            headers=_valid_headers(),
            json={
                "checks": [
                    {
                        "rule_name": "Fibre Totals 100%",
                        "rule_type": "CompositionTotals100",
                        "severity": "Blocking",
                        "result": "Fail",
                        "reason_code": "COMPOSITION_NOT_100",
                        "details": "Fibre percentages sum to 85% instead of 100%.",
                    }
                ]
            },
        )
    finally:
        app.dependency_overrides.clear()

    assert response.status_code == 200
    body = response.json()
    assert body["used_fallback"] is True
    assert body["explanations"][0]["rule_type"] == "CompositionTotals100"
    assert "85%" in body["explanations"][0]["plain_explanation"]


def test_grounding_validator_rejects_unlisted_rule() -> None:
    checks = [
        CheckInputItem(
            rule_name="Supplier Verified",
            rule_type="SupplierVerified",
            severity="Blocking",
            result="Fail",
            details="Supplier is not verified.",
        )
    ]
    bad_output = LlmExplainOutput(
        summary="Failed supplier verification.",
        explanations=[
            RuleExplanationItem(
                rule_type="OriginDeclared",
                rule_name="Origin Country Required",
                plain_explanation="Missing origin.",
                next_actions=[],
            )
        ],
    )
    with pytest.raises(UngroundedExplanationError):
        validate_explanation_grounding(checks, bad_output)