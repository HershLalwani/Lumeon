"""Health check endpoint"""
from fastapi import APIRouter
from app.models.analysis_response import HealthResponse
from app.services.pillar_service import pillar_service
from app.core.config import settings

router = APIRouter()


@router.get("/", response_model=HealthResponse)
async def health_check():
    """
    Health check endpoint

    Returns service status, model loading state, and system information
    """
    model_info = pillar_service.get_model_info()

    return HealthResponse(
        status="healthy",
        model_loaded=model_info["loaded"],
        gpu_available=model_info["gpu_available"],
        model_name=model_info["model_name"],
        version=settings.app_version
    )
