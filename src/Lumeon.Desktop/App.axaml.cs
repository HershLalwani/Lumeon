using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using Avalonia.Markup.Xaml;
using Lumeon.Desktop.ViewModels;
using Lumeon.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Lumeon.Core.Services;
using Lumeon.Api.Client.Services;
using System;

namespace Lumeon.Desktop;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Avoid duplicate validations from both Avalonia and the CommunityToolkit.
            // More info: https://docs.avaloniaui.net/docs/guides/development-guides/data-validation#manage-validationplugins
            DisableAvaloniaDataAnnotationValidation();

            // Set up dependency injection
            var services = new ServiceCollection();
            ConfigureServices(services);
            _serviceProvider = services.BuildServiceProvider();

            // Create main window with DI
            var mainWindow = new MainWindow
            {
                DataContext = _serviceProvider.GetRequiredService<MainViewModel>()
            };

            // Initialize dialog service with main window
            var dialogService = _serviceProvider.GetRequiredService<Lumeon.Desktop.Services.IDialogService>();
            mainWindow.SetDialogService(dialogService);

            desktop.MainWindow = mainWindow;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // Core services
        services.AddSingleton<IDicomService, DicomService>();
        // Use VTK-based renderer for GPU-accelerated 3D volume rendering
        services.AddSingleton<IVolumeRenderer, VtkVolumeRenderer>();

        // Dialog service
        services.AddSingleton<Lumeon.Desktop.Services.IDialogService, Lumeon.Desktop.Services.DialogService>();

        // API Client
        services.AddHttpClient<ILumeonApiClient, LumeonApiClient>(client =>
        {
            client.BaseAddress = new Uri("http://localhost:8000");
            client.Timeout = TimeSpan.FromMinutes(10); // Long timeout for AI inference
        });

        // ViewModels
        services.AddTransient<Volume3DViewModel>();
        services.AddTransient<DicomViewerViewModel>();
        services.AddSingleton<MainViewModel>();
    }

    private void DisableAvaloniaDataAnnotationValidation()
    {
        // Get an array of plugins to remove
        var dataValidationPluginsToRemove =
            BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();

        // remove each entry found
        foreach (var plugin in dataValidationPluginsToRemove)
        {
            BindingPlugins.DataValidators.Remove(plugin);
        }
    }
}