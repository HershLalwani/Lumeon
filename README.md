# Lumeon

Professional medical imaging desktop application with AI-powered tumor detection using the Pillar-0 radiology model.

## Features
- **2D CT Slice Viewer**: Scrollable Slice viewer of CT scans
- **3D CT Visualization**: Interactive wireframe rendering of CT scans
- **AI Tumor Detection**: Powered by Pillar-0, a state-of-the-art radiology foundation model
- **Tumor Highlighting**: Visual overlays showing detected tumor regions
- **Professional Reports**: AI-generated radiology reports with confidence scores
- **DICOM Support**: Full support for DICOM medical imaging format
- **HIPAA Compliant**: All processing is local - no cloud data transmission

## Project Structure

```
Lumeon/
├── src/                          # .NET Desktop Application
│   ├── Lumeon.sln          # Visual Studio Solution
│   ├── Lumeon.Desktop/     # WPF Application
│   ├── Lumeon.Core/        # Core Logic
│   ├── Lumeon.Api.Client/  # API Client
│   └── Lumeon.Tests/       # Unit Tests
│
├── python-backend/               # Python AI Backend
│   ├── app/                     # FastAPI Application
│   ├── models/                  # Pillar-0 Model Weights
│   ├── tests/                   # Backend Tests
│   └── requirements.txt         # Python Dependencies
│
├── docs/                         # Documentation
├── deployment/                   # Deployment Scripts
└── assets/                       # Sample Data & Resources
```

## Technology Stack

### Desktop Application (.NET)
- **Framework**: .NET 8 / C# 12
- **UI**: Avalonia UI with MVVM
- **3D Rendering**: Helix Toolkit
- **DICOM**: fo-dicom (Fellow Oak DICOM)
- **UI Theme**: Material Design

### Backend (Python)
- **Framework**: FastAPI
- **AI Model**: Pillar-0 (YalaLab)
- **Preprocessing**: RAVE framework
- **Deep Learning**: PyTorch
- **DICOM**: pydicom, SimpleITK

## Quick Start

### 1. Python Backend Setup

```bash
cd python-backend

# Create virtual environment
python3 -m venv venv
source venv/bin/activate  # Windows: venv\Scripts\activate

# Install dependencies
pip install -r requirements.txt

# Download Pillar-0 model
pip install huggingface_hub[cli]
huggingface-cli login  # Get token from https://huggingface.co/settings/tokens
huggingface-cli download YalaLab/Pillar0-HeadCT --local-dir ./models/pillar0/head-ct

# Configure environment
cp .env.example .env
# Edit .env with your settings

# Run backend
uvicorn app.main:app --reload --port 8000
```

### 2. Desktop Application Setup

**Note:** WPF requires Windows. For development on macOS/Linux, consider using Avalonia UI or develop on a Windows VM.

```bash
cd src

# Restore dependencies
dotnet restore

# Build solution
dotnet build

# Run desktop app (Windows only)
cd Lumeon.Desktop
dotnet run
```

## System Requirements

### Minimum
- **OS**: Windows
- **CPU**: Intel Core i5 or equivalent
- **RAM**: 8 GB
- **Storage**: 20 GB
- **GPU**: Not required (CPU inference supported)

### Recommended
- **OS**: Windows
- **CPU**: Intel Core i7 or AMD Ryzen 7
- **RAM**: 16 GB
- **GPU**: NVIDIA GPU with 8GB+ VRAM (CUDA 11.8+)
- **Storage**: 50 GB SSD

## Development Status

Python:
- [x] Python backend structure
- [x] FastAPI endpoints (health, analyze)
- [ ] Pillar-0 integration service
- [x] DICOM preprocessing (RAVE)
- [ ] Report generation

.Net:
- [x] .NET Desktop application
- [x] DICOM processing services
- [x] 2D Slice Visualization
- [ ] 3D visualization (Helix Toolkit)
- [ ] MVVM ViewModels
- [ ] End-to-end integration
- [ ] Testing & deployment

### Main Endpoints

- `GET /` - Root information
- `GET /api/v1/health` - Health check
- `POST /api/v1/analysis/analyze` - Analyze CT scan (upload DICOM files)

## Important Disclaimer

**This application is for research and educational purposes only.**

- All AI-generated findings must be validated by qualified radiologists
- Not approved for clinical diagnosis or treatment decisions
- Intended for research, education, and development purposes
- Healthcare providers should follow established clinical protocols

## Resources

- **Pillar-0 Models**: https://huggingface.co/collections/YalaLab/pillar-0
- **Research Paper**: https://arxiv.org/abs/2511.17803
- **RAVE Framework**: https://github.com/YalaLab/rave
- **Sample DICOM Data**: https://www.cancerimagingarchive.net/

## License

[Specify your license here]

## Contributing

Contributions are welcome!

Pillar-0:
title   = {Pillar-0: A New Frontier for Radiology Foundation Models},
author  = {Agrawal, Kumar Krishna and Liu, Longchao and Lian, Long and Nercessian, Michael and Harguindeguy, Natalia and Wu, Yufu and Mikhael, Peter and Lin, Gigin and Sequist, Lecia V. and Fintelmann, Florian and Darrell, Trevor and Bai, Yutong and Chung, Maggie and Yala, Adam},
journal={arXiv preprint arXiv:2511.17803},
year={2025}
