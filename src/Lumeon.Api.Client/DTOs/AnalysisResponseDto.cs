using System.Text.Json.Serialization;

namespace Lumeon.Api.Client.DTOs;

/// <summary>
/// Complete analysis response from Lumeon backend
/// </summary>
public class AnalysisResponseDto
{
    /// <summary>
    /// Detected radiologic findings from Pillar-0 (366 findings)
    /// </summary>
    [JsonPropertyName("findings_response")]
    public FindingsResponseDto FindingsResponse { get; set; } = new();

    /// <summary>
    /// Detected tumors from segmentation model (future implementation)
    /// </summary>
    [JsonPropertyName("detected_tumors")]
    public List<TumorDto> DetectedTumors { get; set; } = new();

    /// <summary>
    /// Natural language radiology report
    /// </summary>
    public string Report { get; set; } = string.Empty;

    /// <summary>
    /// Overall analysis confidence score (0-1)
    /// </summary>
    [JsonPropertyName("confidence_score")]
    public float ConfidenceScore { get; set; }

    /// <summary>
    /// When analysis was performed
    /// </summary>
    [JsonPropertyName("analysis_timestamp")]
    public DateTime AnalysisTimestamp { get; set; }

    /// <summary>
    /// Pillar-0 model version used
    /// </summary>
    [JsonPropertyName("model_version")]
    public string ModelVersion { get; set; } = string.Empty;

    /// <summary>
    /// Time taken for inference in seconds
    /// </summary>
    [JsonPropertyName("inference_time_seconds")]
    public float InferenceTimeSeconds { get; set; }

    /// <summary>
    /// Whether segmentation model results are available
    /// </summary>
    [JsonPropertyName("segmentation_available")]
    public bool SegmentationAvailable { get; set; }
}
