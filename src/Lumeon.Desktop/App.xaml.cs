using Lumeon.Desktop.ViewModels;
using Lumeon.Desktop.Views;

namespace Lumeon.Desktop;

public partial class App : Application
{
    private readonly IServiceProvider _serviceProvider;

    public App(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var mainViewModel = _serviceProvider.GetRequiredService<MainViewModel>();
        var mainPage = new MainPage(mainViewModel, _serviceProvider);

        return new Window(mainPage)
        {
            Title = "Lumeon - AI-Powered Medical Imaging Analysis",
            Width = 1400,
            Height = 900,
            MinimumWidth = 1024,
            MinimumHeight = 768
        };
    }
}
