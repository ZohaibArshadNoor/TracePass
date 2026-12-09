from fastapi import Depends, FastAPI
from app.core.auth import verify_service_key
from app.core.config import get_settings
from app.routers import explain, extraction, risk

settings = get_settings()

app = FastAPI(
    title=settings.app_name,
    version="0.1.0",
    description="Stateless AI helper service for TracePass (OCR extraction, explanations, risk scoring, intake agent).",
)

app.include_router(extraction.router)
app.include_router(explain.router)
app.include_router(risk.router)


@app.get("/health", tags=["Health"])
def health_check() -> dict[str, str]:
    return {
        "status": "ok",
        "service": settings.app_name,
        "environment": settings.environment,
        "llm_provider": settings.llm_provider,
    }


@app.get(
    "/health/auth-check",
    tags=["Health"],
    dependencies=[Depends(verify_service_key)],
)
def auth_check() -> dict[str, str]:
    return {"status": "authenticated"}