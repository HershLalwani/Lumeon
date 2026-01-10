using System;
using System.Numerics;
using System.Threading.Tasks;
using Lumeon.Core.Models;

namespace Lumeon.Core.Services;

/// <summary>
/// Service for generating oblique MPR (Multi-Planar Reconstruction) slices.
/// Supports arbitrary orientation reslicing with crosshair cursor control,
/// similar to VTK's vtkResliceCursorLineRepresentation.
/// </summary>
public class ObliqueResliceService
{
    private readonly ResliceCursor _cursor;
    private ColorTransferFunction? _colorTransferFunction;
    
    /// <summary>
    /// The reslice cursor defining crosshair position and orientation
    /// </summary>
    public ResliceCursor Cursor => _cursor;

    /// <summary>
    /// Color transfer function for mapping intensity values to colors
    /// </summary>
    public ColorTransferFunction? ColorTransferFunction
    {
        get => _colorTransferFunction;
        set => _colorTransferFunction = value;
    }

    /// <summary>
    /// Whether to draw the crosshair lines on the resliced images
    /// </summary>
    public bool ShowCrosshair { get; set; } = true;

    /// <summary>
    /// Color of the crosshair lines (BGRA format)
    /// </summary>
    public (byte B, byte G, byte R, byte A) CrosshairColor { get; set; } = (0, 255, 255, 255); // Yellow

    /// <summary>
    /// Width of crosshair lines in pixels
    /// </summary>
    public int CrosshairLineWidth { get; set; } = 1;

    public ObliqueResliceService()
    {
        _cursor = new ResliceCursor();
    }

    /// <summary>
    /// Initialize the reslice service with volume data
    /// </summary>
    public void Initialize(VolumeData volume)
    {
        _cursor.Initialize(
            volume.Width, volume.Height, volume.Depth,
            volume.VoxelSpacingX, volume.VoxelSpacingY, volume.VoxelSpacingZ);
    }

    /// <summary>
    /// Generate an oblique reslice image for the specified view
    /// </summary>
    /// <param name="volume">Source volume data</param>
    /// <param name="view">The view type (Axial, Sagittal, Coronal)</param>
    /// <param name="outputWidth">Output image width in pixels</param>
    /// <param name="outputHeight">Output image height in pixels</param>
    /// <param name="zoom">Zoom factor (1.0 = fit to view)</param>
    /// <returns>Resliced image as BGRA byte array</returns>
    public byte[] Reslice(VolumeData volume, ResliceView view, int outputWidth, int outputHeight, float zoom = 1.0f)
    {
        var output = new byte[outputWidth * outputHeight * 4];
        
        // Get the reslice transformation matrix
        var resliceMatrix = _cursor.GetResliceMatrix(view);
        
        // Calculate the field of view based on volume size and zoom
        float fovX, fovY;
        CalculateFieldOfView(volume, view, out fovX, out fovY);
        fovX /= zoom;
        fovY /= zoom;

        // Precompute window/level
        float windowMin = volume.WindowCenter - volume.WindowWidth / 2.0f;
        float windowMax = volume.WindowCenter + volume.WindowWidth / 2.0f;
        float windowRange = windowMax - windowMin;

        // Get the view axes from the cursor
        GetViewAxes(view, out var rightAxis, out var upAxis, out var normalAxis);

        // Center point of the reslice plane
        var center = _cursor.Center;

        // Parallel reslicing for performance
        Parallel.For(0, outputHeight, y =>
        {
            for (int x = 0; x < outputWidth; x++)
            {
                // Calculate the 3D position for this pixel
                float u = (x / (float)outputWidth - 0.5f) * fovX;
                float v = (0.5f - y / (float)outputHeight) * fovY;

                // Transform to volume coordinates
                Vector3 samplePos = center + rightAxis * u + upAxis * v;

                // Sample the volume with trilinear interpolation
                float intensity = SampleVolumeTrilinear(volume, samplePos);

                // Apply window/level
                float normalized = Math.Clamp((intensity - windowMin) / windowRange, 0, 1);

                // Apply color transfer function if available
                byte r, g, b;
                if (_colorTransferFunction != null)
                {
                    var color = _colorTransferFunction.GetColorBytes(intensity);
                    r = color.R;
                    g = color.G;
                    b = color.B;
                }
                else
                {
                    // Grayscale
                    byte gray = (byte)(normalized * 255);
                    r = g = b = gray;
                }

                // Write to output (BGRA format)
                int idx = (y * outputWidth + x) * 4;
                output[idx] = b;
                output[idx + 1] = g;
                output[idx + 2] = r;
                output[idx + 3] = 255;
            }
        });

        // Draw crosshair if enabled
        if (ShowCrosshair)
        {
            DrawCrosshair(output, outputWidth, outputHeight, fovX, fovY, view);
        }

        return output;
    }

    /// <summary>
    /// Generate a thick-slab reslice (MIP, Average, or MinIP through a slab)
    /// </summary>
    public byte[] ResliceThickSlab(VolumeData volume, ResliceView view, 
        int outputWidth, int outputHeight, float slabThicknessMm, 
        ThickSlabMode mode = ThickSlabMode.MIP, float zoom = 1.0f)
    {
        var output = new byte[outputWidth * outputHeight * 4];
        
        float fovX, fovY;
        CalculateFieldOfView(volume, view, out fovX, out fovY);
        fovX /= zoom;
        fovY /= zoom;

        float windowMin = volume.WindowCenter - volume.WindowWidth / 2.0f;
        float windowMax = volume.WindowCenter + volume.WindowWidth / 2.0f;
        float windowRange = windowMax - windowMin;

        GetViewAxes(view, out var rightAxis, out var upAxis, out var normalAxis);

        var center = _cursor.Center;
        
        // Calculate number of slices through the slab
        float avgSpacing = (volume.VoxelSpacingX + volume.VoxelSpacingY + volume.VoxelSpacingZ) / 3f;
        int numSlices = Math.Max(1, (int)(slabThicknessMm / avgSpacing));
        float slabOffset = slabThicknessMm / 2f;

        Parallel.For(0, outputHeight, y =>
        {
            for (int x = 0; x < outputWidth; x++)
            {
                float u = (x / (float)outputWidth - 0.5f) * fovX;
                float v = (0.5f - y / (float)outputHeight) * fovY;

                Vector3 baseSamplePos = center + rightAxis * u + upAxis * v;

                // Sample through the slab
                float resultIntensity;
                switch (mode)
                {
                    case ThickSlabMode.MIP:
                        resultIntensity = SampleSlabMIP(volume, baseSamplePos, normalAxis, slabOffset, numSlices);
                        break;
                    case ThickSlabMode.MinIP:
                        resultIntensity = SampleSlabMinIP(volume, baseSamplePos, normalAxis, slabOffset, numSlices);
                        break;
                    case ThickSlabMode.Average:
                    default:
                        resultIntensity = SampleSlabAverage(volume, baseSamplePos, normalAxis, slabOffset, numSlices);
                        break;
                }

                float normalized = Math.Clamp((resultIntensity - windowMin) / windowRange, 0, 1);

                byte r, g, b;
                if (_colorTransferFunction != null)
                {
                    var color = _colorTransferFunction.GetColorBytes(resultIntensity);
                    r = color.R;
                    g = color.G;
                    b = color.B;
                }
                else
                {
                    byte gray = (byte)(normalized * 255);
                    r = g = b = gray;
                }

                int idx = (y * outputWidth + x) * 4;
                output[idx] = b;
                output[idx + 1] = g;
                output[idx + 2] = r;
                output[idx + 3] = 255;
            }
        });

        if (ShowCrosshair)
        {
            DrawCrosshair(output, outputWidth, outputHeight, fovX, fovY, view);
        }

        return output;
    }

    /// <summary>
    /// Handle mouse interaction - move cursor center when clicking on a view
    /// </summary>
    /// <param name="volume">The volume data</param>
    /// <param name="view">The view being clicked</param>
    /// <param name="pixelX">X pixel coordinate in the view</param>
    /// <param name="pixelY">Y pixel coordinate in the view</param>
    /// <param name="viewWidth">Total view width</param>
    /// <param name="viewHeight">Total view height</param>
    /// <param name="zoom">Current zoom level</param>
    public void OnViewClick(VolumeData volume, ResliceView view, 
        int pixelX, int pixelY, int viewWidth, int viewHeight, float zoom = 1.0f)
    {
        float fovX, fovY;
        CalculateFieldOfView(volume, view, out fovX, out fovY);
        fovX /= zoom;
        fovY /= zoom;

        GetViewAxes(view, out var rightAxis, out var upAxis, out var normalAxis);

        // Convert pixel to view coordinates
        float u = (pixelX / (float)viewWidth - 0.5f) * fovX;
        float v = (0.5f - pixelY / (float)viewHeight) * fovY;

        // Calculate new center position
        var currentCenter = _cursor.Center;
        var clickOffset = rightAxis * u + upAxis * v;
        
        // Update the center - only move in the plane of the clicked view
        var newCenter = currentCenter + clickOffset;
        _cursor.SetCenter(newCenter);
    }

    /// <summary>
    /// Handle rotation interaction for oblique views
    /// </summary>
    /// <param name="axis">Which cursor axis to rotate around</param>
    /// <param name="angleDegrees">Rotation angle in degrees</param>
    public void OnRotate(ResliceAxis axis, float angleDegrees)
    {
        _cursor.Rotate(axis, angleDegrees);
    }

    /// <summary>
    /// Reset to standard orthogonal orientation
    /// </summary>
    public void ResetOrientation()
    {
        _cursor.ResetOrientation();
    }

    private void GetViewAxes(ResliceView view, out Vector3 right, out Vector3 up, out Vector3 normal)
    {
        switch (view)
        {
            case ResliceView.Axial:
                right = _cursor.XAxis;
                up = _cursor.YAxis;
                normal = _cursor.ZAxis;
                break;
            case ResliceView.Sagittal:
                right = _cursor.YAxis;
                up = _cursor.ZAxis;
                normal = _cursor.XAxis;
                break;
            case ResliceView.Coronal:
                right = _cursor.XAxis;
                up = _cursor.ZAxis;
                normal = _cursor.YAxis;
                break;
            default:
                right = _cursor.XAxis;
                up = _cursor.YAxis;
                normal = _cursor.ZAxis;
                break;
        }
    }

    private void CalculateFieldOfView(VolumeData volume, ResliceView view, out float fovX, out float fovY)
    {
        // Calculate FOV in mm based on view orientation
        switch (view)
        {
            case ResliceView.Axial:
                fovX = volume.Width * volume.VoxelSpacingX;
                fovY = volume.Height * volume.VoxelSpacingY;
                break;
            case ResliceView.Sagittal:
                fovX = volume.Height * volume.VoxelSpacingY;
                fovY = volume.Depth * volume.VoxelSpacingZ;
                break;
            case ResliceView.Coronal:
                fovX = volume.Width * volume.VoxelSpacingX;
                fovY = volume.Depth * volume.VoxelSpacingZ;
                break;
            default:
                fovX = fovY = 256f;
                break;
        }
    }

    private static float SampleVolumeTrilinear(VolumeData volume, Vector3 pos)
    {
        // Bounds check
        if (pos.X < 0 || pos.X >= volume.Width - 1 ||
            pos.Y < 0 || pos.Y >= volume.Height - 1 ||
            pos.Z < 0 || pos.Z >= volume.Depth - 1)
        {
            return volume.WindowCenter - volume.WindowWidth; // Return minimum
        }

        int x0 = (int)pos.X;
        int y0 = (int)pos.Y;
        int z0 = (int)pos.Z;

        float fx = pos.X - x0;
        float fy = pos.Y - y0;
        float fz = pos.Z - z0;

        // Get 8 corner values
        float c000 = volume.GetVoxel(x0, y0, z0);
        float c100 = volume.GetVoxel(x0 + 1, y0, z0);
        float c010 = volume.GetVoxel(x0, y0 + 1, z0);
        float c110 = volume.GetVoxel(x0 + 1, y0 + 1, z0);
        float c001 = volume.GetVoxel(x0, y0, z0 + 1);
        float c101 = volume.GetVoxel(x0 + 1, y0, z0 + 1);
        float c011 = volume.GetVoxel(x0, y0 + 1, z0 + 1);
        float c111 = volume.GetVoxel(x0 + 1, y0 + 1, z0 + 1);

        // Trilinear interpolation
        float c00 = c000 * (1 - fx) + c100 * fx;
        float c10 = c010 * (1 - fx) + c110 * fx;
        float c01 = c001 * (1 - fx) + c101 * fx;
        float c11 = c011 * (1 - fx) + c111 * fx;

        float c0 = c00 * (1 - fy) + c10 * fy;
        float c1 = c01 * (1 - fy) + c11 * fy;

        return c0 * (1 - fz) + c1 * fz;
    }

    private static float SampleSlabMIP(VolumeData volume, Vector3 center, Vector3 normal, float slabOffset, int numSlices)
    {
        float maxIntensity = float.MinValue;
        float step = (slabOffset * 2) / numSlices;

        for (int i = 0; i < numSlices; i++)
        {
            float offset = -slabOffset + step * i;
            var pos = center + normal * offset;
            float intensity = SampleVolumeTrilinear(volume, pos);
            if (intensity > maxIntensity) maxIntensity = intensity;
        }

        return maxIntensity;
    }

    private static float SampleSlabMinIP(VolumeData volume, Vector3 center, Vector3 normal, float slabOffset, int numSlices)
    {
        float minIntensity = float.MaxValue;
        float step = (slabOffset * 2) / numSlices;

        for (int i = 0; i < numSlices; i++)
        {
            float offset = -slabOffset + step * i;
            var pos = center + normal * offset;
            float intensity = SampleVolumeTrilinear(volume, pos);
            if (intensity < minIntensity) minIntensity = intensity;
        }

        return minIntensity;
    }

    private static float SampleSlabAverage(VolumeData volume, Vector3 center, Vector3 normal, float slabOffset, int numSlices)
    {
        float sum = 0;
        float step = (slabOffset * 2) / numSlices;

        for (int i = 0; i < numSlices; i++)
        {
            float offset = -slabOffset + step * i;
            var pos = center + normal * offset;
            sum += SampleVolumeTrilinear(volume, pos);
        }

        return sum / numSlices;
    }

    private void DrawCrosshair(byte[] output, int width, int height, float fovX, float fovY, ResliceView view)
    {
        // Calculate crosshair center in pixel coordinates
        // The crosshair is always at the center of the view
        int centerX = width / 2;
        int centerY = height / 2;

        // Draw horizontal line
        DrawLine(output, width, height, 0, centerY, width - 1, centerY);

        // Draw vertical line
        DrawLine(output, width, height, centerX, 0, centerX, height - 1);
    }

    private void DrawLine(byte[] output, int width, int height, int x0, int y0, int x1, int y1)
    {
        // Bresenham's line algorithm
        int dx = Math.Abs(x1 - x0);
        int dy = Math.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int err = dx - dy;

        while (true)
        {
            // Draw pixel with crosshair color
            if (x0 >= 0 && x0 < width && y0 >= 0 && y0 < height)
            {
                int idx = (y0 * width + x0) * 4;
                output[idx] = CrosshairColor.B;
                output[idx + 1] = CrosshairColor.G;
                output[idx + 2] = CrosshairColor.R;
                output[idx + 3] = CrosshairColor.A;
            }

            if (x0 == x1 && y0 == y1) break;

            int e2 = 2 * err;
            if (e2 > -dy)
            {
                err -= dy;
                x0 += sx;
            }
            if (e2 < dx)
            {
                err += dx;
                y0 += sy;
            }
        }
    }
}

/// <summary>
/// Mode for thick-slab MPR rendering
/// </summary>
public enum ThickSlabMode
{
    /// <summary>Maximum Intensity Projection through the slab</summary>
    MIP,
    /// <summary>Minimum Intensity Projection through the slab</summary>
    MinIP,
    /// <summary>Average intensity through the slab</summary>
    Average
}
