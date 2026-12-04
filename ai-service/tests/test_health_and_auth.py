from fastapi.testclient import TestClient
from app.main import app
from app.core.config import get_settings

client = TestClient(app)


def test_health_is_public() -> None:
    response = client.get("/health")
    assert response.status_code == 200
    body = response.json()
    assert body["status"] == "ok"


def test_auth_check_rejects_missing_key() -> None:
    response = client.get("/health/auth-check")
    assert response.status_code == 401


def test_auth_check_rejects_wrong_key() -> None:
    response = client.get(
        "/health/auth-check",
        headers={"X-Service-Key": "wrong-key"},
    )
    assert response.status_code == 401


def test_auth_check_accepts_valid_key() -> None:
    valid_key = get_settings().ai_service_key
    response = client.get(
        "/health/auth-check",
        headers={"X-Service-Key": valid_key},
    )
    assert response.status_code == 200
    assert response.json() == {"status": "authenticated"}
