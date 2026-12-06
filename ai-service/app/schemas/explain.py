from typing import Literal
from pydantic import BaseModel, Field


class CheckInputItem(BaseModel):
    rule_name: str = Field(min_length=1)
    rule_type: str = Field(min_length=1)
    severity: Literal["Blocking", "Warning"]
    result: Literal["Pass", "Fail", "Warning"]
    reason_code: str = ""
    details: str = ""


class ExplainCheckRequest(BaseModel):
    product_name: str | None = None
    checks: list[CheckInputItem] = Field(min_length=1)


class RuleExplanationItem(BaseModel):
    rule_type: str
    rule_name: str
    plain_explanation: str
    next_actions: list[str] = Field(default_factory=list)


class LlmExplainOutput(BaseModel):
    summary: str
    explanations: list[RuleExplanationItem] = Field(default_factory=list)


class ExplainCheckResponse(BaseModel):
    summary: str
    explanations: list[RuleExplanationItem] = Field(default_factory=list)
    used_fallback: bool = False