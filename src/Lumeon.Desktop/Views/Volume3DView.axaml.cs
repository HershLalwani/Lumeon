using Avalonia.Controls;
using Avalonia.Input;
using Lumeon.Desktop.ViewModels;

namespace Lumeon.Desktop.Views;

public partial class Volume3DView : UserControl
{
    private Border? _interactionArea;

    public Volume3DView()
    {
        InitializeComponent();
        
        // Wire up mouse events after initialization
        Loaded += OnLoaded;
    }

    private void OnLoaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        // Find the interaction area by name
        _interactionArea = this.FindControl<Border>("InteractionArea");
        
        if (_interactionArea != null)
        {
            _interactionArea.PointerPressed += OnPointerPressed;
            _interactionArea.PointerMoved += OnPointerMoved;
            _interactionArea.PointerReleased += OnPointerReleased;
            _interactionArea.PointerWheelChanged += OnPointerWheelChanged;
            _interactionArea.PointerCaptureLost += OnPointerCaptureLost;
        }
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is Volume3DViewModel viewModel)
        {
            var point = e.GetPosition(_interactionArea);
            viewModel.OnMousePressed(point.X, point.Y);
            
            // Capture the pointer to receive move events even when outside the control
            e.Pointer.Capture(_interactionArea);
            e.Handled = true;
        }
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (DataContext is Volume3DViewModel viewModel)
        {
            var point = e.GetPosition(_interactionArea);
            viewModel.OnMouseMoved(point.X, point.Y);
        }
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (DataContext is Volume3DViewModel viewModel)
        {
            viewModel.OnMouseReleased();
            
            // Release pointer capture
            e.Pointer.Capture(null);
            e.Handled = true;
        }
    }

    private void OnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        // Handle case where pointer capture is lost (e.g., window loses focus)
        if (DataContext is Volume3DViewModel viewModel)
        {
            viewModel.OnMouseReleased();
        }
    }

    private void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (DataContext is Volume3DViewModel viewModel)
        {
            // Delta.Y is positive for scroll up (zoom in), negative for scroll down (zoom out)
            viewModel.OnMouseWheel(e.Delta.Y);
            e.Handled = true;
        }
    }

    protected override void OnUnloaded(Avalonia.Interactivity.RoutedEventArgs e)
    {
        base.OnUnloaded(e);
        
        // Clean up event handlers
        if (_interactionArea != null)
        {
            _interactionArea.PointerPressed -= OnPointerPressed;
            _interactionArea.PointerMoved -= OnPointerMoved;
            _interactionArea.PointerReleased -= OnPointerReleased;
            _interactionArea.PointerWheelChanged -= OnPointerWheelChanged;
            _interactionArea.PointerCaptureLost -= OnPointerCaptureLost;
        }
        
        // Dispose the view model if it implements IDisposable
        if (DataContext is Volume3DViewModel viewModel)
        {
            viewModel.Dispose();
        }
    }
}
