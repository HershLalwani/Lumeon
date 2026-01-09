"""Pydantic models for API responses"""
from pydantic import BaseModel, Field
from typing import List, Tuple, Dict, Optional
from datetime import datetime
from app.models.findings import RadiologicFinding, FindingsResponse


class TumorDto(BaseModel):
    """Tumor detection result"""
    id: str = Field(..., description="Unique tumor identifier")
    centroid: Tuple[float, float, float] = Field(..., description="3D coordinates of tumor center (x, y, z)")
    volume_mm3: float = Field(..., description="Tumor volume in cubic millimeters")
    bounding_box: Dict[str, Tuple[float, float, float]] = Field(
        ...,
        description="Bounding box with min and max coordinates"
    )
    confidence: float = Field(..., ge=0.0, le=1.0, description="Detection confidence score (0-1)")
    anatomical_location: str = Field(..., description="Anatomical description of tumor location")


class AnalysisResponse(BaseModel):
    """Complete analysis response"""
    # Pillar-0 findings (366 radiologic findings)
    findings_response: FindingsResponse = Field(..., description="Detected radiologic findings from Pillar-0")

    # Segmentation results (for future tumor segmentation model)
    detected_tumors: List[TumorDto] = Field(
        default_factory=list,
        description="List of detected tumors (from segmentation model - future implementation)"
    )

    # Report and metadata
    report: str = Field(..., description="Natural language radiology report")
    confidence_score: float = Field(..., ge=0.0, le=1.0, description="Overall analysis confidence")
    analysis_timestamp: datetime = Field(default_factory=datetime.now, description="When analysis was performed")
    model_version: str = Field(..., description="Pillar-0 model version used")
    inference_time_seconds: float = Field(..., description="Time taken for inference")
    segmentation_available: bool = Field(False, description="Whether segmentation model results are available")

    class Config:
        json_schema_extra = {
            "example": {
                "findings_response": {
                    "significant_findings": [
                        {
                            "finding_id": "chest_001",
                            "finding_name": "Lung Mass",
                            "confidence_score": 0.92,
                            "category": "pulmonary",
                            "severity": "high"
                        },
                        {
                            "finding_id": "chest_015",
                            "finding_name": "Atelectasis",
                            "confidence_score": 0.78,
                            "category": "pulmonary",
                            "severity": "moderate"
                        }
                    ],
                    "total_findings_evaluated": 366
                },
                "detected_tumors": [],
                "report": "FINDINGS:\n- Lung mass detected with high confidence (92%)\n- Atelectasis present in lower lobe (78%)\n\nIMPRESSION:\nSignificant pulmonary findings requiring clinical correlation",
                "confidence_score": 0.89,
                "analysis_timestamp": "2026-01-08T10:30:00",
                "model_version": "Pillar0-HeadCT-v1",
                "inference_time_seconds": 45.2,
                "segmentation_available": False
            }
        }


class HealthResponse(BaseModel):
    """Health check response"""
    status: str = Field(..., description="Service status")
    model_loaded: bool = Field(..., description="Whether Pillar-0 model is loaded")
    gpu_available: bool = Field(..., description="Whether GPU is available")
    model_name: str = Field(..., description="Current Pillar-0 model name")
    version: str = Field(..., description="Backend version")
