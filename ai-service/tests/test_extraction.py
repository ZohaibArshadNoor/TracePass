import httpx
from fastapi.testclient import TestClient
from fpdf import FPDF

from app.core.config import Settings, get_settings
from app.main import app
from app.routers.extraction import get_llm_client
from app.services.llm_client import LlmClient

client = TestClient(app)


def _valid_headers() -> dict[str, str]:
    return {"X-Service-Key": get_settings().ai_service_key}


def _make_pdf_bytes(lines: list[str]) -> bytes:
    pdf = FPDF()
    pdf.add_page()
    pdf.set_font("Helvetica", size=12)
    for line in lines:
        pdf.cell(0, 10, text=line, new_x="LMARGIN", new_y="NEXT")
    return bytes(pdf.output())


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


def test_extract_requires_service_key() -> None:
    pdf_bytes = _make_pdf_bytes(["GOTS Certificate Number GOTS-PK-2026-001"])
    response = client.post(
        "/extract/certificate",
        files={"file": ("cert.pdf", pdf_bytes, "application/pdf")},
    )
    assert response.status_code == 401


def test_extract_rejects_unsupported_extension() -> None:
    response = client.post(
        "/extract/certificate",
        headers=_valid_headers(),
        files={"file": ("malware.exe", b"hello", "application/octet-stream")},
    )
    assert response.status_code == 400


def test_extract_rejects_empty_pdf_without_guessing(monkeypatch) -> None:
    # Make OCR fallback return empty too so we verify 422 is returned cleanly
    monkeypatch.setattr("app.services.ocr._ocr_scanned_pdf", lambda _: "")
    blank_pdf = _make_pdf_bytes([])
    response = client.post(
        "/extract/certificate",
        headers=_valid_headers(),
        files={"file": ("blank.pdf", blank_pdf, "application/pdf")},
    )
    assert response.status_code == 422


def test_extract_certificate_success_with_pdfplumber() -> None:
    sample_pdf = _make_pdf_bytes(
        [
            "Global Organic Textile Standard (GOTS)",
            "Certificate No: GOTS-PK-2026-001",
            "Issuer: Control Union Certifications",
            "Holder: Punjab Cotton Suppliers",
            "Issue Date: 2026-01-15",
            "Expiry Date: 2027-01-14",
            "Scope: 100% Organic Cotton Fibre",
        ]
    )

    mock_json = (
        '{"cert_type":"GOTS","certificate_no":"GOTS-PK-2026-001",'
        '"issuer":"Control Union Certifications","holder_name":"Punjab Cotton Suppliers",'
        '"issue_date":"2026-01-15","expiry_date":"2027-01-14",'
        '"scope_text":"100% Organic Cotton Fibre",'
        '"field_confidence":{"cert_type":0.98,"certificate_no":0.99,"issuer":0.95,'
        '"holder_name":0.96,"issue_date":0.94,"expiry_date":0.94,"scope_text":0.92}}'
    )

    app.dependency_overrides[get_llm_client] = lambda: _mock_llm(
        200, {"choices": [{"message": {"content": mock_json}}]}
    )
    try:
        response = client.post(
            "/extract/certificate",
            headers=_valid_headers(),
            files={"file": ("gots.pdf", sample_pdf, "application/pdf")},
        )
    finally:
        app.dependency_overrides.clear()

    assert response.status_code == 200
    data = response.json()
    assert data["cert_type"] == "GOTS"
    assert data["certificate_no"] == "GOTS-PK-2026-001"
    assert data["extraction_method"] == "pdfplumber"
    assert data["overall_confidence"] > 0.9


def test_extract_returns_502_when_llm_fails() -> None:
    sample_pdf = _make_pdf_bytes(
        ["OEKO-TEX Standard 100 Certificate No: OEKO-2026-991 Issued by Hohenstein"]
    )
    app.dependency_overrides[get_llm_client] = lambda: _mock_llm(500, {"error": "down"})
    try:
        response = client.post(
            "/extract/certificate",
            headers=_valid_headers(),
            files={"file": ("oeko.pdf", sample_pdf, "application/pdf")},
        )
    finally:
        app.dependency_overrides.clear()

    assert response.status_code == 502