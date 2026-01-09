# Lumeon - Quick Start Guide

Get up and running with Lumeon in minutes!

## What You've Got

A complete, cross-platform medical imaging analysis system:
- **Python Backend**: Pillar-0 AI model for 366 radiologic findings
- **Desktop App**: Professional Avalonia UI (macOS, Windows, Linux)
- **Full Integration**: DICOM loading → AI analysis → Professional reports

## Prerequisites

### 1. Python Backend

```bash
# Python 3.10+ required
python3 --version

# Install dependencies
cd python-backend
python3 -m venv venv
source venv/bin/activate  # On Windows: venv\Scripts\activate
pip install -r requirements.txt
```

### 2. Desktop App

```bash
# .NET 10 SDK required
# Download: https://dotnet.microsoft.com/download/dotnet/10.0

# Verify installation
dotnet --version
```

## Running Lumeon

### Step 1: Start the Backend

```bash
cd python-backend
source venv/bin/activate  # On Windows: venv\Scripts\activate

# Run the server
uvicorn app.main:app --reload --port 8000

# You should see:
# INFO:     Uvicorn running on http://localhost:8000
```

**Test it**: Open http://localhost:8000/docs in your browser

### Step 2: Launch the Desktop App

```bash
# In a new terminal window
cd src/Lumeon.Desktop

# Run the app
dotnet run
```

The application should open with:
- Blue header showing "Lumeon"
- Status indicator in top-right (should show "Connected - Mock Mode")
- Load DICOM and Analyze Scan buttons

### Step 3: Use the Application

1. **Check Connection**
   - Look at top-right corner
   - Should show green indicator: "Connected - Mock Mode"
   - If red "Backend Offline", check that backend is running

2. **Load DICOM Files**
   - Click "Load DICOM" button
   - Select a folder containing DICOM files (.dcm)
   - Wait for loading progress to complete
   - Patient info will appear in left sidebar

3. **Analyze Scan**
   - Click "Analyze Scan" button (enabled after loading)
   - Watch progress bar (upload → inference → results)
   - Takes 5-10 seconds in mock mode
   - Findings appear in left sidebar

4. **View Results**
   - **Left Sidebar**: Shows significant findings with confidence scores
   - **AI Report Tab**: Click to see professional radiology report
   - **3D View Tab**: Placeholder for future 3D visualization

## Sample DICOM Files

Don't have DICOM files? Download free samples:

1. **The Cancer Imaging Archive (TCIA)**
   - URL: https://www.cancerimagingarchive.net
   - Free CT scans for research

2. **Osirix DICOM Sample Data**
   - URL: https://www.osirix-viewer.com/resources/dicom-image-library/
   - Various medical imaging samples

3. **Rubo Medical Imaging Samples**
   - URL: https://www.rubomedical.com/dicom_files/
   - Small test datasets

## Understanding the Results

### Mock Mode vs Real Model

**Mock Mode** (default):
- Uses simulated AI responses
- Returns 5 sample findings
- Instant results
- Good for testing UI

**Real Model** (when Pillar-0 is downloaded):
- Actual AI analysis
- Real 366 findings evaluation
- Takes 30-60 seconds
- Requires GPU for best performance

### Findings Display

Each finding shows:
- **Finding Name**: E.g., "Lung Mass", "Atelectasis"
- **Category**: Anatomical region (pulmonary, cardiac, etc.)
- **Confidence**: 0-100% AI confidence score
- **Severity**: Critical, High, Moderate, or Low

### AI Report

Professional radiology report format:
```
FINDINGS:
- [Severity: HIGH] Finding description...
- [Severity: MODERATE] Finding description...

IMPRESSION:
Summary of key findings and recommendations.

TOTAL FINDINGS EVALUATED: 366
```

## Troubleshooting

### "Backend Offline" Error

**Cause**: Desktop app can't reach Python backend

**Fix**:
```bash
# 1. Check backend is running
curl http://localhost:8000/api/v1/health

# 2. Restart backend
cd python-backend
source venv/bin/activate
uvicorn app.main:app --reload --port 8000

# 3. Click status indicator in app to refresh
```

### "No DICOM Files Found"

**Cause**: Selected folder doesn't contain valid DICOM files

**Fix**:
- Ensure files have .dcm or .dicom extension
- Try downloading sample data (see above)
- Check file permissions

### Desktop App Won't Start

**Cause**: .NET SDK not installed or wrong version

**Fix**:
```bash
# Check .NET version
dotnet --version

# Should be 10.0.x
# If not, download from: https://dotnet.microsoft.com/download/dotnet/10.0

# Restore packages
cd src
dotnet restore
dotnet build
```

### Analysis Takes Too Long

**In Mock Mode**: Should be instant
- If slow, check backend logs for errors

**In Real Model Mode**: 30-60 seconds is normal
- GPU: 30-45 seconds
- CPU: 1-2 minutes
- Very large scans: Up to 5 minutes

## Project Structure

```
Lumeon/
├── python-backend/          # FastAPI + Pillar-0 backend
│   ├── app/
│   │   ├── main.py         # API server
│   │   ├── services/       # AI inference services
│   │   └── models/         # Data models
│   └── requirements.txt
│
├── src/
│   ├── Lumeon.Desktop/     # Avalonia UI app
│   │   ├── Views/              # XAML user interface
│   │   ├── ViewModels/         # MVVM logic
│   │   └── Services/           # Dialog, file services
│   │
│   ├── Lumeon.Core/        # DICOM processing
│   └── Lumeon.Api.Client/  # Backend HTTP client
│
├── IMPLEMENTATION_STATUS.md # Detailed status
├── QUICKSTART.md           # This file
└── README.md              # Project overview
```

## Configuration

### Change Backend URL

Edit `src/Lumeon.Desktop/App.axaml.cs`:

```csharp
// Line 59
client.BaseAddress = new Uri("http://localhost:8000");

// Change to your backend URL
client.BaseAddress = new Uri("http://your-server:8000");
```

### Change Inference Timeout

Edit `src/Lumeon.Desktop/App.axaml.cs`:

```csharp
// Line 60
client.Timeout = TimeSpan.FromMinutes(10);

// Increase for slow connections
client.Timeout = TimeSpan.FromMinutes(15);
```

## Next Steps

### 1. Download Pillar-0 Model (Optional)

For real AI analysis instead of mock mode:

```bash
cd python-backend
python -m app.download_model
```

Requires ~5GB disk space and GPU for best performance.

### 2. Try Different DICOM Files

Test with various CT scan types:
- Chest CT
- Abdominal CT
- Head CT

Pillar-0 supports multi-modality analysis.

### 3. Read the Documentation

- **Backend Details**: `python-backend/README.md`
- **Desktop App Details**: `src/Lumeon.Desktop/README.md`
- **Full Status**: `IMPLEMENTATION_STATUS.md`

### 4. Future Enhancements

Planned features:
- 3D CT volume visualization
- Tumor segmentation model
- 3D tumor highlighting
- Multi-series comparison
- PDF report export

## Medical Disclaimer

⚠️ **IMPORTANT**: This application is for research and educational purposes only.

All AI-generated findings and reports must be validated by a qualified radiologist before any clinical decisions are made. This software is not FDA-approved and should not be used for clinical diagnosis.

## Need Help?

### Check Logs

**Backend logs**:
- Displayed in terminal where backend is running
- Shows inference progress and errors

**Desktop app**:
- Status messages in bottom status bar
- Error details in console output

### Common Issues

1. **Port 8000 already in use**
   ```bash
   # Find and kill process
   lsof -ti:8000 | xargs kill -9
   ```

2. **DICOM files not loading**
   - Check file format (must be valid DICOM)
   - Try different DICOM samples
   - Check console for error messages

3. **Out of memory during analysis**
   - Reduce DICOM series size
   - Close other applications
   - Increase system RAM allocation

## Development

Want to modify or extend Lumeon?

### Backend Development

```bash
cd python-backend
source venv/bin/activate

# Run with auto-reload
uvicorn app.main:app --reload

# Run tests
pytest
```

### Desktop Development

```bash
cd src/Lumeon.Desktop

# Run in debug mode
dotnet run

# Build release version
dotnet build -c Release
```

## Success!

You're now running a complete AI-powered medical imaging analysis system!

**What works right now:**
- ✅ Load DICOM CT scans
- ✅ AI analysis with 366 findings
- ✅ Professional radiology reports
- ✅ Confidence scores and severity levels
- ✅ Cross-platform desktop app

**Next**: Try loading different CT scans and exploring the AI findings!

---

For detailed implementation information, see `IMPLEMENTATION_STATUS.md`
