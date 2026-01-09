namespace Lumeon.Api.Client.DTOs;

/// <summary>
/// Tumor detection result from segmentation model (future implementation)
/// </summary>
public class TumorDto
{
    /// <summary>
    /// Unique tumor identifier
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// 3D coordinates of tumor center (x, y, z)
    /// </summary>
    public float[] Centroid { get; set; } = new float[3];

    /// <summary>
    /// Tumor volume in cubic millimeters
    /// </summary>
    public float VolumeMm3 { get; set; }

    /// <summary>
    /// Bounding box with min and max coordinates
    /// </summary>
    public BoundingBox BoundingBox { get; set; } = new();

    /// <summary>
    /// Detection confidence score (0-1)
    /// </summary>
    public float Confidence { get; set; }

    /// <summary>
    /// Anatomical description of tumor location
    /// </summary>
    public string AnatomicalLocation { get; set; } = string.Empty;
}

/// <summary>
/// 3D bounding box
/// </summary>
public class BoundingBox
{
    public float[] Min { get; set; } = new float[3];
    public float[] Max { get; set; } = new float[3];
}
