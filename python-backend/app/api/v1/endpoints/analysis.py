"""Analysis endpoint for CT scan tumor detection"""
from fastapi import APIRouter, UploadFile, File, HTTPException
from typing import List
import tempfile
import shutil
from pathlib import Path
import time
from datetime import datetime
import uuid

from app.models.analysis_response import AnalysisResponse, TumorDto
from app.models.findings import FindingsResponse
from app.services.pillar_service import pillar_service
from app.services.preprocessing_service import preprocessing_service
from app.services.report_service import report_service
from app.services.findings_mapper import findings_mapper
from app.core.logging import logger
from app.core.config import settings

router = APIRouter()


@router.post("/analyze", response_model=AnalysisResponse)
async def analyze_ct_scan(files: List[UploadFile] = File(...)):
    """
    Analyze CT scan for tumor detection

    Upload DICOM files (one or multiple slices) for AI-powered tumor detection.

    Args:
        files: List of DICOM files

    Returns:
        AnalysisResponse with detected tumors and radiology report

    Raises:
        HTTPException: If analysis fails
    """
    start_time = time.time()

    try:
        logger.info(f"Received {len(files)} file(s) for analysis")

        # Create temporary directory for DICOM files
        with tempfile.TemporaryDirectory() as temp_dir:
            temp_path = Path(temp_dir)

            # Save uploaded files
            for upload_file in files:
                file_path = temp_path / upload_file.filename
                with open(file_path, "wb") as buffer:
                    shutil.copyfileobj(upload_file.file, buffer)

            logger.info(f"Saved {len(files)} files to temporary directory")

            # Step 1: Load DICOM series
            volume, metadata = await preprocessing_service.load_dicom_series(str(temp_path))

            # Step 2: Preprocess volume
            preprocessed_volume = await preprocessing_service.preprocess_volume(volume, metadata)

            # Step 3: Run Pillar-0 inference (366 finding scores)
            inference_results = await pillar_service.run_inference(preprocessed_volume)
            finding_scores = inference_results.get("finding_scores", [])

            # Step 4: Map finding scores to structured findings
            findings_response = findings_mapper.map_scores_to_findings(
                finding_scores,
                threshold=0.5  # Only show findings with >50% confidence
            )

            # Step 5: Generate report from findings
            report = report_service.generate_report(
                findings_response.significant_findings,
                metadata
            )

            # Step 6: Placeholder for future segmentation model
            # TODO: Add tumor segmentation model here
            detected_tumors = []  # Will be populated when segmentation is added

            # Calculate overall confidence
            if findings_response.significant_findings:
                overall_confidence = sum(
                    f.confidence_score for f in findings_response.significant_findings
                ) / len(findings_response.significant_findings)
            else:
                overall_confidence = 1.0  # High confidence of no significant findings

            # Calculate inference time
            inference_time = time.time() - start_time

            logger.info(
                f"Analysis completed in {inference_time:.2f}s. "
                f"Found {len(findings_response.significant_findings)} significant findings."
            )

            return AnalysisResponse(
                findings_response=findings_response,
                detected_tumors=detected_tumors,
                report=report,
                confidence_score=overall_confidence,
                analysis_timestamp=datetime.now(),
                model_version=settings.pillar_model_name,
                inference_time_seconds=round(inference_time, 2),
                segmentation_available=False  # Will be True when segmentation model is added
            )

    except Exception as e:
        logger.error(f"Analysis failed: {str(e)}")
        raise HTTPException(
            status_code=500,
            detail=f"Analysis failed: {str(e)}"
        )
