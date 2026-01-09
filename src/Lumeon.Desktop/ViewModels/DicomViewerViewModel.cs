using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lumeon.Api.Client.DTOs;
using Lumeon.Api.Client.Services;
using Lumeon.Core.Models;
using Lumeon.Core.Services;
using Lumeon.Desktop.Services;

namespace Lumeon.Desktop.ViewModels;

/// <summary>
/// ViewModel for DICOM viewer and analysis
/// </summary>
public partial class DicomViewerViewModel : ViewModelBase
{
    private readonly IDicomService _dicomService;
    private readonly ILumeonApiClient _apiClient;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private string _statusMessage = "Ready to load DICOM files";

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isAnalyzing;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private int _progressValue;

    [ObservableProperty]
    private string _progressMessage = string.Empty;

    [ObservableProperty]
    private VolumeData? _currentVolume;

    [ObservableProperty]
    private AnalysisResponseDto? _analysisResult;

    [ObservableProperty]
    private string _report = string.Empty;

    [ObservableProperty]
    private string _patientInfo = "No patient loaded";

    [ObservableProperty]
    private int _currentSliceIndex;

    [ObservableProperty]
    private int _maxSliceIndex;

    [ObservableProperty]
    private Avalonia.Media.Imaging.WriteableBitmap? _currentSliceImage;

    public ObservableCollection<RadiologicFindingDto> SignificantFindings { get; } = new();

    [ObservableProperty]
    private Volume3DViewModel? _volume3DViewModel;

    private string? _currentDicomPath;

    public DicomViewerViewModel(
        IDicomService dicomService,
        ILumeonApiClient apiClient,
        IDialogService dialogService,
        Volume3DViewModel volume3DViewModel)
    {
        _dicomService = dicomService;
        _apiClient = apiClient;
        _dialogService = dialogService;
        Volume3DViewModel = volume3DViewModel;
    }

    [RelayCommand]
    private async Task LoadDicomAsync()
    {
        try
        {
            IsLoading = true;
            IsBusy = true;
            StatusMessage = "Select DICOM directory...";

            var folderPath = await PromptForFolderAsync();

            if (string.IsNullOrEmpty(folderPath))
            {
                StatusMessage = "Load cancelled";
                return;
            }

            await LoadDicomFromPathAsync(folderPath);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error loading DICOM: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
            IsBusy = false;
        }
    }

    private async Task LoadDicomFromPathAsync(string path)
    {
        _currentDicomPath = path;
        StatusMessage = "Loading DICOM series...";

        var progress = new Progress<int>(value =>
        {
            ProgressValue = value;
            ProgressMessage = $"Loading DICOM: {value}%";
        });

        // Load DICOM volume
        CurrentVolume = await _dicomService.LoadDicomSeriesAsync(path, progress);

        // Update patient info
        var metadata = CurrentVolume.Metadata;
        PatientInfo = $"{metadata.PatientName} ({metadata.PatientId})\n" +
                     $"Study: {metadata.StudyDate}\n" +
                     $"{metadata.Modality} - {metadata.SeriesDescription}\n" +
                     $"{metadata.NumberOfSlices} slices";

        StatusMessage = $"Loaded {metadata.NumberOfSlices} slices";
        ProgressMessage = string.Empty;
    }

    [RelayCommand(CanExecute = nameof(CanAnalyze))]
    private async Task AnalyzeScanAsync()
    {
        if (string.IsNullOrEmpty(_currentDicomPath))
            return;

        try
        {
            IsAnalyzing = true;
            IsBusy = true;
            StatusMessage = "Analyzing CT scan with Pillar-0...";

            var progress = new Progress<int>(value =>
            {
                ProgressValue = value;
                if (value < 30)
                    ProgressMessage = $"Uploading DICOM: {value}%";
                else if (value < 95)
                    ProgressMessage = "Running Pillar-0 inference...";
                else
                    ProgressMessage = "Finalizing results...";
            });

            // Get DICOM files
            var dicomFiles = _dicomService.GetDicomFiles(_currentDicomPath);

            // Analyze
            AnalysisResult = await _apiClient.AnalyzeCTScanAsync(dicomFiles, progress);

            // Update UI with findings
            SignificantFindings.Clear();
            foreach (var finding in AnalysisResult.FindingsResponse.SignificantFindings)
            {
                SignificantFindings.Add(finding);
            }

            // Update report
            Report = AnalysisResult.Report;

            StatusMessage = $"Analysis complete: {SignificantFindings.Count} significant findings detected";
            ProgressMessage = string.Empty;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Analysis error: {ex.Message}";
            Report = $"Analysis failed: {ex.Message}";
        }
        finally
        {
            IsAnalyzing = false;
            IsBusy = false;
            ProgressValue = 0;
        }
    }

    private bool CanAnalyze() => CurrentVolume != null && !IsAnalyzing && !IsBusy;

    partial void OnCurrentVolumeChanged(VolumeData? value)
    {
        AnalyzeScanCommand.NotifyCanExecuteChanged();

        if (value != null)
        {
            MaxSliceIndex = value.Depth - 1;
            CurrentSliceIndex = value.Depth / 2; // Start at middle slice
            UpdateCurrentSliceImage();
            
            // Update 3D viewer
            if (Volume3DViewModel != null)
            {
                Volume3DViewModel.Volume = value;
            }
        }
        else
        {
            MaxSliceIndex = 0;
            CurrentSliceIndex = 0;
            CurrentSliceImage = null;
            
            // Clear 3D viewer
            if (Volume3DViewModel != null)
            {
                Volume3DViewModel.Volume = null;
            }
        }
    }

    partial void OnCurrentSliceIndexChanged(int value)
    {
        UpdateCurrentSliceImage();
    }

    [RelayCommand]
    private void NextSlice()
    {
        if (CurrentSliceIndex < MaxSliceIndex)
            CurrentSliceIndex++;
    }

    [RelayCommand]
    private void PreviousSlice()
    {
        if (CurrentSliceIndex > 0)
            CurrentSliceIndex--;
    }

    private void UpdateCurrentSliceImage()
    {
        if (CurrentVolume == null) return;

        try
        {
            var width = CurrentVolume.Width;
            var height = CurrentVolume.Height;
            var slice = CurrentSliceIndex;

            // Create bitmap
            var bitmap = new Avalonia.Media.Imaging.WriteableBitmap(
                new Avalonia.PixelSize(width, height),
                new Avalonia.Vector(96, 96),
                Avalonia.Platform.PixelFormat.Bgra8888,
                Avalonia.Platform.AlphaFormat.Premul);

            using (var buffer = bitmap.Lock())
            {
                unsafe
                {
                    var ptr = (uint*)buffer.Address;

                    for (int y = 0; y < height; y++)
                    {
                        for (int x = 0; x < width; x++)
                        {
                            // Get Hounsfield unit value
                            var hounsfield = CurrentVolume.GetVoxel(x, y, slice);

                            // Apply window/level for display
                            var windowed = ApplyWindowLevel(hounsfield,
                                CurrentVolume.WindowCenter,
                                CurrentVolume.WindowWidth);

                            // Convert to grayscale (0-255)
                            var gray = (byte)Math.Clamp(windowed * 255, 0, 255);

                            // BGRA format
                            ptr[y * width + x] = 0xFF000000u | ((uint)gray << 16) | ((uint)gray << 8) | gray;
                        }
                    }
                }
            }

            CurrentSliceImage = bitmap;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error rendering slice: {ex.Message}";
        }
    }

    private double ApplyWindowLevel(float hounsfield, int windowCenter, int windowWidth)
    {
        // Apply windowing (contrast adjustment for medical images)
        var min = windowCenter - windowWidth / 2.0;
        var max = windowCenter + windowWidth / 2.0;

        if (hounsfield <= min) return 0.0;
        if (hounsfield >= max) return 1.0;

        return (hounsfield - min) / (max - min);
    }

    private async Task<string?> PromptForFolderAsync()
    {
        return await _dialogService.ShowFolderPickerAsync("Select DICOM Folder");
    }
}
