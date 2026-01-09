using Lumeon.Api.Client.DTOs;

namespace Lumeon.Api.Client.Services;

/// <summary>
/// Interface for Lumeon backend API client
/// </summary>
public interface ILumeonApiClient
{
    /// <summary>
    /// Check backend health status
    /// </summary>
    Task<HealthResponseDto> CheckHealthAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Analyze CT scan for radiologic findings and tumors
    /// </summary>
    /// <param name="dicomFiles">DICOM files to analyze</param>
    /// <param name="progress">Progress reporter (0-100)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Analysis response with findings and report</returns>
    Task<AnalysisResponseDto> AnalyzeCTScanAsync(
        IEnumerable<string> dicomFiles,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default);
}
