"""Service to map Pillar-0 outputs to radiologic findings"""
from typing import List, Dict, Any
from app.models.findings import RadiologicFinding, FindingsResponse
from app.core.logging import logger


class FindingsMapper:
    """Maps Pillar-0 model outputs (366 finding scores) to structured findings"""

    def __init__(self):
        # Pillar-0 evaluates 366 clinically grounded findings
        # This is a subset of common findings - in production, load from complete mapping
        self.finding_definitions = self._load_finding_definitions()

    def _load_finding_definitions(self) -> Dict[int, Dict[str, str]]:
        """
        Load the 366 finding definitions
        In production, this would load from a configuration file or database
        For now, we'll define a subset of common findings
        """
        return {
            # Chest CT findings
            0: {"name": "Lung Mass", "category": "pulmonary", "severity": "high"},
            1: {"name": "Pulmonary Nodule", "category": "pulmonary", "severity": "moderate"},
            2: {"name": "Atelectasis", "category": "pulmonary", "severity": "moderate"},
            3: {"name": "Pleural Effusion", "category": "pulmonary", "severity": "moderate"},
            4: {"name": "Pneumothorax", "category": "pulmonary", "severity": "high"},
            5: {"name": "Consolidation", "category": "pulmonary", "severity": "moderate"},
            6: {"name": "Interstitial Pattern", "category": "pulmonary", "severity": "low"},
            7: {"name": "Cardiomegaly", "category": "cardiac", "severity": "moderate"},
            8: {"name": "Aortic Dissection", "category": "vascular", "severity": "critical"},
            9: {"name": "Pericardial Effusion", "category": "cardiac", "severity": "moderate"},
            10: {"name": "Mediastinal Mass", "category": "mediastinal", "severity": "high"},

            # Abdomen CT findings
            11: {"name": "Pancreatic Mass", "category": "abdomen", "severity": "high"},
            12: {"name": "Liver Lesion", "category": "abdomen", "severity": "moderate"},
            13: {"name": "Splenomegaly", "category": "abdomen", "severity": "low"},
            14: {"name": "Kidney Mass", "category": "abdomen", "severity": "high"},
            15: {"name": "Appendicitis", "category": "abdomen", "severity": "high"},
            16: {"name": "Bowel Obstruction", "category": "abdomen", "severity": "high"},
            17: {"name": "Ascites", "category": "abdomen", "severity": "moderate"},
            18: {"name": "Gallstones", "category": "abdomen", "severity": "low"},
            19: {"name": "Hydronephrosis", "category": "abdomen", "severity": "moderate"},
            20: {"name": "Free Air", "category": "abdomen", "severity": "critical"},

            # Head CT findings
            21: {"name": "Intracranial Hemorrhage", "category": "neurological", "severity": "critical"},
            22: {"name": "Ischemic Stroke", "category": "neurological", "severity": "critical"},
            23: {"name": "Mass Effect", "category": "neurological", "severity": "high"},
            24: {"name": "Hydrocephalus", "category": "neurological", "severity": "high"},
            25: {"name": "Skull Fracture", "category": "neurological", "severity": "high"},

            # ... In production, define all 366 findings
            # For mock inference, we'll generate findings dynamically
        }

    def map_scores_to_findings(
        self,
        finding_scores: List[float],
        threshold: float = 0.5
    ) -> FindingsResponse:
        """
        Convert Pillar-0's 366 finding scores to structured findings

        Args:
            finding_scores: List of 366 confidence scores (0-1) from Pillar-0
            threshold: Minimum confidence to include in significant findings

        Returns:
            FindingsResponse with all findings and significant findings
        """
        try:
            logger.info(f"Mapping {len(finding_scores)} finding scores to structured findings")

            all_findings = []
            significant_findings = []

            for idx, score in enumerate(finding_scores):
                # Get finding definition (or create placeholder if beyond our subset)
                if idx in self.finding_definitions:
                    definition = self.finding_definitions[idx]
                    finding_name = definition["name"]
                    category = definition["category"]
                    severity = definition["severity"]
                else:
                    # Placeholder for findings beyond our subset
                    finding_name = f"Finding {idx + 1}"
                    category = "general"
                    severity = "low"

                finding = RadiologicFinding(
                    finding_id=f"finding_{idx:03d}",
                    finding_name=finding_name,
                    confidence_score=score,
                    category=category,
                    severity=severity
                )

                all_findings.append(finding)

                # Add to significant findings if above threshold
                if score >= threshold:
                    significant_findings.append(finding)

            # Sort significant findings by confidence (descending)
            significant_findings.sort(key=lambda x: x.confidence_score, reverse=True)

            logger.info(f"Found {len(significant_findings)} significant findings above threshold {threshold}")

            return FindingsResponse(
                findings=all_findings,
                significant_findings=significant_findings,
                total_findings_evaluated=len(finding_scores)
            )

        except Exception as e:
            logger.error(f"Failed to map findings: {str(e)}")
            raise

    def create_mock_findings(self, modality: str = "chest") -> FindingsResponse:
        """
        Create mock findings for development/testing
        Simulates realistic Pillar-0 output

        Args:
            modality: CT modality (chest, abdomen, head)

        Returns:
            FindingsResponse with mock findings
        """
        logger.info(f"Creating mock findings for {modality} CT")

        if modality == "chest":
            significant = [
                RadiologicFinding(
                    finding_id="finding_000",
                    finding_name="Lung Mass",
                    confidence_score=0.92,
                    category="pulmonary",
                    severity="high"
                ),
                RadiologicFinding(
                    finding_id="finding_001",
                    finding_name="Pulmonary Nodule",
                    confidence_score=0.78,
                    category="pulmonary",
                    severity="moderate"
                ),
                RadiologicFinding(
                    finding_id="finding_002",
                    finding_name="Atelectasis",
                    confidence_score=0.65,
                    category="pulmonary",
                    severity="moderate"
                )
            ]
        elif modality == "abdomen":
            significant = [
                RadiologicFinding(
                    finding_id="finding_011",
                    finding_name="Pancreatic Mass",
                    confidence_score=0.88,
                    category="abdomen",
                    severity="high"
                ),
                RadiologicFinding(
                    finding_id="finding_017",
                    finding_name="Ascites",
                    confidence_score=0.72,
                    category="abdomen",
                    severity="moderate"
                )
            ]
        elif modality == "head":
            significant = [
                RadiologicFinding(
                    finding_id="finding_021",
                    finding_name="Intracranial Hemorrhage",
                    confidence_score=0.85,
                    category="neurological",
                    severity="critical"
                )
            ]
        else:
            significant = []

        return FindingsResponse(
            findings=significant,  # In mock, only return significant
            significant_findings=significant,
            total_findings_evaluated=366
        )


# Global service instance
findings_mapper = FindingsMapper()
