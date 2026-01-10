using System;
using System.Numerics;

namespace Lumeon.Core.Services;

/// <summary>
/// Represents a reslice cursor for oblique MPR views.
/// Similar to VTK's vtkResliceCursor, this defines a 3D crosshair position
/// and the orientation of three perpendicular planes (Axial, Sagittal, Coronal)
/// that can be rotated for oblique reslicing.
/// </summary>
public class ResliceCursor
{
    /// <summary>
    /// The center point of the crosshair in volume coordinates (voxels)
    /// </summary>
    public Vector3 Center { get; private set; }

    /// <summary>
    /// The X-axis direction (typically Left-Right for Sagittal plane normal)
    /// </summary>
    public Vector3 XAxis { get; private set; } = Vector3.UnitX;

    /// <summary>
    /// The Y-axis direction (typically Anterior-Posterior for Coronal plane normal)
    /// </summary>
    public Vector3 YAxis { get; private set; } = Vector3.UnitY;

    /// <summary>
    /// The Z-axis direction (typically Superior-Inferior for Axial plane normal)
    /// </summary>
    public Vector3 ZAxis { get; private set; } = Vector3.UnitZ;

    /// <summary>
    /// Volume dimensions for bounds checking
    /// </summary>
    public Vector3 VolumeDimensions { get; private set; }

    /// <summary>
    /// Voxel spacing (mm per voxel)
    /// </summary>
    public Vector3 VoxelSpacing { get; private set; } = Vector3.One;

    /// <summary>
    /// Thickness of the slab for thick-slab MPR (0 = single slice)
    /// </summary>
    public float SlabThickness { get; set; } = 0;

    /// <summary>
    /// Event fired when the cursor position or orientation changes
    /// </summary>
    public event EventHandler? CursorChanged;

    /// <summary>
    /// Initialize the reslice cursor centered in a volume
    /// </summary>
    /// <param name="volumeWidth">Volume width in voxels</param>
    /// <param name="volumeHeight">Volume height in voxels</param>
    /// <param name="volumeDepth">Volume depth in voxels</param>
    /// <param name="spacingX">Voxel spacing X (mm)</param>
    /// <param name="spacingY">Voxel spacing Y (mm)</param>
    /// <param name="spacingZ">Voxel spacing Z (mm)</param>
    public void Initialize(int volumeWidth, int volumeHeight, int volumeDepth,
        float spacingX = 1f, float spacingY = 1f, float spacingZ = 1f)
    {
        VolumeDimensions = new Vector3(volumeWidth, volumeHeight, volumeDepth);
        VoxelSpacing = new Vector3(spacingX, spacingY, spacingZ);
        
        // Center the cursor in the volume
        Center = VolumeDimensions / 2f;
        
        // Reset to standard orthogonal orientation
        ResetOrientation();
    }

    /// <summary>
    /// Reset the cursor axes to standard orthogonal orientation
    /// </summary>
    public void ResetOrientation()
    {
        XAxis = Vector3.UnitX;
        YAxis = Vector3.UnitY;
        ZAxis = Vector3.UnitZ;
        OnCursorChanged();
    }

    /// <summary>
    /// Set the center position of the crosshair
    /// </summary>
    public void SetCenter(float x, float y, float z)
    {
        SetCenter(new Vector3(x, y, z));
    }

    /// <summary>
    /// Set the center position of the crosshair
    /// </summary>
    public void SetCenter(Vector3 center)
    {
        // Clamp to volume bounds
        Center = new Vector3(
            Math.Clamp(center.X, 0, VolumeDimensions.X - 1),
            Math.Clamp(center.Y, 0, VolumeDimensions.Y - 1),
            Math.Clamp(center.Z, 0, VolumeDimensions.Z - 1));
        
        OnCursorChanged();
    }

    /// <summary>
    /// Move the center by a delta in volume coordinates
    /// </summary>
    public void MoveCenter(Vector3 delta)
    {
        SetCenter(Center + delta);
    }

    /// <summary>
    /// Rotate the cursor around one of its axes
    /// </summary>
    /// <param name="axis">Which axis to rotate around (X, Y, or Z)</param>
    /// <param name="angleDegrees">Rotation angle in degrees</param>
    public void Rotate(ResliceAxis axis, float angleDegrees)
    {
        float angleRadians = angleDegrees * MathF.PI / 180f;
        Matrix4x4 rotation;

        switch (axis)
        {
            case ResliceAxis.X:
                rotation = Matrix4x4.CreateFromAxisAngle(XAxis, angleRadians);
                YAxis = Vector3.Normalize(Vector3.Transform(YAxis, rotation));
                ZAxis = Vector3.Normalize(Vector3.Transform(ZAxis, rotation));
                break;

            case ResliceAxis.Y:
                rotation = Matrix4x4.CreateFromAxisAngle(YAxis, angleRadians);
                XAxis = Vector3.Normalize(Vector3.Transform(XAxis, rotation));
                ZAxis = Vector3.Normalize(Vector3.Transform(ZAxis, rotation));
                break;

            case ResliceAxis.Z:
                rotation = Matrix4x4.CreateFromAxisAngle(ZAxis, angleRadians);
                XAxis = Vector3.Normalize(Vector3.Transform(XAxis, rotation));
                YAxis = Vector3.Normalize(Vector3.Transform(YAxis, rotation));
                break;
        }

        // Ensure orthogonality
        EnsureOrthogonality();
        OnCursorChanged();
    }

    /// <summary>
    /// Set a custom oblique orientation by defining two of the three axes.
    /// The third axis is computed to ensure orthogonality.
    /// </summary>
    /// <param name="xAxis">New X axis direction</param>
    /// <param name="yAxis">New Y axis direction</param>
    public void SetOrientation(Vector3 xAxis, Vector3 yAxis)
    {
        XAxis = Vector3.Normalize(xAxis);
        ZAxis = Vector3.Normalize(Vector3.Cross(XAxis, yAxis));
        YAxis = Vector3.Normalize(Vector3.Cross(ZAxis, XAxis));
        OnCursorChanged();
    }

    /// <summary>
    /// Get the plane equation for the specified view
    /// </summary>
    /// <param name="view">The view type (Axial, Sagittal, or Coronal)</param>
    /// <returns>Plane normal and distance from origin</returns>
    public (Vector3 Normal, float Distance) GetPlane(ResliceView view)
    {
        Vector3 normal = view switch
        {
            ResliceView.Axial => ZAxis,
            ResliceView.Sagittal => XAxis,
            ResliceView.Coronal => YAxis,
            _ => ZAxis
        };

        float distance = Vector3.Dot(normal, Center);
        return (normal, distance);
    }

    /// <summary>
    /// Get the transformation matrix for reslicing from the specified view
    /// </summary>
    /// <param name="view">The view type</param>
    /// <returns>4x4 transformation matrix for the reslice plane</returns>
    public Matrix4x4 GetResliceMatrix(ResliceView view)
    {
        // Determine the axes for the 2D view plane
        Vector3 viewNormal, viewRight, viewUp;

        switch (view)
        {
            case ResliceView.Axial:
                viewNormal = ZAxis;
                viewRight = XAxis;
                viewUp = YAxis;
                break;
            case ResliceView.Sagittal:
                viewNormal = XAxis;
                viewRight = YAxis;
                viewUp = ZAxis;
                break;
            case ResliceView.Coronal:
                viewNormal = YAxis;
                viewRight = XAxis;
                viewUp = ZAxis;
                break;
            default:
                viewNormal = ZAxis;
                viewRight = XAxis;
                viewUp = YAxis;
                break;
        }

        // Build the transformation matrix
        // This transforms 2D view coordinates to 3D volume coordinates
        return new Matrix4x4(
            viewRight.X, viewUp.X, viewNormal.X, 0,
            viewRight.Y, viewUp.Y, viewNormal.Y, 0,
            viewRight.Z, viewUp.Z, viewNormal.Z, 0,
            Center.X, Center.Y, Center.Z, 1);
    }

    /// <summary>
    /// Get the cursor line positions for drawing the crosshair in a specific view
    /// </summary>
    /// <param name="view">The view to get crosshair lines for</param>
    /// <param name="extentInMm">How far the lines extend from center (in mm)</param>
    /// <returns>Two lines: horizontal and vertical, each as (start, end) points</returns>
    public (Vector3 HStart, Vector3 HEnd, Vector3 VStart, Vector3 VEnd) GetCrosshairLines(
        ResliceView view, float extentInMm = 50f)
    {
        Vector3 horizontal, vertical;

        switch (view)
        {
            case ResliceView.Axial:
                horizontal = XAxis * extentInMm;
                vertical = YAxis * extentInMm;
                break;
            case ResliceView.Sagittal:
                horizontal = YAxis * extentInMm;
                vertical = ZAxis * extentInMm;
                break;
            case ResliceView.Coronal:
                horizontal = XAxis * extentInMm;
                vertical = ZAxis * extentInMm;
                break;
            default:
                horizontal = XAxis * extentInMm;
                vertical = YAxis * extentInMm;
                break;
        }

        return (
            Center - horizontal,
            Center + horizontal,
            Center - vertical,
            Center + vertical);
    }

    /// <summary>
    /// Convert a 2D point in view coordinates to 3D volume coordinates
    /// </summary>
    public Vector3 ViewToVolume(ResliceView view, float u, float v)
    {
        var matrix = GetResliceMatrix(view);
        // u, v are offsets from center in the view plane
        return Vector3.Transform(new Vector3(u, v, 0), matrix);
    }

    /// <summary>
    /// Get the current slice index for a given view (accounting for oblique orientation)
    /// </summary>
    public float GetSlicePosition(ResliceView view)
    {
        return view switch
        {
            ResliceView.Axial => Vector3.Dot(Center, ZAxis),
            ResliceView.Sagittal => Vector3.Dot(Center, XAxis),
            ResliceView.Coronal => Vector3.Dot(Center, YAxis),
            _ => 0
        };
    }

    private void EnsureOrthogonality()
    {
        // Gram-Schmidt orthogonalization
        XAxis = Vector3.Normalize(XAxis);
        YAxis = Vector3.Normalize(YAxis - Vector3.Dot(YAxis, XAxis) * XAxis);
        ZAxis = Vector3.Normalize(Vector3.Cross(XAxis, YAxis));
    }

    protected virtual void OnCursorChanged()
    {
        CursorChanged?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>
/// The axis of the reslice cursor
/// </summary>
public enum ResliceAxis
{
    /// <summary>Left-Right axis (Sagittal plane normal)</summary>
    X,
    /// <summary>Anterior-Posterior axis (Coronal plane normal)</summary>
    Y,
    /// <summary>Superior-Inferior axis (Axial plane normal)</summary>
    Z
}

/// <summary>
/// Standard MPR view types
/// </summary>
public enum ResliceView
{
    /// <summary>Axial/Transverse view (looking from feet toward head)</summary>
    Axial,
    /// <summary>Sagittal view (looking from left side)</summary>
    Sagittal,
    /// <summary>Coronal view (looking from front)</summary>
    Coronal
}
