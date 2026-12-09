from typing import Literal
from pydantic import BaseModel, Field


class SupplierRiskRequest(BaseModel):
    expired_late_cert_share: float = Field(ge=0.0, le=1.0)
    failed_check_rate: float = Field(ge=0.0, le=1.0)
    correction_requests_per_submission: float = Field(ge=0.0, le=50.0)
    late_shipment_rate: float = Field(ge=0.0, le=1.0)
    months_active: int = Field(ge=0, le=1200)


class RiskFactorItem(BaseModel):
    feature: str
    label: str
    impact: float
    direction: Literal["increases_risk", "reduces_risk"]


class SupplierRiskResponse(BaseModel):
    score: int = Field(ge=0, le=100)
    band: Literal["Low", "Medium", "High"]
    top_factors: list[RiskFactorItem]
    model_version: str
    synthetic_data_notice: str
