import json
import logging

from app.schemas.explain import (
    CheckInputItem,
    ExplainCheckRequest,
    ExplainCheckResponse,
    LlmExplainOutput,
    RuleExplanationItem,
)
from app.services.llm_client import LlmClient
from app.services.prompts import (
    EXPLAIN_CHECK_SYSTEM_PROMPT,
    build_explain_check_user_prompt,
)

logger = logging.getLogger(__name__)

# Known deterministic evaluators in TracePass (.NET) used to catch cross-rule hallucinations
KNOWN_TRACEPASS_RULE_TYPES = {
    "RequiredFields",
    "CompositionTotals100",
    "RequiredCertificate",
    "CertificateValid",
    "ClaimNeedsEvidence",
    "SupplierVerified",
    "OriginDeclared",
    "TimelineConsistent",
}


class UngroundedExplanationError(Exception):
    """Raised when the LLM references a rule that was not present in the input checks."""


def validate_explanation_grounding(
    input_checks: list[CheckInputItem],
    llm_output: LlmExplainOutput,
) -> None:
    """Ensure every rule mentioned in the LLM output exists in the provided input checks."""
    allowed_pairs = {(c.rule_type, c.rule_name) for c in input_checks}
    allowed_rule_types = {c.rule_type for c in input_checks}
    disallowed_known_types = KNOWN_TRACEPASS_RULE_TYPES - allowed_rule_types

    for item in llm_output.explanations:
        if (item.rule_type, item.rule_name) not in allowed_pairs:
            raise UngroundedExplanationError(
                f"LLM referenced ungrounded rule '{item.rule_type}' ({item.rule_name})."
            )

        combined_text = f"{item.plain_explanation} {' '.join(item.next_actions)}"
        for forbidden_rule in disallowed_known_types:
            if forbidden_rule in combined_text:
                raise UngroundedExplanationError(
                    f"LLM mentioned rule '{forbidden_rule}' which was not in the failed/warning input."
                )

    for forbidden_rule in disallowed_known_types:
        if forbidden_rule in llm_output.summary:
            raise UngroundedExplanationError(
                f"LLM summary mentioned unrequested rule '{forbidden_rule}'."
            )


def _build_deterministic_fallback(
    failed_checks: list[CheckInputItem],
) -> ExplainCheckResponse:
    explanations = [
        RuleExplanationItem(
            rule_type=c.rule_type,
            rule_name=c.rule_name,
            plain_explanation=(
                c.details.strip()
                or f"Rule '{c.rule_name}' returned {c.result} ({c.reason_code or 'no code'})."
            ),
            next_actions=[
                f"Review '{c.rule_name}' requirements and update the passport or supporting evidence."
            ],
        )
        for c in failed_checks
    ]
    return ExplainCheckResponse(
        summary=f"{len(failed_checks)} compliance check(s) require attention before approval.",
        explanations=explanations,
        used_fallback=True,
    )


class CheckExplainer:
    def __init__(self, llm_client: LlmClient) -> None:
        self.llm_client = llm_client

    def explain(self, request: ExplainCheckRequest) -> ExplainCheckResponse:
        non_passing = [c for c in request.checks if c.result in ("Fail", "Warning")]
        if not non_passing:
            return ExplainCheckResponse(
                summary="All evaluated compliance checks passed.",
                explanations=[],
                used_fallback=False,
            )

        payload_json = json.dumps(
            [c.model_dump() for c in non_passing],
            indent=2,
        )
        user_prompt = build_explain_check_user_prompt(payload_json)

        llm_output = self.llm_client.complete_structured(
            system_prompt=EXPLAIN_CHECK_SYSTEM_PROMPT,
            user_prompt=user_prompt,
            response_schema=LlmExplainOutput,
            temperature=0.1,
        )

        try:
            validate_explanation_grounding(non_passing, llm_output)
        except UngroundedExplanationError as exc:
            logger.warning("Grounding check failed (%s); returning deterministic fallback.", exc)
            return _build_deterministic_fallback(non_passing)

        return ExplainCheckResponse(
            summary=llm_output.summary,
            explanations=llm_output.explanations,
            used_fallback=False,
        )