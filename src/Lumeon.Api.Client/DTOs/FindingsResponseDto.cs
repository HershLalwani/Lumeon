namespace Lumeon.Api.Client.DTOs;

/// <summary>
/// Collection of detected radiologic findings from Pillar-0
/// </summary>
public class FindingsResponseDto
{
    /// <summary>
    /// All detected findings (366 total)
    /// </summary>
    public List<RadiologicFindingDto> Findings { get; set; } = new();

    /// <summary>
    /// Findings above significance threshold
    /// </summary>
    public List<RadiologicFindingDto> SignificantFindings { get; set; } = new();

    /// <summary>
    /// Total number of findings evaluated by Pillar-0 (should be 366)
    /// </summary>
    public int TotalFindingsEvaluated { get; set; } = 366;
}
