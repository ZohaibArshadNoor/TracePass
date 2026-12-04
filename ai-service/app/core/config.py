from functools import lru_cache
from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    app_name: str = "TracePass AI Service"
    environment: str = "development"
    ai_service_key: str = "dev-ai-service-key-change-me"

    # Primary LLM (Groq free tier recommended for speed + JSON reliability)
    llm_provider: str = "groq"  # "groq" | "gemini"
    llm_model: str = "llama-3.3-70b-versatile"
    llm_api_key: str = ""

    # Optional fallback LLM (e.g., Gemini free tier if Groq hits rate limit)
    llm_fallback_provider: str = ""  # "" | "gemini" | "groq"
    llm_fallback_model: str = "gemini-2.5-flash"
    llm_fallback_api_key: str = ""

    llm_timeout_seconds: float = 25.0
    llm_max_retries: int = 2

    model_config = SettingsConfigDict(
        env_file=".env",
        env_file_encoding="utf-8",
        extra="ignore",
    )


@lru_cache
def get_settings() -> Settings:
    return Settings()