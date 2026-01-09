# Pillar-0 Model Setup Guide

This guide explains how to properly set up and use the Pillar-0 model for Lumeon.

## Understanding Pillar-0

**Pillar-0 is NOT a standard HuggingFace model**. It's a specialized vision-language model with:
- **Atlas Vision Encoder**: Custom 3D volumetric backbone
- **Qwen3-Embedding-8B**: Text encoder for clinical findings
- **RAVE**: Radiology Vision Engine for preprocessing

## Current Status

🟡 **Mock Mode Active**: The backend currently uses simulated inference results.

## Setup Steps

### Step 1: Get Access to Pillar-0

1. **Request Model Access**:
   - Visit: https://huggingface.co/YalaLab/Pillar0-ChestCT
   - Click "Request Access"
   - Provide your use case (e.g., "Research/Educational medical imaging analysis")
   - Wait for approval (usually 1-24 hours)

2. **Get HuggingFace Token**:
   ```bash
   # Visit: https://huggingface.co/settings/tokens
   # Create a new token with "Read" access
   # Copy the token (starts with "hf_...")
   ```

3. **Configure Token**:
   ```bash
   cd /Users/hersh/PersonalProjects/Lumeon/python-backend
   cp .env.example .env
   nano .env  # or use your preferred editor
   ```

   Add your token:
   ```env
   HF_TOKEN=hf_YourActualTokenHere123456789
   ```

### Step 2: Install RAVE (Radiology Vision Engine)

RAVE is required for preprocessing CT scans:

```bash
# Install using uv (recommended by YalaLab)
curl -LsSf https://astral.sh/uv/install.sh | sh
export PATH="$HOME/.local/bin:$PATH"

# Clone and install RAVE
git clone https://github.com/YalaLab/rave.git
cd rave
uv sync
source .venv/bin/activate
pip install -e .

# Verify installation
python -c "import rve; print(rve.__version__)"
```

### Step 3: Get Pillar-0 Model Loading Code

The actual model loading code is in the YalaLab repositories:

```bash
# Clone the finetune repository
git clone https://github.com/YalaLab/pillar-finetune.git
cd pillar-finetune

# Explore the model loading code
ls -la pillar/models/  # Model definitions
ls -la scripts/       # Inference scripts
```

Key files to examine:
- `pillar/models/pillar_model.py` - Model architecture
- `pillar/data/` - Data loading and preprocessing
- `scripts/validate.sh` - Inference examples

### Step 4: Integrate Model Loading

Update `app/services/pillar_service.py` with the actual loading code.

Example pattern (pseudocode - adapt from pillar-finetune):

```python
# In pillar_service.py

from pillar.models import PillarModel  # From pillar-finetune
import rve  # RAVE engine

def load_model(self) -> bool:
    """Load Pillar-0 model"""
    try:
        # Load the model
        self.model = PillarModel.from_pretrained(
            settings.pillar_model_name,
            token=settings.hf_token,
            cache_dir=settings.pillar_model_path
        )
        
        self.model.to(self.device)
        self.model.eval()
        
        return True
    except Exception as e:
        logger.error(f"Failed to load: {e}")
        return False

async def run_inference(self, volume: np.ndarray):
    """Run actual inference"""
    # 1. Preprocess with RAVE
    processed = rve.preprocess_ct(volume, modality='CT')
    
    # 2. Convert to tensor
    volume_tensor = torch.from_numpy(processed).to(self.device)
    
    # 3. Run inference
    with torch.no_grad():
        outputs = self.model(volume_tensor)
    
    # 4. Extract finding scores
    finding_scores = outputs.finding_scores.cpu().numpy().tolist()
    
    return {
        "finding_scores": finding_scores,
        "total_findings": 366
    }
```

### Step 5: Test the Setup

```bash
# Start the backend
cd /Users/hersh/PersonalProjects/Lumeon/python-backend
source venv/bin/activate
uvicorn app.main:app --reload --port 8000
```

Check the logs for:
```
✓ Pillar-0 model loaded successfully
✓ GPU available: <your GPU name>
```

Test the health endpoint:
```bash
curl http://localhost:8000/api/v1/health
```

Expected response (when model is loaded):
```json
{
  "status": "healthy",
  "model_loaded": true,
  "gpu_available": true,
  "mode": "real"
}
```

## Alternative: Contact YalaLab

If you need help with model integration:

1. **GitHub Issues**: https://github.com/YalaLab/pillar-finetune/issues
2. **Paper Authors**: Check the Pillar-0 paper for contact information
3. **HuggingFace Discussion**: https://huggingface.co/YalaLab/Pillar0-ChestCT/discussions

## Current Mock Mode

For development and testing, the backend works in mock mode:
- ✅ Full API functionality
- ✅ Realistic finding scores
- ✅ Report generation
- ❌ No actual AI inference

Mock mode is sufficient for:
- UI development
- API testing
- Workflow validation
- Demo purposes

## Resources

- **Pillar-0 Model**: https://huggingface.co/YalaLab/Pillar0-ChestCT
- **RAVE Engine**: https://github.com/YalaLab/rave
- **Pretrain Code**: https://github.com/YalaLab/pillar-pretrain
- **Finetune Code**: https://github.com/YalaLab/pillar-finetune
- **Paper**: "Pillar-0: A New Frontier for Radiology Foundation Models"
- **Website**: https://yalalab.github.io/pillar-0/

## Troubleshooting

### Error: "Access denied to model"
- **Solution**: Request access on HuggingFace and wait for approval

### Error: "Invalid token"
- **Solution**: Check your `.env` file has the correct `HF_TOKEN`
- Verify: `cat .env | grep HF_TOKEN`

### Error: "No module named 'rve'"
- **Solution**: Install RAVE: `pip install git+https://github.com/YalaLab/rave.git`

### Error: "No module named 'pillar'"
- **Solution**: Clone pillar-finetune and add it to your Python path
- Or: Copy the `/pillar` directory to your backend

### Model downloading is slow
- **Normal**: Models are several GB in size
- **Cache location**: `~/.cache/huggingface/hub/`

## Security Notes

- ✅ `.env` file is in `.gitignore`
- ⚠️ Never commit your HF token
- ⚠️ Regenerate token if exposed
- ✅ Token only needs "Read" access

---

**Need Help?** Create an issue in the Lumeon repository or consult the YalaLab documentation.
