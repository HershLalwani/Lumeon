using Lumeon.Core.Models;

namespace Lumeon.Core.Services;

/// <summary>
/// Service for rendering 3D volume data
/// </summary>
public interface IVolumeRenderer
{
    /// <summary>
    /// Color transfer function for mapping CT Hounsfield units to RGB colors.
    /// Set this before rendering to apply custom colorization.
    /// </summary>
    ColorTransferFunction? ColorTransferFunction { get; set; }

    /// <summary>
    /// Opacity transfer function for mapping CT Hounsfield units to opacity.
    /// Set this before rendering to control tissue transparency.
    /// </summary>
    OpacityTransferFunction? OpacityTransferFunction { get; set; }

    /// <summary>
    /// Render a 3D volume projection
    /// </summary>
    /// <param name="volume">Volume data to render</param>
    /// <param name="width">Output image width</param>
    /// <param name="height">Output image height</param>
    /// <param name="rotationX">Rotation around X axis in degrees</param>
    /// <param name="rotationY">Rotation around Y axis in degrees</param>
    /// <param name="zoom">Zoom factor</param>
    /// <param name="renderingMode">Rendering mode (MIP, Average, etc.)</param>
    /// <returns>Rendered image as byte array (BGRA format)</returns>
    byte[] RenderVolume(
        VolumeData volume,
        int width,
        int height,
        double rotationX,
        double rotationY,
        double zoom,
        VolumeRenderingMode renderingMode);

    /// <summary>
    /// Render a 3D volume with full transfer function control
    /// </summary>
    /// <param name="volume">Volume data to render</param>
    /// <param name="width">Output image width</param>
    /// <param name="height">Output image height</param>
    /// <param name="rotationX">Rotation around X axis in degrees</param>
    /// <param name="rotationY">Rotation around Y axis in degrees</param>
    /// <param name="zoom">Zoom factor</param>
    /// <returns>Rendered image as byte array (BGRA format)</returns>
    byte[] RenderVolumeWithTransferFunctions(
        VolumeData volume,
        int width,
        int height,
        double rotationX,
        double rotationY,
        double zoom);
}

/// <summary>
/// Volume rendering modes
/// </summary>
public enum VolumeRenderingMode
{
    /// <summary>
    /// Maximum Intensity Projection - shows brightest voxels
    /// </summary>
    MaximumIntensityProjection,
    
    /// <summary>
    /// Average Intensity Projection - averages voxels along ray
    /// </summary>
    AverageIntensityProjection,
    
    /// <summary>
    /// Minimum Intensity Projection - shows darkest voxels
    /// </summary>
    MinimumIntensityProjection,
    
    /// <summary>
    /// Ray casting with alpha blending
    /// </summary>
    RayCasting
}
