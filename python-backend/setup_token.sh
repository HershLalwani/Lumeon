#!/bin/bash

echo "========================================="
echo "  Lumeon - Pillar-0 Token Setup"
echo "========================================="
echo ""

# Check if .env already exists
if [ -f .env ]; then
    echo "⚠️  .env file already exists."
    read -p "Do you want to update it? (y/n): " -n 1 -r
    echo ""
    if [[ ! $REPLY =~ ^[Yy]$ ]]; then
        echo "Setup cancelled."
        exit 0
    fi
fi

# Copy example if it doesn't exist
if [ ! -f .env ]; then
    if [ -f .env.example ]; then
        cp .env.example .env
        echo "✓ Created .env from .env.example"
    else
        # Create minimal .env
        cat > .env << 'ENVEOF'
# Lumeon Backend Configuration
HF_TOKEN=
PILLAR_MODEL_NAME=YalaLab/Pillar0-ChestCT
USE_GPU=true
ENVEOF
        echo "✓ Created new .env file"
    fi
fi

echo ""
echo "To use Pillar-0, you need a HuggingFace token:"
echo "1. Visit: https://huggingface.co/settings/tokens"
echo "2. Create a token with 'Read' access"
echo "3. Request model access at: https://huggingface.co/YalaLab/Pillar0-ChestCT"
echo ""
read -p "Enter your HuggingFace token (or press Enter to skip): " hf_token

if [ -n "$hf_token" ]; then
    # Update or add HF_TOKEN in .env
    if grep -q "^HF_TOKEN=" .env; then
        # Replace existing token (macOS compatible)
        sed -i '' "s|^HF_TOKEN=.*|HF_TOKEN=$hf_token|" .env
    else
        # Add token
        echo "HF_TOKEN=$hf_token" >> .env
    fi
    echo "✓ HuggingFace token saved to .env"
else
    echo "⚠️  No token provided. Backend will run in mock mode."
fi

echo ""
echo "========================================="
echo "Setup complete!"
echo ""
echo "Next steps:"
echo "1. Request access: https://huggingface.co/YalaLab/Pillar0-ChestCT"
echo "2. Read setup guide: cat PILLAR0_SETUP.md"
echo "3. Start backend: uvicorn app.main:app --reload --port 8000"
echo "========================================="
