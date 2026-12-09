from pathlib import Path
from fastapi.testclient import TestClient

from app.core.config import get_settings
from app.main import app
from app.routers.risk import get_risk_scorer
from app.services.risk_model import SupplierRiskScorer

client = TestClient(app)


def _valid_headers() -> dict[str, str]:
    return {"X-Service-Key": get_settings().ai_service_key}


def test_risk_requires_service_key() -> None:
    response = client.post(
        "/risk/supplier",
        json={
            "expired_late_cert_share": 0.1,
            "failed_check_rate": 0.1,
            "correction_requests_per_submission": 0.2,
            "late_shipment_rate": 0.05,
            "months_active": 36,
        },
    )
    assert response.status_code == 401


def test_risk_rejects_invalid_feature_ranges() -> None:
    response = client.post(
        "/risk/supplier",
        headers=_valid_headers(),
        json={
            "expired_late_cert_share": 1.5,  # invalid > 1.0
            "failed_check_rate": 0.1,
            "correction_requests_per_submission": 0.2,
            "late_shipment_rate": 0.05,
            "months_active": 36,
        },
    )
    assert response.status_code == 422


def test_risk_scores_reliable_supplier_low() -> None:
    response = client.post(
        "/risk/supplier",
        headers=_valid_headers(),
        json={
            "expired_late_cert_share": 0.0,
            "failed_check_rate": 0.02,
            "correction_requests_per_submission": 0.1,
            "late_shipment_rate": 0.02,
            "months_active": 60,
        },
    )
    assert response.status_code == 200
    body = response.json()
    assert body["band"] == "Low"
    assert 0 <= body["score"] <= 33
    assert len(body["top_factors"]) == 3
    assert body["model_version"] == "risk-logreg-v1.0-synthetic"


def test_risk_scores_problematic_supplier_high() -> None:
    response = client.post(
        "/risk/supplier",
        headers=_valid_headers(),
        json={
            "expired_late_cert_share": 0.75,
            "failed_check_rate": 0.65,
            "correction_requests_per_submission": 3.0,
            "late_shipment_rate": 0.55,
            "months_active": 3,
        },
    )
    assert response.status_code == 200
    body = response.json()
    assert body["band"] == "High"
    assert 67 <= body["score"] <= 100
    assert len(body["top_factors"]) == 3


def test_risk_returns_503_when_model_missing() -> None:
    missing_scorer = SupplierRiskScorer(model_path=Path("non_existent_model_for_test.joblib"))
    app.dependency_overrides[get_risk_scorer] = lambda: missing_scorer
    try:
        response = client.post(
            "/risk/supplier",
            headers=_valid_headers(),
            json={
                "expired_late_cert_share": 0.1,
                "failed_check_rate": 0.1,
                "correction_requests_per_submission": 0.2,
                "late_shipment_rate": 0.05,
                "months_active": 24,
            },
        )
    finally:
        app.dependency_overrides.clear()

    assert response.status_code == 503
