import io
from pathlib import Path
from typing import Literal

import pdfplumber
import pytesseract
from pdf2image import convert_from_bytes
from PIL import Image, UnidentifiedImageError

ALLOWED_EXTENSIONS = {".pdf", ".jpg", ".jpeg", ".png"}
MAX_FILE_SIZE_BYTES = 10 * 1024 * 1024  # 10 MB (matches .NET FileValidationRules)
MIN_MEANINGFUL_TEXT_CHARS = 20


class FileValidationError(Exception):
    """Raised when an uploaded file fails extension or size checks."""


class OcrExtractionError(Exception):
    """Raised when readable text cannot be extracted from the file."""


def validate_upload(filename: str | None, file_bytes: bytes) -> str:
    if not file_bytes:
        raise FileValidationError("Uploaded file is empty.")
    if len(file_bytes) > MAX_FILE_SIZE_BYTES:
        raise FileValidationError("File exceeds the 10 MB maximum size limit.")

    ext = Path(filename or "").suffix.lower()
    if ext not in ALLOWED_EXTENSIONS:
        raise FileValidationError(
            f"Unsupported file type '{ext}'. Allowed: .pdf, .jpg, .jpeg, .png."
        )
    return ext


def extract_text_from_bytes(
    filename: str | None, file_bytes: bytes
) -> tuple[str, Literal["pdfplumber", "ocr"]]:
    """
    Extract text from PDF (pdfplumber first, Tesseract OCR fallback) or image (OCR).
    Raises OcrExtractionError if text is empty so the LLM never guesses.
    """
    ext = validate_upload(filename, file_bytes)

    if ext == ".pdf":
        text = _extract_pdf_text_with_pdfplumber(file_bytes)
        if len(text.strip()) >= MIN_MEANINGFUL_TEXT_CHARS:
            return text.strip(), "pdfplumber"

        # Scanned PDF fallback via pdf2image + Tesseract
        ocr_text = _ocr_scanned_pdf(file_bytes)
        if len(ocr_text.strip()) >= MIN_MEANINGFUL_TEXT_CHARS:
            return ocr_text.strip(), "ocr"

        raise OcrExtractionError(
            "No readable text found in PDF via pdfplumber or OCR. Manual entry is required."
        )

    # Image upload (.jpg, .jpeg, .png)
    image_text = _ocr_image_bytes(file_bytes)
    if len(image_text.strip()) >= MIN_MEANINGFUL_TEXT_CHARS:
        return image_text.strip(), "ocr"

    raise OcrExtractionError(
        "No readable text found in image via OCR. Manual entry is required."
    )


def _extract_pdf_text_with_pdfplumber(file_bytes: bytes) -> str:
    pages_text: list[str] = []
    try:
        with pdfplumber.open(io.BytesIO(file_bytes)) as pdf:
            for page in pdf.pages:
                page_text = page.extract_text() or ""
                if page_text.strip():
                    pages_text.append(page_text)
    except Exception as exc:
        raise OcrExtractionError(f"Failed to read PDF file: {exc}") from exc
    return "\n".join(pages_text)


def _ocr_scanned_pdf(file_bytes: bytes) -> str:
    try:
        images = convert_from_bytes(file_bytes)
        chunks = [pytesseract.image_to_string(img) for img in images]
        return "\n".join(chunks)
    except pytesseract.TesseractNotFoundError as exc:
        raise OcrExtractionError(
            "Scanned PDF requires Tesseract OCR installed on the host (or run inside Docker)."
        ) from exc
    except Exception as exc:
        raise OcrExtractionError(f"Failed to OCR scanned PDF: {exc}") from exc


def _ocr_image_bytes(file_bytes: bytes) -> str:
    try:
        image = Image.open(io.BytesIO(file_bytes))
        return pytesseract.image_to_string(image)
    except UnidentifiedImageError as exc:
        raise OcrExtractionError("Uploaded file is not a valid image.") from exc
    except pytesseract.TesseractNotFoundError as exc:
        raise OcrExtractionError(
            "Image OCR requires Tesseract OCR installed on the host (or run inside Docker)."
        ) from exc
    except Exception as exc:
        raise OcrExtractionError(f"Failed to OCR image: {exc}") from exc