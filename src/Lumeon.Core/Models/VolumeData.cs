namespace Lumeon.Core.Models;

/// <summary>
/// 3D volume data extracted from DICOM series
/// </summary>
public class VolumeData
{
    /// <summary>
    /// Width of volume (columns)
    /// </summary>
    public int Width { get; set; }

    /// <summary>
    /// Height of volume (rows)
    /// </summary>
    public int Height { get; set; }

    /// <summary>
    /// Depth of volume (number of slices)
    /// </summary>
    public int Depth { get; set; }

    /// <summary>
    /// Flattened 3D voxel data array
    /// </summary>
    public float[] VoxelData { get; set; } = Array.Empty<float>();

    /// <summary>
    /// Voxel spacing in X direction (mm)
    /// </summary>
    public float VoxelSpacingX { get; set; }

    /// <summary>
    /// Voxel spacing in Y direction (mm)
    /// </summary>
    public float VoxelSpacingY { get; set; }

    /// <summary>
    /// Voxel spacing in Z direction (mm)
    /// </summary>
    public float VoxelSpacingZ { get; set; }

    /// <summary>
    /// Window center for display
    /// </summary>
    public int WindowCenter { get; set; } = 40;

    /// <summary>
    /// Window width for display
    /// </summary>
    public int WindowWidth { get; set; } = 400;

    /// <summary>
    /// DICOM metadata
    /// </summary>
    public DicomMetadata Metadata { get; set; } = new();

    /// <summary>
    /// Get voxel value at specific coordinates
    /// </summary>
    public float GetVoxel(int x, int y, int z)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height || z < 0 || z >= Depth)
            return 0;

        int index = z * (Width * Height) + y * Width + x;
        return VoxelData[index];
    }
}
