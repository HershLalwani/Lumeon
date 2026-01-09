using System.Text.Json.Serialization;

namespace Lumeon.Api.Client.DTOs;

/// <summary>
/// Health check response from backend
/// </summary>
public class HealthResponseDto
{
    /// <summary>
    /// Service status
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Whether Pillar-0 model is loaded
    /// </summary>
    [JsonPropertyName("model_loaded")]
    public bool ModelLoaded { get; set; }

    /// <summary>
    /// Whether GPU is available for inference
    /// </summary>
    [JsonPropertyName("gpu_available")]
    public bool GpuAvailable { get; set; }

    /// <summary>
    /// Current Pillar-0 model name
    /// </summary>
    [JsonPropertyName("model_name")]
    public string ModelName { get; set; } = string.Empty;

    /// <summary>
    /// Backend version
    /// </summary>
    public string Version { get; set; } = string.Empty;
}
