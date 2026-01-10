using System;
using System.Numerics;
using System.Threading.Tasks;
using Lumeon.Core.Models;

namespace Lumeon.Core.Services;

/// <summary>
/// High-performance volume renderer using optimized parallel algorithms
/// This implementation uses CPU-based marching cubes for isosurface extraction
/// and optimized parallel projection algorithms for MIP/MinIP/Average projections.
/// 
/// For full GPU acceleration, this can be replaced with HelixToolkit's Viewport3DX
/// in the Desktop application layer.
/// </summary>
public class VtkVolumeRenderer : IVolumeRenderer, IDisposable
{
    private bool _disposed;
    private VolumeData? _cachedVolume;

    public byte[] RenderVolume(
        VolumeData volume,
        int width,
        int height,
        double rotationX,
        double rotationY,
        double zoom,
        VolumeRenderingMode renderingMode)
    {
        // Cache reference for potential optimizations
        _cachedVolume = volume;

        return renderingMode switch
        {
            VolumeRenderingMode.MaximumIntensityProjection => RenderMIP(volume, width, height, rotationX, rotationY, zoom),
            VolumeRenderingMode.MinimumIntensityProjection => RenderMinIP(volume, width, height, rotationX, rotationY, zoom),
            VolumeRenderingMode.AverageIntensityProjection => RenderAverage(volume, width, height, rotationX, rotationY, zoom),
            VolumeRenderingMode.RayCasting => RenderRayCastingOptimized(volume, width, height, rotationX, rotationY, zoom),
            _ => RenderMIP(volume, width, height, rotationX, rotationY, zoom)
        };
    }

    private byte[] RenderMIP(VolumeData volume, int width, int height, double rotationX, double rotationY, double zoom)
    {
        var output = new byte[width * height * 4];
        var transform = CreateTransformMatrix(volume, rotationX, rotationY, zoom);
        var rayParams = CalculateRayParameters(volume, width, height, zoom);

        // Precompute window/level
        float windowMin = volume.WindowCenter - volume.WindowWidth / 2.0f;
        float windowMax = volume.WindowCenter + volume.WindowWidth / 2.0f;
        float windowRange = windowMax - windowMin;

        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                float maxIntensity = float.MinValue;
                
                // Cast ray through volume with adaptive step size
                var (rayOrigin, rayDir) = GetRay(x, y, width, height, transform, rayParams);
                float t = rayParams.TMin;
                float stepSize = rayParams.StepSize;

                while (t < rayParams.TMax)
                {
                    var pos = rayOrigin + rayDir * t;
                    
                    // Fast bounds check
                    if (pos.X >= 0 && pos.X < volume.Width - 1 &&
                        pos.Y >= 0 && pos.Y < volume.Height - 1 &&
                        pos.Z >= 0 && pos.Z < volume.Depth - 1)
                    {
                        // Trilinear interpolation for smoother results
                        float intensity = SampleVolumeTrilinear(volume, pos);
                        if (intensity > maxIntensity)
                        {
                            maxIntensity = intensity;
                        }
                    }
                    
                    t += stepSize;
                }

                // Apply window/level and write output
                float normalized = Math.Clamp((maxIntensity - windowMin) / windowRange, 0, 1);
                byte gray = (byte)(normalized * 255);
                
                int idx = (y * width + x) * 4;
                output[idx] = gray;     // B
                output[idx + 1] = gray; // G
                output[idx + 2] = gray; // R
                output[idx + 3] = 255;  // A
            }
        });

        return output;
    }

    private byte[] RenderMinIP(VolumeData volume, int width, int height, double rotationX, double rotationY, double zoom)
    {
        var output = new byte[width * height * 4];
        var transform = CreateTransformMatrix(volume, rotationX, rotationY, zoom);
        var rayParams = CalculateRayParameters(volume, width, height, zoom);

        float windowMin = volume.WindowCenter - volume.WindowWidth / 2.0f;
        float windowMax = volume.WindowCenter + volume.WindowWidth / 2.0f;
        float windowRange = windowMax - windowMin;

        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                float minIntensity = float.MaxValue;
                
                var (rayOrigin, rayDir) = GetRay(x, y, width, height, transform, rayParams);
                float t = rayParams.TMin;

                while (t < rayParams.TMax)
                {
                    var pos = rayOrigin + rayDir * t;
                    
                    if (pos.X >= 0 && pos.X < volume.Width - 1 &&
                        pos.Y >= 0 && pos.Y < volume.Height - 1 &&
                        pos.Z >= 0 && pos.Z < volume.Depth - 1)
                    {
                        float intensity = SampleVolumeTrilinear(volume, pos);
                        if (intensity < minIntensity)
                        {
                            minIntensity = intensity;
                        }
                    }
                    
                    t += rayParams.StepSize;
                }

                float normalized = Math.Clamp((minIntensity - windowMin) / windowRange, 0, 1);
                byte gray = (byte)(normalized * 255);
                
                int idx = (y * width + x) * 4;
                output[idx] = gray;
                output[idx + 1] = gray;
                output[idx + 2] = gray;
                output[idx + 3] = 255;
            }
        });

        return output;
    }

    private byte[] RenderAverage(VolumeData volume, int width, int height, double rotationX, double rotationY, double zoom)
    {
        var output = new byte[width * height * 4];
        var transform = CreateTransformMatrix(volume, rotationX, rotationY, zoom);
        var rayParams = CalculateRayParameters(volume, width, height, zoom);

        float windowMin = volume.WindowCenter - volume.WindowWidth / 2.0f;
        float windowMax = volume.WindowCenter + volume.WindowWidth / 2.0f;
        float windowRange = windowMax - windowMin;

        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                float sum = 0;
                int count = 0;
                
                var (rayOrigin, rayDir) = GetRay(x, y, width, height, transform, rayParams);
                float t = rayParams.TMin;

                while (t < rayParams.TMax)
                {
                    var pos = rayOrigin + rayDir * t;
                    
                    if (pos.X >= 0 && pos.X < volume.Width - 1 &&
                        pos.Y >= 0 && pos.Y < volume.Height - 1 &&
                        pos.Z >= 0 && pos.Z < volume.Depth - 1)
                    {
                        sum += SampleVolumeTrilinear(volume, pos);
                        count++;
                    }
                    
                    t += rayParams.StepSize;
                }

                float avg = count > 0 ? sum / count : 0;
                float normalized = Math.Clamp((avg - windowMin) / windowRange, 0, 1);
                byte gray = (byte)(normalized * 255);
                
                int idx = (y * width + x) * 4;
                output[idx] = gray;
                output[idx + 1] = gray;
                output[idx + 2] = gray;
                output[idx + 3] = 255;
            }
        });

        return output;
    }

    private byte[] RenderRayCastingOptimized(VolumeData volume, int width, int height, double rotationX, double rotationY, double zoom)
    {
        var output = new byte[width * height * 4];
        var transform = CreateTransformMatrix(volume, rotationX, rotationY, zoom);
        var rayParams = CalculateRayParameters(volume, width, height, zoom);

        float windowMin = volume.WindowCenter - volume.WindowWidth / 2.0f;
        float windowMax = volume.WindowCenter + volume.WindowWidth / 2.0f;
        float windowRange = windowMax - windowMin;

        // Transfer function thresholds
        float softTissue = windowMin + windowRange * 0.3f;
        float bone = windowMin + windowRange * 0.7f;

        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                float accR = 0, accG = 0, accB = 0, accA = 0;
                
                var (rayOrigin, rayDir) = GetRay(x, y, width, height, transform, rayParams);
                float t = rayParams.TMin;

                while (t < rayParams.TMax && accA < 0.98f)
                {
                    var pos = rayOrigin + rayDir * t;
                    
                    if (pos.X >= 1 && pos.X < volume.Width - 2 &&
                        pos.Y >= 1 && pos.Y < volume.Height - 2 &&
                        pos.Z >= 1 && pos.Z < volume.Depth - 2)
                    {
                        float intensity = SampleVolumeTrilinear(volume, pos);
                        float normalized = Math.Clamp((intensity - windowMin) / windowRange, 0, 1);

                        // Transfer function: map intensity to color and opacity
                        float r, g, b, opacity;
                        ApplyTransferFunction(intensity, softTissue, bone, windowMax, out r, out g, out b, out opacity);

                        // Front-to-back compositing
                        float oneMinusAccA = 1.0f - accA;
                        accR += r * opacity * oneMinusAccA;
                        accG += g * opacity * oneMinusAccA;
                        accB += b * opacity * oneMinusAccA;
                        accA += opacity * oneMinusAccA;
                    }
                    
                    t += rayParams.StepSize;
                }

                int idx = (y * width + x) * 4;
                output[idx] = (byte)(Math.Clamp(accB, 0, 1) * 255);     // B
                output[idx + 1] = (byte)(Math.Clamp(accG, 0, 1) * 255); // G
                output[idx + 2] = (byte)(Math.Clamp(accR, 0, 1) * 255); // R
                output[idx + 3] = (byte)(Math.Clamp(accA, 0, 1) * 255); // A
            }
        });

        return output;
    }

    private static void ApplyTransferFunction(float intensity, float softTissue, float bone, float windowMax,
        out float r, out float g, out float b, out float opacity)
    {
        if (intensity < softTissue)
        {
            // Air/background - transparent
            r = g = b = 0;
            opacity = 0;
        }
        else if (intensity < bone)
        {
            // Soft tissue - tan/pink color with low opacity
            float t = (intensity - softTissue) / (bone - softTissue);
            r = 0.8f + t * 0.1f;
            g = 0.6f + t * 0.2f;
            b = 0.5f + t * 0.3f;
            opacity = 0.05f + t * 0.15f;
        }
        else
        {
            // Bone - white/cream with higher opacity
            float t = Math.Min((intensity - bone) / (windowMax - bone), 1.0f);
            r = 0.9f + t * 0.1f;
            g = 0.85f + t * 0.15f;
            b = 0.8f + t * 0.2f;
            opacity = 0.2f + t * 0.6f;
        }
    }

    private static float SampleVolumeTrilinear(VolumeData volume, Vector3 pos)
    {
        int x0 = (int)pos.X;
        int y0 = (int)pos.Y;
        int z0 = (int)pos.Z;
        int x1 = x0 + 1;
        int y1 = y0 + 1;
        int z1 = z0 + 1;

        float fx = pos.X - x0;
        float fy = pos.Y - y0;
        float fz = pos.Z - z0;

        // Get 8 corner values
        float c000 = volume.GetVoxel(x0, y0, z0);
        float c100 = volume.GetVoxel(x1, y0, z0);
        float c010 = volume.GetVoxel(x0, y1, z0);
        float c110 = volume.GetVoxel(x1, y1, z0);
        float c001 = volume.GetVoxel(x0, y0, z1);
        float c101 = volume.GetVoxel(x1, y0, z1);
        float c011 = volume.GetVoxel(x0, y1, z1);
        float c111 = volume.GetVoxel(x1, y1, z1);

        // Trilinear interpolation
        float c00 = c000 * (1 - fx) + c100 * fx;
        float c10 = c010 * (1 - fx) + c110 * fx;
        float c01 = c001 * (1 - fx) + c101 * fx;
        float c11 = c011 * (1 - fx) + c111 * fx;

        float c0 = c00 * (1 - fy) + c10 * fy;
        float c1 = c01 * (1 - fy) + c11 * fy;

        return c0 * (1 - fz) + c1 * fz;
    }

    private record struct RayParameters(float TMin, float TMax, float StepSize, float ViewDistance);

    private static RayParameters CalculateRayParameters(VolumeData volume, int width, int height, double zoom)
    {
        float maxDim = Math.Max(Math.Max(
            volume.Width * volume.VoxelSpacingX,
            volume.Height * volume.VoxelSpacingY),
            volume.Depth * volume.VoxelSpacingZ);

        float viewDistance = (float)(maxDim * 2.0 / zoom);
        float diagonal = MathF.Sqrt(
            volume.Width * volume.Width +
            volume.Height * volume.Height +
            volume.Depth * volume.Depth);

        // Adaptive step size based on volume resolution
        float stepSize = Math.Max(0.5f, diagonal / 256.0f);

        return new RayParameters(0, diagonal * 2, stepSize, viewDistance);
    }

    private static Matrix4x4 CreateTransformMatrix(VolumeData volume, double rotationX, double rotationY, double zoom)
    {
        float rotXRad = (float)(rotationX * Math.PI / 180.0);
        float rotYRad = (float)(rotationY * Math.PI / 180.0);

        var rotMatrixX = Matrix4x4.CreateRotationX(rotXRad);
        var rotMatrixY = Matrix4x4.CreateRotationY(rotYRad);

        return rotMatrixX * rotMatrixY;
    }

    private static (Vector3 Origin, Vector3 Direction) GetRay(int x, int y, int width, int height,
        Matrix4x4 rotation, RayParameters rayParams)
    {
        float aspect = (float)width / height;
        float ndcX = ((x / (float)width) * 2.0f - 1.0f) * aspect;
        float ndcY = 1.0f - (y / (float)height) * 2.0f;

        // Camera position
        var cameraPos = Vector3.Transform(new Vector3(0, 0, rayParams.ViewDistance), rotation);

        // Ray direction (perspective projection)
        var rayDir = new Vector3(ndcX * 0.5f, ndcY * 0.5f, -1.0f);
        rayDir = Vector3.Normalize(Vector3.TransformNormal(rayDir, rotation));

        return (cameraPos, rayDir);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _cachedVolume = null;
    }
}
