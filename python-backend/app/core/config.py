"""Application configuration using Pydantic settings"""
from pydantic_settings import BaseSettings, SettingsConfigDict
from typing import Optional
import os


class Settings(BaseSettings):
    """Application settings"""

    # API Configuration
    app_name: str = "Lumeon AI Backend"
    app_version: str = "0.1.0"
    api_v1_prefix: str = "/api/v1"

    # Server Configuration
    host: str = "0.0.0.0"
    port: int = 8000
    log_level: str = "info"

    # Model Configuration
    pillar_model_name: str = "YalaLab/Pillar0-HeadCT"
    pillar_model_path: Optional[str] = "./models/pillar0"
    use_gpu: bool = True

    # Hugging Face
    hf_token: Optional[str] = os.getenv("HF_TOKEN", "")

    # CORS
    allowed_origins: list = ["*"]  # Configure for production

    model_config = SettingsConfigDict(
        env_file=".env",
        env_file_encoding="utf-8",
        case_sensitive=False
    )


# Global settings instance
settings = Settings()
