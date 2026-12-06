from fastapi import APIRouter, Depends, HTTPException, status

from app.core.auth import verify_service_key
from app.schemas.explain import ExplainCheckRequest, ExplainCheckResponse
from app.services.explainer import CheckExplainer
from app.services.llm_client import LlmClient, LlmClientError

router = APIRouter(
    prefix="/explain",
    tags=["Explain"],
    dependencies=[Depends(verify_service_key)],
)


def get_llm_client() -> LlmClient:
    return LlmClient()


@router.post("/check", response_model=ExplainCheckResponse)
def explain_check(
    request: ExplainCheckRequest,
    llm_client: LlmClient = Depends(get_llm_client),
) -> ExplainCheckResponse:
    explainer = CheckExplainer(llm_client=llm_client)
    try:
        return explainer.explain(request)
    except LlmClientError as exc:
        raise HTTPException(
            status_code=status.HTTP_502_BAD_GATEWAY,
            detail=str(exc),
        ) from exc