"""
Lumeon AI Backend
FastAPI application for Pillar-0 tumor detection
"""
from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware
from contextlib import asynccontextmanager

from app.core.config import settings
from app.core.logging import logger, setup_logging
from app.api.v1 import router as api_v1_router
from app.services.pillar_service import pillar_service


@asynccontextmanager
async def lifespan(app: FastAPI):
    """Application lifespan handler"""
    # Startup
    logger.info("Starting Lumeon AI Backend...")
    logger.info(f"Version: {settings.app_version}")
    logger.info(f"Model: {settings.pillar_model_name}")
    logger.info(f"GPU Enabled: {settings.use_gpu}")

    # Load Pillar-0 model
    try:
        pillar_service.load_model()
        logger.info("Model loaded successfully")
    except Exception as e:
        logger.warning(f"Model loading failed: {e}")
        logger.warning("Server will use mock inference")

    yield

    # Shutdown
    logger.info("Shutting down Lumeon AI Backend...")


# Create FastAPI app
app = FastAPI(
    title=settings.app_name,
    version=settings.app_version,
    description="AI-powered tumor detection backend using Pillar-0 radiology model",
    lifespan=lifespan,
    docs_url="/docs",
    redoc_url="/redoc"
)

# Configure CORS
app.add_middleware(
    CORSMiddleware,
    allow_origins=settings.allowed_origins,
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# Include API routes
app.include_router(api_v1_router, prefix=settings.api_v1_prefix)


@app.get("/")
async def root():
    """Root endpoint"""
    return {
        "name": settings.app_name,
        "version": settings.app_version,
        "status": "running",
        "docs": "/docs",
        "health": f"{settings.api_v1_prefix}/health"
    }


if __name__ == "__main__":
    import uvicorn

    # Setup logging
    setup_logging(settings.log_level)

    # Run server
    uvicorn.run(
        "app.main:app",
        host=settings.host,
        port=settings.port,
        reload=True,
        log_level=settings.log_level.lower()
    )
