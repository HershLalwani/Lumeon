"""Report generation service"""
from typing import List, Dict, Any
from datetime import datetime
from app.models.findings import RadiologicFinding
from app.core.logging import logger


class ReportService:
    """Service for generating radiology reports from Pillar-0 findings"""

    def __init__(self):
        self.template_header = "Lumeon AI Analysis Report"

    def generate_report(self, findings: List[RadiologicFinding], metadata: Dict) -> str:
        """
        Generate natural language radiology report from Pillar-0 findings

        Args:
            findings: List of significant radiologic findings from Pillar-0
            metadata: DICOM metadata

        Returns:
            Formatted radiology report
        """
        try:
            logger.info(f"Generating report for {len(findings)} detected findings")

            # Build report sections
            report_sections = []

            # Header
            report_sections.append(self._generate_header(metadata))

            # Clinical Information
            report_sections.append(self._generate_clinical_info(metadata))

            # Findings
            report_sections.append(self._generate_findings(findings))

            # Impression
            report_sections.append(self._generate_impression(findings))

            # Recommendations
            report_sections.append(self._generate_recommendations(findings))

            # Footer
            report_sections.append(self._generate_footer())

            # Combine all sections
            report = "\n\n".join(report_sections)

            logger.info("Report generated successfully")
            return report

        except Exception as e:
            logger.error(f"Report generation failed: {str(e)}")
            return self._generate_fallback_report(findings)

    def _generate_header(self, metadata: Dict) -> str:
        """Generate report header"""
        return f"""{self.template_header}
{"=" * len(self.template_header)}

Date: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}
Patient: {metadata.get('patient_name', 'Unknown')}
Patient ID: {metadata.get('patient_id', 'Unknown')}
Study Date: {metadata.get('study_date', 'Unknown')}
Modality: {metadata.get('modality', 'CT')}
Series: {metadata.get('series_description', 'Unknown')}"""

    def _generate_clinical_info(self, metadata: Dict) -> str:
        """Generate clinical information section"""
        return """CLINICAL INDICATION:
AI-assisted tumor detection and analysis"""

    def _generate_findings(self, findings: List[RadiologicFinding]) -> str:
        """Generate findings section from Pillar-0 results"""
        if not findings:
            return """FINDINGS:
AI analysis evaluated 366 radiologic findings.
No significant abnormalities detected above confidence threshold.
The study appears unremarkable."""

        findings_text = ["FINDINGS:"]
        findings_text.append(f"AI-assisted analysis (Pillar-0) evaluated 366 radiologic findings.\n")

        # Group findings by severity
        critical = [f for f in findings if f.severity == "critical"]
        high = [f for f in findings if f.severity == "high"]
        moderate = [f for f in findings if f.severity == "moderate"]
        low = [f for f in findings if f.severity == "low"]

        # Critical findings first
        if critical:
            findings_text.append("CRITICAL FINDINGS:")
            for finding in critical:
                findings_text.append(
                    f"  • {finding.finding_name} - Confidence: {finding.confidence_score*100:.0f}% "
                    f"[{finding.category}]"
                )
            findings_text.append("")

        # High severity findings
        if high:
            findings_text.append("SIGNIFICANT FINDINGS:")
            for finding in high:
                findings_text.append(
                    f"  • {finding.finding_name} - Confidence: {finding.confidence_score*100:.0f}% "
                    f"[{finding.category}]"
                )
            findings_text.append("")

        # Moderate findings
        if moderate:
            findings_text.append("MODERATE FINDINGS:")
            for finding in moderate:
                findings_text.append(
                    f"  • {finding.finding_name} - Confidence: {finding.confidence_score*100:.0f}% "
                    f"[{finding.category}]"
                )
            findings_text.append("")

        # Low severity findings (mention count only to avoid clutter)
        if low:
            findings_text.append(f"MINOR FINDINGS: {len(low)} additional minor findings detected.")

        return "\n".join(findings_text)

    def _generate_impression(self, findings: List[RadiologicFinding]) -> str:
        """Generate impression section from Pillar-0 findings"""
        if not findings:
            return """IMPRESSION:
No significant abnormalities detected by AI analysis."""

        impressions = ["IMPRESSION:"]

        # Count findings by severity
        critical_count = sum(1 for f in findings if f.severity == "critical")
        high_count = sum(1 for f in findings if f.severity == "high")
        moderate_count = sum(1 for f in findings if f.severity == "moderate")

        if critical_count > 0:
            impressions.append(
                f"CRITICAL: {critical_count} critical finding(s) identified requiring immediate attention."
            )

        if high_count > 0:
            impressions.append(
                f"{high_count} significant finding(s) requiring urgent clinical correlation."
            )

        if moderate_count > 0:
            impressions.append(
                f"{moderate_count} moderate finding(s) noted for clinical review."
            )

        # Overall assessment
        if critical_count > 0 or high_count > 0:
            impressions.append("\nComprehensive clinical evaluation recommended.")
        elif moderate_count > 0:
            impressions.append("\nClinical correlation and follow-up recommended.")
        else:
            impressions.append("\nFindings noted. Clinical correlation as appropriate.")

        return "\n".join(impressions)

    def _generate_recommendations(self, findings: List[RadiologicFinding]) -> str:
        """Generate recommendations section based on findings"""
        if not findings:
            return """RECOMMENDATIONS:
Continue routine screening as per clinical guidelines."""

        recommendations = ["RECOMMENDATIONS:"]

        # Critical findings
        if any(f.severity == "critical" for f in findings):
            recommendations.append("1. URGENT: Immediate clinical notification and evaluation required")
            recommendations.append("2. Consider emergency consultation as appropriate")

        # High severity findings
        if any(f.severity == "high" for f in findings):
            recommendations.append("3. Clinical correlation with patient history and symptoms")
            recommendations.append("4. Consider additional diagnostic imaging or procedures")
            recommendations.append("5. Multidisciplinary team review recommended")

        # Moderate findings
        if any(f.severity == "moderate" for f in findings):
            recommendations.append("6. Follow-up imaging at appropriate interval")
            recommendations.append("7. Comparison with prior studies if available")

        # General
        recommendations.append("8. All AI-generated findings require validation by qualified radiologist")

        return "\n".join(recommendations)

    def _generate_footer(self) -> str:
        """Generate report footer"""
        return """
---
IMPORTANT DISCLAIMER:
This report was generated using AI-assisted analysis (Pillar-0 model).
All findings must be validated by a qualified radiologist.
This system is intended for research and educational purposes.
Clinical decisions should not be based solely on AI-generated results.

Report generated by: Lumeon AI Backend
Model: Pillar-0 Radiology Foundation Model"""

    def _generate_fallback_report(self, findings: List[RadiologicFinding]) -> str:
        """Generate simple fallback report if main generation fails"""
        return f"""Lumeon AI Analysis Report
Generated: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}

FINDINGS:
{len(findings)} radiologic finding(s) detected by Pillar-0 AI analysis.

IMPRESSION:
Automated analysis completed. Clinical correlation required.

RECOMMENDATIONS:
All findings require validation by qualified radiologist.

This is a simplified report due to processing limitations.
Please review detailed findings data."""


# Global service instance
report_service = ReportService()
