using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lumeon.Api.Client.Services;
using System.Threading.Tasks;

namespace Lumeon.Desktop.ViewModels;

/// <summary>
/// Main application ViewModel
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    private readonly ILumeonApiClient _apiClient;

    [ObservableProperty]
    private ViewModelBase _currentPage;

    [ObservableProperty]
    private string _backendStatus = "Checking...";

    [ObservableProperty]
    private bool _isBackendConnected;

    public DicomViewerViewModel DicomViewerViewModel { get; }

    public MainViewModel(
        DicomViewerViewModel dicomViewerViewModel,
        ILumeonApiClient apiClient)
    {
        DicomViewerViewModel = dicomViewerViewModel;
        _currentPage = dicomViewerViewModel;
        _apiClient = apiClient;

        // Check backend health on startup (fire and forget)
        Task.Run(async () => await CheckBackendHealthAsync());
    }

    /// <summary>
    /// Check backend health status
    /// </summary>
    [RelayCommand]
    private async Task CheckBackendHealthAsync()
    {
        try
        {
            BackendStatus = "Checking...";
            IsBackendConnected = false;

            var health = await _apiClient.CheckHealthAsync();

            if (health.Status == "healthy")
            {
                var modelStatus = health.ModelLoaded ? "Model Loaded" : "Mock Mode";
                BackendStatus = $"Connected - {modelStatus}";
                IsBackendConnected = true;
            }
            else
            {
                BackendStatus = "Backend Unhealthy";
                IsBackendConnected = false;
            }
        }
        catch
        {
            BackendStatus = "Backend Offline";
            IsBackendConnected = false;
        }
    }
}
