using System;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lumeon.Core.Models;
using Lumeon.Core.Services;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace Lumeon.Desktop.ViewModels;

/// <summary>
/// ViewModel for real-time 3D volume rendering
/// Generates a mesh once from volume data, then rotates it in real-time
/// </summary>
public partial class Volume3DViewModel : ViewModelBase, IDisposable
{
    private readonly IVolumeRenderer _volumeRenderer;
    private MeshData? _mesh;
    private float _meshRadius;
    private bool _disposed;

    // Mouse interaction state
    private double _lastMouseX;
    private double _lastMouseY;
    private bool _isMouseDragging;

    [ObservableProperty]
    private VolumeData? _volume;

    [ObservableProperty]
    private double _rotationX = -20;

    [ObservableProperty]
    private double _rotationY = 30;

    [ObservableProperty]
    private double _zoom = 1.0;

    [ObservableProperty]
    private float _isoValue = 0.4f;

    [ObservableProperty]
    private WriteableBitmap? _renderedImage;

    [ObservableProperty]
    private bool _isGeneratingMesh;

    [ObservableProperty]
    private int _renderWidth = 512;

    [ObservableProperty]
    private int _renderHeight = 512;

    [ObservableProperty]
    private string _statusText = "Load DICOM files to view 3D reconstruction";

    [ObservableProperty]
    private int _triangleCount;

    [ObservableProperty]
    private int _vertexCount;

    // Mouse sensitivity
    [ObservableProperty]
    private double _rotationSensitivity = 0.5;

    public Volume3DViewModel(IVolumeRenderer volumeRenderer)
    {
        _volumeRenderer = volumeRenderer;
    }

    partial void OnVolumeChanged(VolumeData? value)
    {
        if (value != null)
        {
            _ = GenerateMeshAsync();
        }
    }

    partial void OnIsoValueChanged(float value)
    {
        if (Volume != null)
        {
            _ = GenerateMeshAsync();
        }
    }

    partial void OnRotationXChanged(double value)
    {
        RenderMesh();
    }

    partial void OnRotationYChanged(double value)
    {
        RenderMesh();
    }

    partial void OnZoomChanged(double value)
    {
        RenderMesh();
    }

    #region Mouse Interaction

    public void OnMousePressed(double x, double y)
    {
        _isMouseDragging = true;
        _lastMouseX = x;
        _lastMouseY = y;
    }

    public void OnMouseMoved(double x, double y)
    {
        if (!_isMouseDragging || _mesh == null)
            return;

        double deltaX = x - _lastMouseX;
        double deltaY = y - _lastMouseY;

        // Update rotation - immediate response, no debouncing
        RotationY += deltaX * RotationSensitivity;
        RotationX = Math.Clamp(RotationX - deltaY * RotationSensitivity, -89, 89);

        _lastMouseX = x;
        _lastMouseY = y;
    }

    public void OnMouseReleased()
    {
        _isMouseDragging = false;
    }

    public void OnMouseWheel(double delta)
    {
        double zoomFactor = 1.0 + (delta * 0.1);
        Zoom = Math.Clamp(Zoom * zoomFactor, 0.1, 10.0);
    }

    #endregion

    #region Commands

    [RelayCommand]
    private void ResetView()
    {
        RotationX = -20;
        RotationY = 30;
        Zoom = 1.0;
    }

    [RelayCommand]
    private void RotateLeft() => RotationY -= 15;

    [RelayCommand]
    private void RotateRight() => RotationY += 15;

    [RelayCommand]
    private void RotateUp() => RotationX = Math.Clamp(RotationX - 15, -89, 89);

    [RelayCommand]
    private void RotateDown() => RotationX = Math.Clamp(RotationX + 15, -89, 89);

    [RelayCommand]
    private void ZoomIn() => Zoom = Math.Min(Zoom * 1.2, 10.0);

    [RelayCommand]
    private void ZoomOut() => Zoom = Math.Max(Zoom / 1.2, 0.1);

    [RelayCommand]
    private async Task RegenerateMesh()
    {
        if (Volume != null)
        {
            await GenerateMeshAsync();
        }
    }

    #endregion

    #region Mesh Generation

    private async Task GenerateMeshAsync()
    {
        if (Volume == null || IsGeneratingMesh)
            return;

        IsGeneratingMesh = true;
        StatusText = "Generating 3D mesh...";

        try
        {
            // Generate mesh on background thread
            var mesh = await Task.Run(() =>
            {
                // Use adaptive step size based on volume size
                int maxDim = Math.Max(Volume.Width, Math.Max(Volume.Height, Volume.Depth));
                int stepSize = maxDim > 256 ? 2 : 1;

                return MeshGenerator.GenerateIsosurface(Volume, IsoValue, stepSize);
            });

            _mesh = mesh;
            _meshRadius = mesh.GetBoundingRadius();
            TriangleCount = mesh.Indices.Length / 3;
            VertexCount = mesh.Vertices.Length;

            if (mesh.IsEmpty)
            {
                StatusText = "No surface found at current threshold. Try adjusting the ISO value.";
            }
            else
            {
                StatusText = $"Mesh: {TriangleCount:N0} triangles, {VertexCount:N0} vertices";
                RenderMesh();
            }
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
        finally
        {
            IsGeneratingMesh = false;
        }
    }

    #endregion

    #region Real-time Rendering

    /// <summary>
    /// Render the mesh with current rotation - this is fast because we're just
    /// transforming vertices and rasterizing, not regenerating the mesh
    /// </summary>
    private void RenderMesh()
    {
        if (_mesh == null || _mesh.IsEmpty || _disposed)
            return;

        // Synchronous rendering for immediate response
        var imageData = RenderMeshToImage();
        if (imageData == null)
            return;

        // Update on UI thread
        Dispatcher.UIThread.Post(() =>
        {
            if (_disposed) return;

            var bitmap = new WriteableBitmap(
                new Avalonia.PixelSize(RenderWidth, RenderHeight),
                new Avalonia.Vector(96, 96),
                PixelFormat.Bgra8888,
                AlphaFormat.Premul);

            using (var buffer = bitmap.Lock())
            {
                unsafe
                {
                    var ptr = (byte*)buffer.Address;
                    Marshal.Copy(imageData, 0, new IntPtr(ptr), imageData.Length);
                }
            }

            RenderedImage = bitmap;
        });
    }

    private byte[] RenderMeshToImage()
    {
        if (_mesh == null) return Array.Empty<byte>();

        int width = RenderWidth;
        int height = RenderHeight;
        var colorBuffer = new byte[width * height * 4];
        var depthBuffer = new float[width * height];

        // Initialize depth buffer
        Array.Fill(depthBuffer, float.MaxValue);

        // Initialize with dark background
        for (int i = 0; i < colorBuffer.Length; i += 4)
        {
            colorBuffer[i] = 30;     // B
            colorBuffer[i + 1] = 30; // G
            colorBuffer[i + 2] = 30; // R
            colorBuffer[i + 3] = 255; // A
        }

        // Create transformation matrices
        float rotX = (float)(RotationX * Math.PI / 180.0);
        float rotY = (float)(RotationY * Math.PI / 180.0);

        var rotationMatrix = Matrix4x4.CreateRotationX(rotX) * Matrix4x4.CreateRotationY(rotY);

        // Camera setup
        float distance = _meshRadius * 3.0f / (float)Zoom;
        float fov = 45.0f * MathF.PI / 180.0f;
        float aspect = (float)width / height;
        float near = 0.1f;
        float far = distance * 4;

        var viewMatrix = Matrix4x4.CreateLookAt(
            new Vector3(0, 0, distance),
            Vector3.Zero,
            Vector3.UnitY);

        var projMatrix = Matrix4x4.CreatePerspectiveFieldOfView(fov, aspect, near, far);

        var mvp = rotationMatrix * viewMatrix * projMatrix;

        // Light direction (fixed in world space)
        var lightDir = Vector3.Normalize(new Vector3(0.5f, 0.8f, 1.0f));

        // Transform and render triangles
        var vertices = _mesh.Vertices;
        var normals = _mesh.Normals;
        var indices = _mesh.Indices;

        for (int i = 0; i < indices.Length; i += 3)
        {
            int i0 = (int)indices[i];
            int i1 = (int)indices[i + 1];
            int i2 = (int)indices[i + 2];

            // Transform vertices
            var v0 = TransformVertex(vertices[i0], mvp, width, height);
            var v1 = TransformVertex(vertices[i1], mvp, width, height);
            var v2 = TransformVertex(vertices[i2], mvp, width, height);

            // Skip if behind camera
            if (v0.Z < 0 || v1.Z < 0 || v2.Z < 0) continue;

            // Transform normals
            var n0 = Vector3.TransformNormal(normals[i0], rotationMatrix);
            var n1 = Vector3.TransformNormal(normals[i1], rotationMatrix);
            var n2 = Vector3.TransformNormal(normals[i2], rotationMatrix);

            // Back-face culling
            var faceNormal = (n0 + n1 + n2) / 3;
            if (faceNormal.Z < 0) continue;

            // Calculate lighting
            float light0 = Math.Max(0, Vector3.Dot(n0, lightDir));
            float light1 = Math.Max(0, Vector3.Dot(n1, lightDir));
            float light2 = Math.Max(0, Vector3.Dot(n2, lightDir));

            // Rasterize triangle
            RasterizeTriangle(colorBuffer, depthBuffer, width, height,
                v0, v1, v2, light0, light1, light2);
        }

        return colorBuffer;
    }

    private static Vector3 TransformVertex(Vector3 vertex, Matrix4x4 mvp, int width, int height)
    {
        var v4 = Vector4.Transform(new Vector4(vertex, 1.0f), mvp);

        // Perspective divide
        if (Math.Abs(v4.W) < 0.0001f) return new Vector3(-1, -1, -1);

        float x = v4.X / v4.W;
        float y = v4.Y / v4.W;
        float z = v4.Z / v4.W;

        // Viewport transform
        float screenX = (x + 1) * 0.5f * width;
        float screenY = (1 - y) * 0.5f * height; // Flip Y

        return new Vector3(screenX, screenY, z);
    }

    private static void RasterizeTriangle(
        byte[] colorBuffer, float[] depthBuffer, int width, int height,
        Vector3 v0, Vector3 v1, Vector3 v2,
        float light0, float light1, float light2)
    {
        // Bounding box
        int minX = Math.Max(0, (int)Math.Min(v0.X, Math.Min(v1.X, v2.X)));
        int maxX = Math.Min(width - 1, (int)Math.Max(v0.X, Math.Max(v1.X, v2.X)));
        int minY = Math.Max(0, (int)Math.Min(v0.Y, Math.Min(v1.Y, v2.Y)));
        int maxY = Math.Min(height - 1, (int)Math.Max(v0.Y, Math.Max(v1.Y, v2.Y)));

        // Edge functions for barycentric coordinates
        float area = EdgeFunction(v0, v1, v2);
        if (Math.Abs(area) < 0.0001f) return;

        float invArea = 1.0f / area;

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                Vector3 p = new Vector3(x + 0.5f, y + 0.5f, 0);

                float w0 = EdgeFunction(v1, v2, p) * invArea;
                float w1 = EdgeFunction(v2, v0, p) * invArea;
                float w2 = EdgeFunction(v0, v1, p) * invArea;

                if (w0 >= 0 && w1 >= 0 && w2 >= 0)
                {
                    // Interpolate depth
                    float depth = w0 * v0.Z + w1 * v1.Z + w2 * v2.Z;

                    int idx = y * width + x;
                    if (depth < depthBuffer[idx])
                    {
                        depthBuffer[idx] = depth;

                        // Interpolate lighting
                        float light = w0 * light0 + w1 * light1 + w2 * light2;
                        float ambient = 0.3f;
                        float intensity = ambient + (1 - ambient) * light;

                        // Bone/tissue color
                        byte r = (byte)(Math.Clamp(intensity * 240, 0, 255));
                        byte g = (byte)(Math.Clamp(intensity * 220, 0, 255));
                        byte b = (byte)(Math.Clamp(intensity * 200, 0, 255));

                        int pixelIdx = idx * 4;
                        colorBuffer[pixelIdx] = b;     // B
                        colorBuffer[pixelIdx + 1] = g; // G
                        colorBuffer[pixelIdx + 2] = r; // R
                        colorBuffer[pixelIdx + 3] = 255; // A
                    }
                }
            }
        }
    }

    private static float EdgeFunction(Vector3 a, Vector3 b, Vector3 c)
    {
        return (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _mesh = null;

        if (_volumeRenderer is IDisposable disposableRenderer)
        {
            disposableRenderer.Dispose();
        }
    }

    #endregion
}
