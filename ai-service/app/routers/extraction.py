from fastapi import APIRouter, Depends, File, HTTPException, UploadFile, status

from app.core.auth import verify_service_key
from app.schemas.extraction import CertificateExtractionResponse
from app.services.extractor import CertificateExtractor
from app.services.llm_client import LlmClient, LlmClientError
from app.services.ocr import FileValidationError, OcrExtractionError

router = APIRouter(
    prefix="/extract",
    tags=["Extraction"],
    dependencies=[Depends(verify_service_key)],
)


def get_llm_client() -> LlmClient:
    return LlmClient()


@router.post("/certificate", response_model=CertificateExtractionResponse)
async def extract_certificate(
    file: UploadFile = File(...),
    llm_client: LlmClient = Depends(get_llm_client),
) -> CertificateExtractionResponse:
    file_bytes = await file.read()
    extractor = CertificateExtractor(llm_client=llm_client)

    try:
        return extractor.extract(filename=file.filename, file_bytes=file_bytes)
    except FileValidationError as exc:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail=str(exc),
        ) from exc
    except OcrExtractionError as exc:
        raise HTTPException(
            status_code=status.HTTP_422_UNPROCESSABLE_ENTITY,
            detail=str(exc),
        ) from exc
    except LlmClientError as exc:
        raise HTTPException(
            status_code=status.HTTP_502_BAD_GATEWAY,
            detail=str(exc),
        ) from exc