import secrets
from fastapi import Depends, HTTPException, status
from fastapi.security import APIKeyHeader
from app.core.config import Settings, get_settings

SERVICE_KEY_HEADER = APIKeyHeader(name="X-Service-Key", auto_error=False)


def verify_service_key(
    provided_key: str | None = Depends(SERVICE_KEY_HEADER),
    settings: Settings = Depends(get_settings),
) -> None:
    """Authenticate internal calls from the .NET API using a shared service key."""
    if not settings.ai_service_key:
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail="AI_SERVICE_KEY is not configured.",
        )

    if not provided_key or not secrets.compare_digest(
        provided_key, settings.ai_service_key
    ):
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Invalid or missing X-Service-Key header.",
        )