# Lumeon Desktop

.NET MAUI desktop application for AI-powered medical imaging analysis.

## Prerequisites

### Required Workloads

Before building, install the required .NET MAUI workloads:

```bash
# Install MAUI workloads (requires admin/sudo)
sudo dotnet workload install maui-maccatalyst maui-windows
```

### Supported Platforms

- **Windows**: Windows 10 version 1809 (build 17763) or higher
- **macOS**: macOS 13.1 (Ventura) or higher via Mac Catalyst

## Building

**Important**: Cross-platform building has limitations. Windows targets can only be built on Windows machines, and macCatalyst targets are best built on macOS.

### macOS (build macCatalyst only)

```bash
# Build for Mac Catalyst (MUST specify framework on macOS)
dotnet build -f net10.0-maccatalyst

# Run on macOS
dotnet run -f net10.0-maccatalyst
```

> **Note**: Running `dotnet build` without `-f` will fail on macOS because the Windows SDK tools (XamlCompiler.exe) cannot execute on non-Windows systems.

### Windows (can build both targets)

```bash
# Build for Windows
dotnet build -f net10.0-windows10.0.19041.0

# Build for macCatalyst (for deployment to Mac)
dotnet build -f net10.0-maccatalyst

# Build both
dotnet build

# Run on Windows
dotnet run -f net10.0-windows10.0.19041.0
```

## Architecture

### UI Framework
- **.NET MAUI** - Cross-platform UI framework
- **SkiaSharp** - 2D graphics for slice rendering
- **Silk.NET** - GPU-accelerated 3D rendering via OpenGL/Vulkan

### MVVM Pattern
- **CommunityToolkit.Mvvm** - Source generators for ViewModels
- **CommunityToolkit.Maui** - MAUI community extensions

### Project Structure

```
Lumeon.Desktop/
├── App.xaml(.cs)           # Application entry point
├── MauiProgram.cs          # MAUI configuration & DI
├── Converters/             # Value converters
├── Platforms/
│   ├── MacCatalyst/        # macOS-specific code
│   └── Windows/            # Windows-specific code
├── Resources/
│   ├── AppIcon/            # Application icons
│   ├── Splash/             # Splash screen
│   └── Styles/             # Colors and styles
├── Services/
│   ├── DialogService.cs    # File/folder dialogs
│   └── OpenGLVolumeRenderer.cs  # GPU 3D rendering
├── ViewModels/
│   ├── MainViewModel.cs
│   ├── DicomViewerViewModel.cs
│   └── Volume3DViewModel.cs
└── Views/
    ├── MainPage.xaml(.cs)
    ├── DicomViewerView.xaml(.cs)
    └── Volume3DView.xaml(.cs)
```

## Features

- **DICOM Loading**: Load CT scan series from folder
- **2D Slice Viewer**: Navigate through axial slices with windowing
- **3D Reconstruction**: Real-time mesh rendering with GPU acceleration
- **AI Analysis**: Integration with Pillar-0 backend for CT analysis
- **Findings Report**: Display AI-detected findings and severity

## Dependencies

| Package | Purpose |
|---------|---------|
| `SkiaSharp.Views.Maui.Controls` | 2D graphics rendering |
| `Silk.NET.OpenGL` | OpenGL bindings |
| `Silk.NET.Windowing` | Window management |
| `CommunityToolkit.Mvvm` | MVVM source generators |
| `CommunityToolkit.Maui` | MAUI extensions |
| `fo-dicom` | DICOM file parsing |
| `Polly` | HTTP resilience |

## Known Limitations

1. **macOS OpenGL**: Apple has deprecated OpenGL. Future versions may use MoltenVK for Vulkan-to-Metal translation.
2. **Workload Installation**: MAUI workloads require administrator privileges to install.
