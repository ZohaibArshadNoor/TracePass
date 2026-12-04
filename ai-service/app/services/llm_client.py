import json
import logging
import time
from typing import TypeVar

import httpx
from pydantic import BaseModel, ValidationError

from app.core.config import Settings, get_settings

logger = logging.getLogger(__name__)

T = TypeVar("T", bound=BaseModel)

RETRYABLE_STATUS_CODES = {429, 500, 502, 503, 504}


class LlmClientError(Exception):
    """Raised when the LLM provider fails or returns invalid structured output."""


def _strip_markdown_fences(raw_text: str) -> str:
    text = raw_text.strip()
    if text.startswith("```"):
        lines = text.splitlines()
        if lines and lines[0].startswith("```"):
            lines = lines[1:]
        if lines and lines[-1].strip() == "```":
            lines = lines[:-1]
        text = "\n".join(lines).strip()
    return text


class LlmClient:
    def __init__(
        self,
        settings: Settings | None = None,
        transport: httpx.BaseTransport | None = None,
    ) -> None:
        self.settings = settings or get_settings()
        self._transport = transport

    def complete_structured(
        self,
        system_prompt: str,
        user_prompt: str,
        response_schema: type[T],
        temperature: float = 0.1,
    ) -> T:
        """
        Call the primary LLM (and optional fallback provider) and validate
        the JSON output against `response_schema`. Retries once if JSON/schema fails.
        """
        providers = self._configured_providers()
        if not providers:
            raise LlmClientError("No LLM provider and API key configured.")

        last_error: Exception | None = None
        for provider, model, api_key in providers:
            try:
                return self._execute_with_schema_retry(
                    provider=provider,
                    model=model,
                    api_key=api_key,
                    system_prompt=system_prompt,
                    user_prompt=user_prompt,
                    response_schema=response_schema,
                    temperature=temperature,
                )
            except LlmClientError as exc:
                last_error = exc
                logger.warning(
                    "LLM provider '%s' failed (%s). Trying fallback if configured.",
                    provider,
                    type(exc).__name__,
                )

        raise LlmClientError(f"All configured LLM providers failed: {last_error}")

    def _configured_providers(self) -> list[tuple[str, str, str]]:
        providers: list[tuple[str, str, str]] = []
        if self.settings.llm_provider and self.settings.llm_api_key:
            providers.append(
                (
                    self.settings.llm_provider.lower().strip(),
                    self.settings.llm_model,
                    self.settings.llm_api_key,
                )
            )
        if (
            self.settings.llm_fallback_provider
            and self.settings.llm_fallback_api_key
        ):
            providers.append(
                (
                    self.settings.llm_fallback_provider.lower().strip(),
                    self.settings.llm_fallback_model,
                    self.settings.llm_fallback_api_key,
                )
            )
        return providers

    def _execute_with_schema_retry(
        self,
        provider: str,
        model: str,
        api_key: str,
        system_prompt: str,
        user_prompt: str,
        response_schema: type[T],
        temperature: float,
    ) -> T:
        current_user_prompt = user_prompt
        last_validation_error: Exception | None = None

        # Allow 1 initial attempt + 1 retry if JSON/Pydantic validation fails
        for schema_attempt in range(2):
            raw_content = self._call_provider_with_retries(
                provider=provider,
                model=model,
                api_key=api_key,
                system_prompt=system_prompt,
                user_prompt=current_user_prompt,
                temperature=temperature,
            )
            cleaned = _strip_markdown_fences(raw_content)
            try:
                parsed = json.loads(cleaned)
                return response_schema.model_validate(parsed)
            except (json.JSONDecodeError, ValidationError) as exc:
                last_validation_error = exc
                logger.warning(
                    "Schema validation failed on attempt %d for %s/%s.",
                    schema_attempt + 1,
                    provider,
                    model,
                )
                current_user_prompt = (
                    f"{user_prompt}\n\n"
                    "IMPORTANT: Your previous response failed JSON schema validation. "
                    "Return ONLY a single valid JSON object matching the exact requested schema."
                )

        raise LlmClientError(
            f"LLM output failed schema validation twice: {last_validation_error}"
        )

    def _call_provider_with_retries(
        self,
        provider: str,
        model: str,
        api_key: str,
        system_prompt: str,
        user_prompt: str,
        temperature: float,
    ) -> str:
        max_attempts = max(1, self.settings.llm_max_retries + 1)

        with httpx.Client(
            timeout=self.settings.llm_timeout_seconds,
            transport=self._transport,
        ) as client:
            for attempt in range(max_attempts):
                try:
                    if provider == "groq":
                        return self._call_groq(
                            client, model, api_key, system_prompt, user_prompt, temperature
                        )
                    if provider == "gemini":
                        return self._call_gemini(
                            client, model, api_key, system_prompt, user_prompt, temperature
                        )
                    raise LlmClientError(f"Unsupported LLM provider: {provider}")
                except (httpx.TimeoutException, httpx.TransportError) as exc:
                    if attempt == max_attempts - 1:
                        raise LlmClientError(
                            f"Network/timeout error calling {provider}: {exc}"
                        ) from exc
                    time.sleep(0.2 * (attempt + 1))
                except httpx.HTTPStatusError as exc:
                    status_code = exc.response.status_code
                    if status_code in RETRYABLE_STATUS_CODES and attempt < max_attempts - 1:
                        time.sleep(0.3 * (attempt + 1))
                        continue
                    raise LlmClientError(
                        f"{provider} returned HTTP {status_code}."
                    ) from exc

        raise LlmClientError(f"Exhausted retries calling {provider}.")

    def _call_groq(
        self,
        client: httpx.Client,
        model: str,
        api_key: str,
        system_prompt: str,
        user_prompt: str,
        temperature: float,
    ) -> str:
        response = client.post(
            "https://api.groq.com/openai/v1/chat/completions",
            headers={
                "Authorization": f"Bearer {api_key}",
                "Content-Type": "application/json",
            },
            json={
                "model": model,
                "messages": [
                    {"role": "system", "content": system_prompt},
                    {"role": "user", "content": user_prompt},
                ],
                "temperature": temperature,
                "response_format": {"type": "json_object"},
            },
        )
        response.raise_for_status()
        payload = response.json()

        usage = payload.get("usage", {})
        logger.info(
            "LLM usage provider=groq model=%s prompt_tokens=%s completion_tokens=%s",
            model,
            usage.get("prompt_tokens"),
            usage.get("completion_tokens"),
        )
        try:
            return payload["choices"][0]["message"]["content"]
        except (KeyError, IndexError, TypeError) as exc:
            raise LlmClientError("Unexpected Groq response shape.") from exc

    def _call_gemini(
        self,
        client: httpx.Client,
        model: str,
        api_key: str,
        system_prompt: str,
        user_prompt: str,
        temperature: float,
    ) -> str:
        # Send API key in header rather than URL query string so secrets never enter logs
        url = f"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent"
        response = client.post(
            url,
            headers={
                "x-goog-api-key": api_key,
                "Content-Type": "application/json",
            },
            json={
                "systemInstruction": {"parts": [{"text": system_prompt}]},
                "contents": [{"role": "user", "parts": [{"text": user_prompt}]}],
                "generationConfig": {
                    "temperature": temperature,
                    "responseMimeType": "application/json",
                },
            },
        )
        response.raise_for_status()
        payload = response.json()

        usage = payload.get("usageMetadata", {})
        logger.info(
            "LLM usage provider=gemini model=%s prompt_tokens=%s completion_tokens=%s",
            model,
            usage.get("promptTokenCount"),
            usage.get("candidatesTokenCount"),
        )
        try:
            return payload["candidates"][0]["content"]["parts"][0]["text"]
        except (KeyError, IndexError, TypeError) as exc:
            raise LlmClientError("Unexpected Gemini response shape.") from exc