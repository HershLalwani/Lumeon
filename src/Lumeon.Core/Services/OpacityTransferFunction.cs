using System;
using System.Collections.Generic;
using System.Linq;

namespace Lumeon.Core.Services;

/// <summary>
/// Opacity (scalar opacity) transfer function for mapping scalar values to opacity.
/// Similar to VTK's vtkPiecewiseFunction used for scalar opacity mapping.
/// </summary>
public class OpacityTransferFunction
{
    private readonly SortedList<double, double> _opacityPoints = new();

    /// <summary>
    /// Add an opacity point at a specific scalar value.
    /// Opacity values are interpolated between points.
    /// </summary>
    /// <param name="value">Scalar value (e.g., CT Hounsfield units)</param>
    /// <param name="opacity">Opacity value (0.0 = transparent, 1.0 = opaque)</param>
    public void AddPoint(double value, double opacity)
    {
        _opacityPoints[value] = Math.Clamp(opacity, 0.0, 1.0);
    }

    /// <summary>
    /// Remove an opacity point at a specific scalar value
    /// </summary>
    public bool RemovePoint(double value)
    {
        return _opacityPoints.Remove(value);
    }

    /// <summary>
    /// Remove all opacity points
    /// </summary>
    public void RemoveAllPoints()
    {
        _opacityPoints.Clear();
    }

    /// <summary>
    /// Get the number of opacity points
    /// </summary>
    public int Count => _opacityPoints.Count;

    /// <summary>
    /// Get all defined points as (value, opacity) tuples
    /// </summary>
    public IEnumerable<(double Value, double Opacity)> GetPoints()
    {
        return _opacityPoints.Select(kvp => (kvp.Key, kvp.Value));
    }

    /// <summary>
    /// Get the interpolated opacity for a given scalar value
    /// </summary>
    /// <param name="value">Scalar value to map to opacity</param>
    /// <returns>Interpolated opacity (0.0 to 1.0)</returns>
    public double GetOpacity(double value)
    {
        if (_opacityPoints.Count == 0)
        {
            return 0.0;
        }

        if (_opacityPoints.Count == 1)
        {
            return _opacityPoints.Values[0];
        }

        // Handle values outside the defined range
        var minValue = _opacityPoints.Keys[0];
        var maxValue = _opacityPoints.Keys[_opacityPoints.Count - 1];

        if (value <= minValue)
        {
            return _opacityPoints.Values[0];
        }

        if (value >= maxValue)
        {
            return _opacityPoints.Values[_opacityPoints.Count - 1];
        }

        // Find the two points to interpolate between
        int lowerIndex = 0;
        for (int i = 0; i < _opacityPoints.Count - 1; i++)
        {
            if (_opacityPoints.Keys[i] <= value && _opacityPoints.Keys[i + 1] > value)
            {
                lowerIndex = i;
                break;
            }
        }

        var lowerValue = _opacityPoints.Keys[lowerIndex];
        var upperValue = _opacityPoints.Keys[lowerIndex + 1];
        var lowerOpacity = _opacityPoints.Values[lowerIndex];
        var upperOpacity = _opacityPoints.Values[lowerIndex + 1];

        // Linear interpolation
        double t = (value - lowerValue) / (upperValue - lowerValue);
        return lowerOpacity + (upperOpacity - lowerOpacity) * t;
    }

    /// <summary>
    /// Creates a default CT opacity transfer function with standard tissue visibility
    /// </summary>
    public static OpacityTransferFunction CreateDefaultCT()
    {
        var otf = new OpacityTransferFunction();
        
        // Air is transparent
        otf.AddPoint(-1000, 0.0);
        otf.AddPoint(-500, 0.0);
        
        // Soft tissue has low opacity (semi-transparent)
        otf.AddPoint(-100, 0.0);
        otf.AddPoint(0, 0.02);
        otf.AddPoint(40, 0.05);
        otf.AddPoint(80, 0.08);
        
        // Higher density tissue becomes more opaque
        otf.AddPoint(200, 0.15);
        otf.AddPoint(400, 0.3);
        
        // Bone is more opaque
        otf.AddPoint(700, 0.5);
        otf.AddPoint(1000, 0.8);
        otf.AddPoint(3000, 1.0);

        return otf;
    }

    /// <summary>
    /// Creates a bone-focused opacity transfer function (only shows bone)
    /// </summary>
    public static OpacityTransferFunction CreateBoneCT()
    {
        var otf = new OpacityTransferFunction();
        
        // Everything below bone threshold is transparent
        otf.AddPoint(-1000, 0.0);
        otf.AddPoint(200, 0.0);
        
        // Gradual opacity increase for bone
        otf.AddPoint(300, 0.1);
        otf.AddPoint(500, 0.4);
        otf.AddPoint(800, 0.7);
        otf.AddPoint(1000, 0.9);
        otf.AddPoint(3000, 1.0);

        return otf;
    }

    /// <summary>
    /// Creates a soft tissue-focused opacity transfer function
    /// </summary>
    public static OpacityTransferFunction CreateSoftTissueCT()
    {
        var otf = new OpacityTransferFunction();
        
        otf.AddPoint(-1000, 0.0);
        otf.AddPoint(-200, 0.0);
        otf.AddPoint(-50, 0.05);
        otf.AddPoint(0, 0.1);
        otf.AddPoint(40, 0.15);
        otf.AddPoint(80, 0.2);
        otf.AddPoint(150, 0.25);
        otf.AddPoint(300, 0.4);
        otf.AddPoint(1000, 0.6);

        return otf;
    }

    /// <summary>
    /// Creates a maximum intensity projection-like opacity (for MIP rendering)
    /// </summary>
    public static OpacityTransferFunction CreateMIP()
    {
        var otf = new OpacityTransferFunction();
        
        // Linear opacity based on intensity
        otf.AddPoint(-1000, 0.0);
        otf.AddPoint(0, 0.0);
        otf.AddPoint(100, 0.1);
        otf.AddPoint(500, 0.3);
        otf.AddPoint(1000, 0.6);
        otf.AddPoint(3000, 1.0);

        return otf;
    }
}
