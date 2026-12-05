from datetime import date
from typing import Literal
from pydantic import BaseModel, Field

CertTypeLiteral = Literal[
    "OekoTex100",
    "GOTS",
    "GRS",
    "BetterCotton",
    "Amfori",
    "Wrap",
    "Iso9001",
    "Iso14001",
    "TestReport",
    "ReachDeclaration",
    "Other",
]


class FieldConfidence(BaseModel):
    cert_type: float = Field(default=0.0, ge=0.0, le=1.0)
    certificate_no: float = Field(default=0.0, ge=0.0, le=1.0)
    issuer: float = Field(default=0.0, ge=0.0, le=1.0)
    holder_name: float = Field(default=0.0, ge=0.0, le=1.0)
    issue_date: float = Field(default=0.0, ge=0.0, le=1.0)
    expiry_date: float = Field(default=0.0, ge=0.0, le=1.0)
    scope_text: float = Field(default=0.0, ge=0.0, le=1.0)


class LlmCertificateExtraction(BaseModel):
    cert_type: CertTypeLiteral = "Other"
    certificate_no: str | None = None
    issuer: str | None = None
    holder_name: str | None = None
    issue_date: date | None = None
    expiry_date: date | None = None
    scope_text: str | None = None
    field_confidence: FieldConfidence = Field(default_factory=FieldConfidence)


class CertificateExtractionResponse(LlmCertificateExtraction):
    extraction_method: Literal["pdfplumber", "ocr"]
    overall_confidence: float = Field(ge=0.0, le=1.0)
    extracted_char_count: int = Field(ge=0)