using Lumeon.Core.Models;

namespace Lumeon.Core.Services;

/// <summary>
/// Interface for DICOM file processing
/// </summary>
public interface IDicomService
{
    /// <summary>
    /// Load DICOM series from directory or single file
    /// </summary>
    /// <param name="path">Path to DICOM directory or file</param>
    /// <param name="progress">Progress reporter (0-100)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Volume data extracted from DICOM series</returns>
    Task<VolumeData> LoadDicomSeriesAsync(
        string path,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get list of DICOM files in directory
    /// </summary>
    List<string> GetDicomFiles(string directoryPath);
}
