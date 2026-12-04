from fastapi import Depends, FastAPI
from app.core.auth import verify_service_key
from app.core.config import get_settings

settings = get_settings()

app = FastAPI(
    title=settings.app_name,
    version="0.1.0",
    description="Stateless AI helper service for TracePass (OCR extraction, explanations, risk scoring, intake agent).",
)


@app.get("/health", tags=["Health"])
def health_check() -> dict[str, str]:
    return {
        "status": "ok",
        "service": settings.app_name,
        "environment": settings.environment,
    }


@app.get(
    "/health/auth-check",
    tags=["Health"],
    dependencies=[Depends(verify_service_key)],
)
def auth_check() -> dict[str, str]:
    return {"status": "authenticated"}