using Lumeon.Desktop.ViewModels;

namespace Lumeon.Desktop.Views;

public partial class MainPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;
    private DicomViewerView? _dicomViewerView;

    public MainPage(MainViewModel viewModel, IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        BindingContext = viewModel;
        InitializeComponent();

        // Create and add DicomViewerView
        Loaded += OnLoaded;
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        var dicomViewModel = _serviceProvider.GetRequiredService<DicomViewerViewModel>();
        _dicomViewerView = new DicomViewerView(dicomViewModel, _serviceProvider);

        // Set as content of the main border
        MainContentBorder.Content = _dicomViewerView;
    }
}
