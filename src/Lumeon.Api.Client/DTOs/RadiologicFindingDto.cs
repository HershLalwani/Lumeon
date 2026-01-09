namespace Lumeon.Api.Client.DTOs;

/// <summary>
/// Individual radiologic finding detected by Pillar-0
/// </summary>
public class RadiologicFindingDto
{
    /// <summary>
    /// Unique identifier for the finding
    /// </summary>
    public string FindingId { get; set; } = string.Empty;

    /// <summary>
    /// Clinical name of the finding (e.g., "Lung Mass", "Atelectasis")
    /// </summary>
    public string FindingName { get; set; } = string.Empty;

    /// <summary>
    /// Confidence score (0-1)
    /// </summary>
    public float ConfidenceScore { get; set; }

    /// <summary>
    /// Category (e.g., "pulmonary", "cardiac", "abdomen")
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Severity level (critical, high, moderate, low)
    /// </summary>
    public string? Severity { get; set; }
}
