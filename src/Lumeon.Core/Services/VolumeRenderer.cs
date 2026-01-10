using System;
using System.Numerics;
using System.Threading.Tasks;
using Lumeon.Core.Models;

namespace Lumeon.Core.Services;

/// <summary>
/// Service for rendering 3D volume data using ray casting
/// </summary>
public class VolumeRenderer : IVolumeRenderer
{
    /// <summary>
    /// Color transfer function for mapping CT Hounsfield units to RGB colors.
    /// </summary>
    public ColorTransferFunction? ColorTransferFunction { get; set; }

    /// <summary>
    /// Opacity transfer function for mapping CT Hounsfield units to opacity.
    /// </summary>
    public OpacityTransferFunction? OpacityTransferFunction { get; set; }

    public byte[] RenderVolumeWithTransferFunctions(
        VolumeData volume,
        int width,
        int height,
        double rotationX,
        double rotationY,
        double zoom)
    {
        // For the basic renderer, just use RayCasting mode which respects transfer functions
        var savedColorTF = ColorTransferFunction;
        var savedOpacityTF = OpacityTransferFunction;
        
        ColorTransferFunction ??= ColorTransferFunction.CreateDefaultCT();
        OpacityTransferFunction ??= OpacityTransferFunction.CreateDefaultCT();
        
        var result = RenderVolume(volume, width, height, rotationX, rotationY, zoom, VolumeRenderingMode.RayCasting);
        
        ColorTransferFunction = savedColorTF;
        OpacityTransferFunction = savedOpacityTF;
        
        return result;
    }

    public byte[] RenderVolume(
        VolumeData volume,
        int width,
        int height,
        double rotationX,
        double rotationY,
        double zoom,
        VolumeRenderingMode renderingMode)
    {
        var output = new byte[width * height * 4]; // BGRA format

        // Convert rotations to radians
        var rotX = (float)(rotationX * Math.PI / 180.0);
        var rotY = (float)(rotationY * Math.PI / 180.0);

        // Calculate volume center
        var centerX = volume.Width / 2.0f;
        var centerY = volume.Height / 2.0f;
        var centerZ = volume.Depth / 2.0f;

        // Calculate view distance based on zoom
        var maxDim = Math.Max(Math.Max(volume.Width * volume.VoxelSpacingX,
                                       volume.Height * volume.VoxelSpacingY),
                             volume.Depth * volume.VoxelSpacingZ);
        var viewDistance = (float)(maxDim * 2.0 / zoom);

        // Create rotation matrices
        var rotMatrixX = Matrix4x4.CreateRotationX(rotX);
        var rotMatrixY = Matrix4x4.CreateRotationY(rotY);
        var rotation = rotMatrixX * rotMatrixY;

        // Camera position (looking at center)
        var cameraPos = new Vector3(0, 0, viewDistance);
        cameraPos = Vector3.Transform(cameraPos, rotation);

        // Calculate aspect ratio
        var aspect = (float)width / height;

        // Ray cast for each pixel
        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                // Calculate normalized device coordinates (-1 to 1)
                var ndcX = (x / (float)width) * 2.0f - 1.0f;
                var ndcY = 1.0f - (y / (float)height) * 2.0f;

                // Adjust for aspect ratio
                ndcX *= aspect;

                // Create ray direction
                var rayDir = new Vector3(ndcX, ndcY, -1.0f);
                rayDir = Vector3.Normalize(rayDir);
                
                // Transform ray direction by rotation
                rayDir = Vector3.TransformNormal(rayDir, rotation);

                // Perform ray casting
                var color = CastRay(volume, cameraPos, rayDir, centerX, centerY, centerZ, renderingMode);

                // Write to output buffer (BGRA format)
                var index = (y * width + x) * 4;
                output[index] = color.B;     // Blue
                output[index + 1] = color.G; // Green
                output[index + 2] = color.R; // Red
                output[index + 3] = color.A;  // Alpha
            }
        });

        return output;
    }

    private Color CastRay(
        VolumeData volume,
        Vector3 rayOrigin,
        Vector3 rayDir,
        float centerX,
        float centerY,
        float centerZ,
        VolumeRenderingMode mode)
    {
        // Ray is already in volume space, just offset by center
        var volumeCenter = new Vector3(centerX, centerY, centerZ);
        rayOrigin += volumeCenter;

        // Calculate ray bounds
        var tMin = 0.0f;
        var tMax = CalculateRayBounds(rayOrigin, rayDir, volume);

        if (tMax <= tMin)
            return new Color(0, 0, 0, 255);

        // Sample along ray
        var stepSize = 0.5f; // Smaller step = better quality but slower
        var numSteps = (int)((tMax - tMin) / stepSize);

        switch (mode)
        {
            case VolumeRenderingMode.MaximumIntensityProjection:
                return RenderMIP(volume, rayOrigin, rayDir, tMin, tMax, stepSize, numSteps);
            
            case VolumeRenderingMode.AverageIntensityProjection:
                return RenderAverage(volume, rayOrigin, rayDir, tMin, tMax, stepSize, numSteps);
            
            case VolumeRenderingMode.MinimumIntensityProjection:
                return RenderMinIP(volume, rayOrigin, rayDir, tMin, tMax, stepSize, numSteps);
            
            case VolumeRenderingMode.RayCasting:
                return RenderRayCasting(volume, rayOrigin, rayDir, tMin, tMax, stepSize, numSteps);
            
            default:
                return RenderMIP(volume, rayOrigin, rayDir, tMin, tMax, stepSize, numSteps);
        }
    }

    private float CalculateRayBounds(Vector3 origin, Vector3 dir, VolumeData volume)
    {
        // Calculate intersection with volume bounding box
        var min = new Vector3(0, 0, 0);
        var max = new Vector3(volume.Width, volume.Height, volume.Depth);

        var invDir = new Vector3(
            dir.X != 0 ? 1.0f / dir.X : float.MaxValue,
            dir.Y != 0 ? 1.0f / dir.Y : float.MaxValue,
            dir.Z != 0 ? 1.0f / dir.Z : float.MaxValue);

        var t1 = (min - origin) * invDir;
        var t2 = (max - origin) * invDir;

        var tMin = Math.Max(Math.Max(Math.Min(t1.X, t2.X), Math.Min(t1.Y, t2.Y)), Math.Min(t1.Z, t2.Z));
        var tMax = Math.Min(Math.Min(Math.Max(t1.X, t2.X), Math.Max(t1.Y, t2.Y)), Math.Max(t1.Z, t2.Z));

        if (tMax < 0 || tMin > tMax)
            return 0;

        return tMax;
    }

    private Color RenderMIP(VolumeData volume, Vector3 origin, Vector3 dir, float tMin, float tMax, float stepSize, int numSteps)
    {
        float maxIntensity = float.MinValue;
        float t = tMin;

        for (int i = 0; i < numSteps && t < tMax; i++)
        {
            var pos = origin + dir * t;
            var x = (int)pos.X;
            var y = (int)pos.Y;
            var z = (int)pos.Z;

            if (x >= 0 && x < volume.Width &&
                y >= 0 && y < volume.Height &&
                z >= 0 && z < volume.Depth)
            {
                var intensity = volume.GetVoxel(x, y, z);
                if (intensity > maxIntensity)
                {
                    maxIntensity = intensity;
                }
            }

            t += stepSize;
        }

        // Convert to grayscale
        var normalized = NormalizeIntensity(maxIntensity, volume);
        var gray = (byte)(normalized * 255);
        return new Color(gray, gray, gray, 255);
    }

    private Color RenderAverage(VolumeData volume, Vector3 origin, Vector3 dir, float tMin, float tMax, float stepSize, int numSteps)
    {
        float sum = 0;
        int count = 0;
        float t = tMin;

        for (int i = 0; i < numSteps && t < tMax; i++)
        {
            var pos = origin + dir * t;
            var x = (int)pos.X;
            var y = (int)pos.Y;
            var z = (int)pos.Z;

            if (x >= 0 && x < volume.Width &&
                y >= 0 && y < volume.Height &&
                z >= 0 && z < volume.Depth)
            {
                sum += volume.GetVoxel(x, y, z);
                count++;
            }

            t += stepSize;
        }

        if (count == 0)
            return new Color(0, 0, 0, 255);

        var avg = sum / count;
        var normalized = NormalizeIntensity(avg, volume);
        var gray = (byte)(normalized * 255);
        return new Color(gray, gray, gray, 255);
    }

    private Color RenderMinIP(VolumeData volume, Vector3 origin, Vector3 dir, float tMin, float tMax, float stepSize, int numSteps)
    {
        float minIntensity = float.MaxValue;
        float t = tMin;

        for (int i = 0; i < numSteps && t < tMax; i++)
        {
            var pos = origin + dir * t;
            var x = (int)pos.X;
            var y = (int)pos.Y;
            var z = (int)pos.Z;

            if (x >= 0 && x < volume.Width &&
                y >= 0 && y < volume.Height &&
                z >= 0 && z < volume.Depth)
            {
                var intensity = volume.GetVoxel(x, y, z);
                if (intensity < minIntensity)
                {
                    minIntensity = intensity;
                }
            }

            t += stepSize;
        }

        var normalized = NormalizeIntensity(minIntensity, volume);
        var gray = (byte)(normalized * 255);
        return new Color(gray, gray, gray, 255);
    }

    private Color RenderRayCasting(VolumeData volume, Vector3 origin, Vector3 dir, float tMin, float tMax, float stepSize, int numSteps)
    {
        float accR = 0, accG = 0, accB = 0;
        float accumulatedAlpha = 0;
        float t = tMin;

        // Use transfer functions if available
        var colorTF = ColorTransferFunction;
        var opacityTF = OpacityTransferFunction;

        for (int i = 0; i < numSteps && t < tMax && accumulatedAlpha < 0.99f; i++)
        {
            var pos = origin + dir * t;
            var x = (int)pos.X;
            var y = (int)pos.Y;
            var z = (int)pos.Z;

            if (x >= 0 && x < volume.Width &&
                y >= 0 && y < volume.Height &&
                z >= 0 && z < volume.Depth)
            {
                var intensity = volume.GetVoxel(x, y, z);
                
                float r, g, b, opacity;
                
                if (colorTF != null && opacityTF != null)
                {
                    // Use configured transfer functions
                    var color = colorTF.GetColor(intensity);
                    r = (float)color.R;
                    g = (float)color.G;
                    b = (float)color.B;
                    opacity = (float)opacityTF.GetOpacity(intensity);
                }
                else
                {
                    // Fallback to simple grayscale
                    var normalized = NormalizeIntensity(intensity, volume);
                    r = g = b = normalized;
                    opacity = Math.Clamp(normalized * 0.1f, 0, 1);
                }
                
                // Front-to-back compositing
                float oneMinusAlpha = 1 - accumulatedAlpha;
                accR += r * opacity * oneMinusAlpha;
                accG += g * opacity * oneMinusAlpha;
                accB += b * opacity * oneMinusAlpha;
                accumulatedAlpha += opacity * oneMinusAlpha;
            }

            t += stepSize;
        }

        var finalR = (byte)(Math.Clamp(accR, 0, 1) * 255);
        var finalG = (byte)(Math.Clamp(accG, 0, 1) * 255);
        var finalB = (byte)(Math.Clamp(accB, 0, 1) * 255);
        var alpha = (byte)(Math.Clamp(accumulatedAlpha, 0, 1) * 255);
        return new Color(finalR, finalG, finalB, alpha);
    }

    private float NormalizeIntensity(float intensity, VolumeData volume)
    {
        // Apply window/level
        var min = volume.WindowCenter - volume.WindowWidth / 2.0f;
        var max = volume.WindowCenter + volume.WindowWidth / 2.0f;

        if (intensity <= min) return 0.0f;
        if (intensity >= max) return 1.0f;

        return (intensity - min) / (max - min);
    }

    private struct Color
    {
        public byte R, G, B, A;

        public Color(byte r, byte g, byte b, byte a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }
    }
}
