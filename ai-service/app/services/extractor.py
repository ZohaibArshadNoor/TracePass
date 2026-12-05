from app.schemas.extraction import CertificateExtractionResponse, LlmCertificateExtraction
from app.services.llm_client import LlmClient
from app.services.ocr import extract_text_from_bytes
from app.services.prompts import (
    CERTIFICATE_EXTRACTION_SYSTEM_PROMPT,
    build_certificate_extraction_user_prompt,
)

# Limit raw text sent to the LLM to keep token usage bounded
MAX_TEXT_CHARS_FOR_LLM = 15000


class CertificateExtractor:
    def __init__(self, llm_client: LlmClient) -> None:
        self.llm_client = llm_client

    def extract(self, filename: str | None, file_bytes: bytes) -> CertificateExtractionResponse:
        text, method = extract_text_from_bytes(filename, file_bytes)
        trimmed_text = text[:MAX_TEXT_CHARS_FOR_LLM]

        user_prompt = build_certificate_extraction_user_prompt(trimmed_text)
        extracted = self.llm_client.complete_structured(
            system_prompt=CERTIFICATE_EXTRACTION_SYSTEM_PROMPT,
            user_prompt=user_prompt,
            response_schema=LlmCertificateExtraction,
            temperature=0.0,
        )

        confidences = list(extracted.field_confidence.model_dump().values())
        overall_confidence = round(sum(confidences) / len(confidences), 3) if confidences else 0.0

        return CertificateExtractionResponse(
            **extracted.model_dump(),
            extraction_method=method,
            overall_confidence=overall_confidence,
            extracted_char_count=len(text),
        )