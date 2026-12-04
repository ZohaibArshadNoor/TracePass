import json
import httpx
import pytest
from pydantic import BaseModel

from app.core.config import Settings
from app.services.llm_client import LlmClient, LlmClientError


class SampleOutput(BaseModel):
    cert_type: str
    confidence: float


def _make_settings(**overrides) -> Settings:
    defaults = {
        "llm_provider": "groq",
        "llm_model": "llama-3.3-70b-versatile",
        "llm_api_key": "fake-groq-key",
        "llm_fallback_provider": "",
        "llm_fallback_model": "gemini-2.5-flash",
        "llm_fallback_api_key": "",
        "llm_timeout_seconds": 5.0,
        "llm_max_retries": 1,
    }
    defaults.update(overrides)
    return Settings(**defaults)


def test_groq_structured_output_parses_successfully() -> None:
    def handler(request: httpx.Request) -> httpx.Response:
        assert request.headers["Authorization"] == "Bearer fake-groq-key"
        return httpx.Response(
            200,
            json={
                "choices": [
                    {
                        "message": {
                            "content": '```json\n{"cert_type": "GOTS", "confidence": 0.94}\n```'
                        }
                    }
                ],
                "usage": {"prompt_tokens": 50, "completion_tokens": 12},
            },
        )

    client = LlmClient(
        settings=_make_settings(),
        transport=httpx.MockTransport(handler),
    )
    result = client.complete_structured("sys", "usr", SampleOutput)
    assert result.cert_type == "GOTS"
    assert result.confidence == 0.94


def test_gemini_structured_output_parses_successfully() -> None:
    def handler(request: httpx.Request) -> httpx.Response:
        assert request.headers["x-goog-api-key"] == "fake-gemini-key"
        return httpx.Response(
            200,
            json={
                "candidates": [
                    {
                        "content": {
                            "parts": [
                                {"text": json.dumps({"cert_type": "GRS", "confidence": 0.88})}
                            ]
                        }
                    }
                ],
                "usageMetadata": {"promptTokenCount": 40, "candidatesTokenCount": 10},
            },
        )

    client = LlmClient(
        settings=_make_settings(
            llm_provider="gemini",
            llm_model="gemini-2.5-flash",
            llm_api_key="fake-gemini-key",
        ),
        transport=httpx.MockTransport(handler),
    )
    result = client.complete_structured("sys", "usr", SampleOutput)
    assert result.cert_type == "GRS"
    assert result.confidence == 0.88


def test_retries_on_503_then_succeeds() -> None:
    calls = {"count": 0}

    def handler(request: httpx.Request) -> httpx.Response:
        calls["count"] += 1
        if calls["count"] == 1:
            return httpx.Response(503, text="Service Unavailable")
        return httpx.Response(
            200,
            json={
                "choices": [
                    {"message": {"content": '{"cert_type": "OekoTex100", "confidence": 0.9}'}}
                ]
            },
        )

    client = LlmClient(
        settings=_make_settings(llm_max_retries=1),
        transport=httpx.MockTransport(handler),
    )
    result = client.complete_structured("sys", "usr", SampleOutput)
    assert calls["count"] == 2
    assert result.cert_type == "OekoTex100"


def test_raises_when_schema_fails_twice() -> None:
    def handler(request: httpx.Request) -> httpx.Response:
        return httpx.Response(
            200,
            json={"choices": [{"message": {"content": '{"wrong_field": 123}'}}]},
        )

    client = LlmClient(
        settings=_make_settings(),
        transport=httpx.MockTransport(handler),
    )
    with pytest.raises(LlmClientError, match="failed schema validation twice"):
        client.complete_structured("sys", "usr", SampleOutput)


def test_falls_back_from_groq_to_gemini() -> None:
    def handler(request: httpx.Request) -> httpx.Response:
        if "groq.com" in str(request.url):
            return httpx.Response(429, text="Rate limited")
        return httpx.Response(
            200,
            json={
                "candidates": [
                    {
                        "content": {
                            "parts": [{"text": '{"cert_type": "GOTS", "confidence": 0.91}'}]
                        }
                    }
                ]
            },
        )

    client = LlmClient(
        settings=_make_settings(
            llm_max_retries=0,
            llm_fallback_provider="gemini",
            llm_fallback_model="gemini-2.5-flash",
            llm_fallback_api_key="fake-gemini-key",
        ),
        transport=httpx.MockTransport(handler),
    )
    result = client.complete_structured("sys", "usr", SampleOutput)
    assert result.cert_type == "GOTS"