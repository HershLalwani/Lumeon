using CommunityToolkit.Maui;
using Lumeon.Api.Client.Services;
using Lumeon.Core.Services;
using Lumeon.Desktop.Services;
using Lumeon.Desktop.ViewModels;
using Lumeon.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Hosting;
using SkiaSharp.Views.Maui.Controls.Hosting;

namespace Lumeon.Desktop;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseSkiaSharp()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Configure services
        ConfigureServices(builder.Services);

#if DEBUG
        // Debug logging - requires Microsoft.Extensions.Logging.Debug package
        // builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Core services
        services.AddSingleton<IDicomService, DicomService>();
        // Use VTK-based renderer for GPU-accelerated 3D volume rendering
        services.AddSingleton<IVolumeRenderer, VtkVolumeRenderer>();

        // Dialog service
        services.AddSingleton<IDialogService, DialogService>();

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

        // Views (for navigation)
        services.AddTransient<MainPage>();
        services.AddTransient<DicomViewerView>();
        services.AddTransient<Volume3DView>();
    }
}
