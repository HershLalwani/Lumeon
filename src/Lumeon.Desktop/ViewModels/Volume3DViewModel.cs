using System;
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
/// ViewModel for 3D volume rendering
/// </summary>
public partial class Volume3DViewModel : ViewModelBase
{
    private readonly IVolumeRenderer _volumeRenderer;

    [ObservableProperty]
    private VolumeData? _volume;

    [ObservableProperty]
    private double _rotationX = 0;

    [ObservableProperty]
    private double _rotationY = 0;

    [ObservableProperty]
    private double _zoom = 1.0;

    [ObservableProperty]
    private VolumeRenderingMode _renderingMode = VolumeRenderingMode.MaximumIntensityProjection;

    [ObservableProperty]
    private WriteableBitmap? _renderedImage;

    [ObservableProperty]
    private bool _isRendering;

    [ObservableProperty]
    private int _renderWidth = 512;

    [ObservableProperty]
    private int _renderHeight = 512;

    public Volume3DViewModel(IVolumeRenderer volumeRenderer)
    {
        _volumeRenderer = volumeRenderer;
    }

    partial void OnVolumeChanged(VolumeData? value)
    {
        if (value != null)
        {
            RenderVolume();
        }
    }

    partial void OnRotationXChanged(double value)
    {
        RenderVolume();
    }

    partial void OnRotationYChanged(double value)
    {
        RenderVolume();
    }

    partial void OnZoomChanged(double value)
    {
        RenderVolume();
    }

    partial void OnRenderingModeChanged(VolumeRenderingMode value)
    {
        RenderVolume();
    }

    [RelayCommand]
    private void ResetView()
    {
        RotationX = 0;
        RotationY = 0;
        Zoom = 1.0;
    }

    [RelayCommand]
    private void RotateLeft()
    {
        RotationY -= 15;
    }

    [RelayCommand]
    private void RotateRight()
    {
        RotationY += 15;
    }

    [RelayCommand]
    private void RotateUp()
    {
        RotationX -= 15;
    }

    [RelayCommand]
    private void RotateDown()
    {
        RotationX += 15;
    }

    [RelayCommand]
    private void ZoomIn()
    {
        Zoom = Math.Min(Zoom * 1.2, 5.0);
    }

    [RelayCommand]
    private void ZoomOut()
    {
        Zoom = Math.Max(Zoom / 1.2, 0.5);
    }

    private void RenderVolume()
    {
        if (Volume == null || IsRendering)
            return;

        Task.Run(() =>
        {
            IsRendering = true;
            try
            {
                var imageData = _volumeRenderer.RenderVolume(
                    Volume,
                    RenderWidth,
                    RenderHeight,
                    RotationX,
                    RotationY,
                    Zoom,
                    RenderingMode);

                // Create WriteableBitmap from rendered data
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

                // Update on UI thread
                Dispatcher.UIThread.Post(() =>
                {
                    RenderedImage = bitmap;
                    IsRendering = false;
                });
            }
            catch (Exception ex)
            {
                // Handle error
                System.Diagnostics.Debug.WriteLine($"Error rendering volume: {ex.Message}");
                Dispatcher.UIThread.Post(() => IsRendering = false);
            }
        });
    }
}
