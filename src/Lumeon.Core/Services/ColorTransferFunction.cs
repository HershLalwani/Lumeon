using System;
using System.Collections.Generic;
using System.Linq;

namespace Lumeon.Core.Services;

/// <summary>
/// Color transfer function for mapping scalar values (e.g., CT Hounsfield units) to RGB colors.
/// Similar to VTK's vtkColorTransferFunction.
/// </summary>
public class ColorTransferFunction
{
    private readonly SortedList<double, RgbColor> _colorPoints = new();

    /// <summary>
    /// Represents an RGB color with values from 0.0 to 1.0
    /// </summary>
    public readonly struct RgbColor
    {
        public double R { get; }
        public double G { get; }
        public double B { get; }

        public RgbColor(double r, double g, double b)
        {
            R = Math.Clamp(r, 0.0, 1.0);
            G = Math.Clamp(g, 0.0, 1.0);
            B = Math.Clamp(b, 0.0, 1.0);
        }

        public static RgbColor Lerp(RgbColor a, RgbColor b, double t)
        {
            return new RgbColor(
                a.R + (b.R - a.R) * t,
                a.G + (b.G - a.G) * t,
                a.B + (b.B - a.B) * t);
        }
    }

    /// <summary>
    /// Add an RGB color point at a specific scalar value.
    /// Colors are interpolated between points.
    /// </summary>
    /// <param name="value">Scalar value (e.g., CT Hounsfield units)</param>
    /// <param name="r">Red component (0.0 to 1.0)</param>
    /// <param name="g">Green component (0.0 to 1.0)</param>
    /// <param name="b">Blue component (0.0 to 1.0)</param>
    public void AddRGBPoint(double value, double r, double g, double b)
    {
        _colorPoints[value] = new RgbColor(r, g, b);
    }

    /// <summary>
    /// Remove a color point at a specific scalar value
    /// </summary>
    public bool RemovePoint(double value)
    {
        return _colorPoints.Remove(value);
    }

    /// <summary>
    /// Remove all color points
    /// </summary>
    public void RemoveAllPoints()
    {
        _colorPoints.Clear();
    }

    /// <summary>
    /// Get the number of color points
    /// </summary>
    public int Count => _colorPoints.Count;

    /// <summary>
    /// Get all defined points as (value, color) tuples
    /// </summary>
    public IEnumerable<(double Value, RgbColor Color)> GetPoints()
    {
        return _colorPoints.Select(kvp => (kvp.Key, kvp.Value));
    }

    /// <summary>
    /// Get the interpolated RGB color for a given scalar value
    /// </summary>
    /// <param name="value">Scalar value to map to color</param>
    /// <returns>Interpolated RGB color</returns>
    public RgbColor GetColor(double value)
    {
        if (_colorPoints.Count == 0)
        {
            // Default to grayscale if no points defined
            return new RgbColor(0.5, 0.5, 0.5);
        }

        if (_colorPoints.Count == 1)
        {
            return _colorPoints.Values[0];
        }

        // Handle values outside the defined range
        var minValue = _colorPoints.Keys[0];
        var maxValue = _colorPoints.Keys[_colorPoints.Count - 1];

        if (value <= minValue)
        {
            return _colorPoints.Values[0];
        }

        if (value >= maxValue)
        {
            return _colorPoints.Values[_colorPoints.Count - 1];
        }

        // Find the two points to interpolate between
        int lowerIndex = 0;
        for (int i = 0; i < _colorPoints.Count - 1; i++)
        {
            if (_colorPoints.Keys[i] <= value && _colorPoints.Keys[i + 1] > value)
            {
                lowerIndex = i;
                break;
            }
        }

        var lowerValue = _colorPoints.Keys[lowerIndex];
        var upperValue = _colorPoints.Keys[lowerIndex + 1];
        var lowerColor = _colorPoints.Values[lowerIndex];
        var upperColor = _colorPoints.Values[lowerIndex + 1];

        // Linear interpolation
        double t = (value - lowerValue) / (upperValue - lowerValue);
        return RgbColor.Lerp(lowerColor, upperColor, t);
    }

    /// <summary>
    /// Get the interpolated RGB color as byte values (0-255)
    /// </summary>
    public (byte R, byte G, byte B) GetColorBytes(double value)
    {
        var color = GetColor(value);
        return (
            (byte)(color.R * 255),
            (byte)(color.G * 255),
            (byte)(color.B * 255));
    }

    /// <summary>
    /// Creates a default CT color transfer function with standard tissue mappings
    /// </summary>
    public static ColorTransferFunction CreateDefaultCT()
    {
        var ctf = new ColorTransferFunction();
        
        // CT Hounsfield Unit to Color mapping:
        // Air: -1000 HU (black/transparent)
        ctf.AddRGBPoint(-1000, 0.0, 0.0, 0.0);
        
        // Lung tissue: -500 HU (dark blue-gray)
        ctf.AddRGBPoint(-500, 0.2, 0.2, 0.3);
        
        // Fat: -100 HU (yellowish)
        ctf.AddRGBPoint(-100, 0.7, 0.6, 0.4);
        
        // Water/Fluid: 0 HU (cyan-ish)
        ctf.AddRGBPoint(0, 0.3, 0.5, 0.6);
        
        // Soft tissue/Muscle: 40-80 HU (pinkish/red)
        ctf.AddRGBPoint(40, 0.8, 0.5, 0.5);
        ctf.AddRGBPoint(80, 0.9, 0.6, 0.5);
        
        // Blood/Contrast: 100-400 HU (red to light pink)
        ctf.AddRGBPoint(100, 0.9, 0.4, 0.4);
        ctf.AddRGBPoint(400, 1.0, 0.7, 0.7);
        
        // Trabecular bone: 700 HU (light tan)
        ctf.AddRGBPoint(700, 0.95, 0.9, 0.85);
        
        // Cortical bone: 1000+ HU (white)
        ctf.AddRGBPoint(1000, 1.0, 1.0, 1.0);
        ctf.AddRGBPoint(3000, 1.0, 1.0, 1.0);

        return ctf;
    }

    /// <summary>
    /// Creates a bone-focused CT color transfer function
    /// </summary>
    public static ColorTransferFunction CreateBoneCT()
    {
        var ctf = new ColorTransferFunction();
        
        ctf.AddRGBPoint(-1000, 0.0, 0.0, 0.0);
        ctf.AddRGBPoint(200, 0.0, 0.0, 0.0);
        ctf.AddRGBPoint(300, 0.4, 0.3, 0.2);
        ctf.AddRGBPoint(500, 0.8, 0.7, 0.6);
        ctf.AddRGBPoint(1000, 1.0, 1.0, 1.0);
        ctf.AddRGBPoint(3000, 1.0, 1.0, 1.0);

        return ctf;
    }

    /// <summary>
    /// Creates a soft tissue-focused CT color transfer function
    /// </summary>
    public static ColorTransferFunction CreateSoftTissueCT()
    {
        var ctf = new ColorTransferFunction();
        
        ctf.AddRGBPoint(-1000, 0.0, 0.0, 0.0);
        ctf.AddRGBPoint(-200, 0.1, 0.1, 0.1);
        ctf.AddRGBPoint(-50, 0.5, 0.4, 0.3);
        ctf.AddRGBPoint(0, 0.6, 0.5, 0.4);
        ctf.AddRGBPoint(40, 0.8, 0.5, 0.5);    // Soft tissue - pinkish
        ctf.AddRGBPoint(80, 0.9, 0.6, 0.5);
        ctf.AddRGBPoint(200, 0.95, 0.85, 0.8);
        ctf.AddRGBPoint(500, 1.0, 1.0, 1.0);

        return ctf;
    }

    /// <summary>
    /// Creates a lung-focused CT color transfer function
    /// </summary>
    public static ColorTransferFunction CreateLungCT()
    {
        var ctf = new ColorTransferFunction();
        
        ctf.AddRGBPoint(-1000, 0.0, 0.0, 0.0);
        ctf.AddRGBPoint(-900, 0.1, 0.1, 0.2);
        ctf.AddRGBPoint(-600, 0.3, 0.3, 0.5);   // Lung parenchyma - bluish
        ctf.AddRGBPoint(-400, 0.5, 0.5, 0.6);
        ctf.AddRGBPoint(-100, 0.6, 0.6, 0.5);
        ctf.AddRGBPoint(0, 0.7, 0.6, 0.5);
        ctf.AddRGBPoint(100, 0.9, 0.7, 0.6);
        ctf.AddRGBPoint(500, 1.0, 1.0, 1.0);

        return ctf;
    }
}
