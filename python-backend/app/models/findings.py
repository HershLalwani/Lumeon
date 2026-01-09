"""Radiologic findings data models"""
from pydantic import BaseModel, Field
from typing import List, Optional


class RadiologicFinding(BaseModel):
    """Individual radiologic finding"""
    finding_id: str = Field(..., description="Unique identifier for the finding")
    finding_name: str = Field(..., description="Clinical name of the finding")
    confidence_score: float = Field(..., ge=0.0, le=1.0, description="Confidence score (0-1)")
    category: str = Field(..., description="Category (e.g., 'lung', 'cardiac', 'abdomen')")
    severity: Optional[str] = Field(None, description="Severity level if applicable")

    class Config:
        json_schema_extra = {
            "example": {
                "finding_id": "chest_001",
                "finding_name": "Lung Mass",
                "confidence_score": 0.92,
                "category": "pulmonary",
                "severity": "high"
            }
        }


class FindingsResponse(BaseModel):
    """Collection of detected findings"""
    findings: List[RadiologicFinding] = Field(default_factory=list, description="All detected findings")
    significant_findings: List[RadiologicFinding] = Field(
        default_factory=list,
        description="Findings above significance threshold"
    )
    total_findings_evaluated: int = Field(366, description="Total number of findings evaluated")

    class Config:
        json_schema_extra = {
            "example": {
                "findings": [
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
                "significant_findings": [
                    {
                        "finding_id": "chest_001",
                        "finding_name": "Lung Mass",
                        "confidence_score": 0.92,
                        "category": "pulmonary",
                        "severity": "high"
                    }
                ],
                "total_findings_evaluated": 366
            }
        }
