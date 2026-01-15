using Lumeon.Desktop.ViewModels;
using SkiaSharp;
using SkiaSharp.Views.Maui;

namespace Lumeon.Desktop.Views;

public partial class DicomViewerView : ContentView
{
    private readonly IServiceProvider _serviceProvider;
    private Volume3DView? _volume3DView;
    private int _currentTab = 0;

    public DicomViewerView(DicomViewerViewModel viewModel, IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        BindingContext = viewModel;
        InitializeComponent();

        // Subscribe to property changes for slice updates
        viewModel.PropertyChanged += OnViewModelPropertyChanged;

        // Initialize 3D view on load
        Loaded += OnLoaded;
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        // Create and add Volume3DView
        if (BindingContext is DicomViewerViewModel dicomVm && dicomVm.Volume3DViewModel != null)
        {
            _volume3DView = new Volume3DView(dicomVm.Volume3DViewModel);
            Tab3DContent.Content = _volume3DView;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DicomViewerViewModel.CurrentSliceImage))
        {
            // Invalidate the canvas to trigger repaint
            SliceCanvas.InvalidateSurface();
        }
    }

    private void OnSliceCanvasPaintSurface(object sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        if (BindingContext is DicomViewerViewModel vm && vm.CurrentSliceImage != null)
        {
            var info = e.Info;
            var bitmap = vm.CurrentSliceImage;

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

    #region Tab Navigation

    private void OnTab2DClicked(object? sender, EventArgs e) => SelectTab(0);
    private void OnTab3DClicked(object? sender, EventArgs e) => SelectTab(1);
    private void OnTabReportClicked(object? sender, EventArgs e) => SelectTab(2);

    private void SelectTab(int tabIndex)
    {
        _currentTab = tabIndex;

        // Update tab button styles
        Tab2DButton.BackgroundColor = tabIndex == 0 ? Color.FromArgb("#0078D4") : Color.FromArgb("#CCCCCC");
        Tab2DButton.TextColor = tabIndex == 0 ? Colors.White : Color.FromArgb("#333333");

        Tab3DButton.BackgroundColor = tabIndex == 1 ? Color.FromArgb("#0078D4") : Color.FromArgb("#CCCCCC");
        Tab3DButton.TextColor = tabIndex == 1 ? Colors.White : Color.FromArgb("#333333");

        TabReportButton.BackgroundColor = tabIndex == 2 ? Color.FromArgb("#0078D4") : Color.FromArgb("#CCCCCC");
        TabReportButton.TextColor = tabIndex == 2 ? Colors.White : Color.FromArgb("#333333");

        // Update content visibility
        Tab2DContent.IsVisible = tabIndex == 0;
        Tab3DContent.IsVisible = tabIndex == 1;
        TabReportContent.IsVisible = tabIndex == 2;
    }

    #endregion
}
