"""API v1 router"""
from fastapi import APIRouter
from app.api.v1.endpoints import analysis, health

router = APIRouter()

# Include endpoint routers
router.include_router(health.router, prefix="/health", tags=["health"])
router.include_router(analysis.router, prefix="/analysis", tags=["analysis"])
