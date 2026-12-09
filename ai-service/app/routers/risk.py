from functools import lru_cache
from fastapi import APIRouter, Depends, HTTPException, status

from app.core.auth import verify_service_key
from app.schemas.risk import SupplierRiskRequest, SupplierRiskResponse
from app.services.risk_model import RiskModelNotFoundError, SupplierRiskScorer

router = APIRouter(
    prefix="/risk",
    tags=["Risk"],
    dependencies=[Depends(verify_service_key)],
)


@lru_cache
def get_risk_scorer() -> SupplierRiskScorer:
    return SupplierRiskScorer()


@router.post("/supplier", response_model=SupplierRiskResponse)
def score_supplier(
    request: SupplierRiskRequest,
    scorer: SupplierRiskScorer = Depends(get_risk_scorer),
) -> SupplierRiskResponse:
    try:
        return scorer.score_supplier(request)
    except RiskModelNotFoundError as exc:
        raise HTTPException(
            status_code=status.HTTP_503_SERVICE_UNAVAILABLE,
            detail=str(exc),
        ) from exc
