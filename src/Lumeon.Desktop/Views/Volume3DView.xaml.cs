using Lumeon.Desktop.ViewModels;
using SkiaSharp;
using SkiaSharp.Views.Maui;

namespace Lumeon.Desktop.Views;

public partial class Volume3DView : ContentView
{
    private bool _isDragging;
    private SKPoint _lastTouchPoint;

    public Volume3DView(Volume3DViewModel viewModel)
    {
        BindingContext = viewModel;
        InitializeComponent();

        // Subscribe to property changes for render updates
        viewModel.PropertyChanged += OnViewModelPropertyChanged;

        // Add gesture recognizers for mouse wheel (desktop)
        var pointerGesture = new PointerGestureRecognizer();
        pointerGesture.PointerMoved += OnPointerMoved;
        RenderCanvas.GestureRecognizers.Add(pointerGesture);
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Volume3DViewModel.RenderedImage))
        {
            // Invalidate the canvas to trigger repaint
            MainThread.BeginInvokeOnMainThread(() => RenderCanvas.InvalidateSurface());
        }
    }

    private void OnRenderCanvasPaintSurface(object sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(new SKColor(30, 30, 30)); // Dark background

        if (BindingContext is Volume3DViewModel vm && vm.RenderedImage != null)
        {
            var info = e.Info;
            var bitmap = vm.RenderedImage;

            // Calculate scale to fit while maintaining aspect ratio
            float scaleX = (float)info.Width / bitmap.Width;
            float scaleY = (float)info.Height / bitmap.Height;
            float scale = Math.Min(scaleX, scaleY);

            float drawWidth = bitmap.Width * scale;
            float drawHeight = bitmap.Height * scale;
            float offsetX = (info.Width - drawWidth) / 2;
            float offsetY = (info.Height - drawHeight) / 2;

            canvas.DrawBitmap(bitmap, new SKRect(offsetX, offsetY, offsetX + drawWidth, offsetY + drawHeight));
        }
    }

    private void OnCanvasTouch(object sender, SKTouchEventArgs e)
    {
        if (BindingContext is not Volume3DViewModel vm)
            return;

        switch (e.ActionType)
        {
            case SKTouchAction.Pressed:
                _isDragging = true;
                _lastTouchPoint = e.Location;
                vm.OnMousePressed(e.Location.X, e.Location.Y);
                e.Handled = true;
                break;

            case SKTouchAction.Moved:
                if (_isDragging)
                {
                    vm.OnMouseMoved(e.Location.X, e.Location.Y);
                    _lastTouchPoint = e.Location;
                    e.Handled = true;
                }
                break;

            case SKTouchAction.Released:
            case SKTouchAction.Cancelled:
                _isDragging = false;
                vm.OnMouseReleased();
                e.Handled = true;
                break;

            case SKTouchAction.WheelChanged:
                // Handle mouse wheel for zoom - WheelDelta is an int
                vm.OnMouseWheel(e.WheelDelta);
                e.Handled = true;
                break;
        }
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        // This can be used for hover effects if needed
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();

        // Add platform-specific mouse wheel handling if available
#if WINDOWS
        if (Handler?.PlatformView is Microsoft.UI.Xaml.UIElement element)
        {
            element.PointerWheelChanged += OnWindowsPointerWheelChanged;
        }
#endif
    }

#if WINDOWS
    private void OnWindowsPointerWheelChanged(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        if (BindingContext is Volume3DViewModel vm)
        {
            var delta = e.GetCurrentPoint(null).Properties.MouseWheelDelta;
            vm.OnMouseWheel(delta / 120.0); // Normalize wheel delta
            e.Handled = true;
        }
    }
#endif
}
