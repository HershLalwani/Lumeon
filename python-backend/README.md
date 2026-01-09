# Lumeon Python Backend

AI-powered tumor detection backend using Pillar-0 radiology model.

## Setup

### 1. Create Virtual Environment
```bash
python3 -m venv venv
source venv/bin/activate  # On Windows: venv\Scripts\activate
```

### 2. Install Dependencies
```bash
pip install -r requirements.txt
```

### 3. Download Pillar-0 Model

**Option 1: Using Hugging Face CLI (Recommended)**
```bash
pip install huggingface_hub[cli]
huggingface-cli login  # Get token from https://huggingface.co/settings/tokens
huggingface-cli download YalaLab/Pillar0-ChestCT --local-dir ./models/pillar0/chest-ct
```

**Option 2: Automatic Download**
The model will be downloaded automatically on first run (requires HF_TOKEN in .env).

### 4. Configure Environment
```bash
cp .env.example .env
# Edit .env with your configuration
```

### 5. Run Backend
```bash
uvicorn app.main:app --reload --port 8000
```

## API Documentation

Once running, visit:
- Swagger UI: http://localhost:8000/docs
- ReDoc: http://localhost:8000/redoc

## Endpoints

- `POST /api/v1/analysis/analyze` - Analyze CT scan for tumors
- `GET /api/v1/health` - Health check

## Available Pillar-0 Models

- **Chest CT**: YalaLab/Pillar0-ChestCT
- **Abdomen CT**: YalaLab/Pillar0-AbdomenCT
- **Head CT**: YalaLab/Pillar0-HeadCT
- **Breast MRI**: YalaLab/Pillar0-BreastMRI

## System Requirements

**Minimum**:
- Python 3.10+
- 8GB RAM
- 20GB storage

**Recommended**:
- Python 3.10+
- 16GB RAM
- NVIDIA GPU with 8GB+ VRAM (CUDA 11.8+)
- 50GB SSD storage
