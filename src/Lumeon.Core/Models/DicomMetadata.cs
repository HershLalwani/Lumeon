namespace Lumeon.Core.Models;

/// <summary>
/// DICOM series metadata
/// </summary>
public class DicomMetadata
{
    public string PatientName { get; set; } = "Unknown";
    public string PatientId { get; set; } = "Unknown";
    public string StudyDate { get; set; } = "Unknown";
    public string StudyDescription { get; set; } = string.Empty;
    public string SeriesDescription { get; set; } = string.Empty;
    public string Modality { get; set; } = "Unknown";
    public int NumberOfSlices { get; set; }
    public double SliceThickness { get; set; }
    public double PixelSpacingX { get; set; }
    public double PixelSpacingY { get; set; }
    public int Rows { get; set; }
    public int Columns { get; set; }
}
