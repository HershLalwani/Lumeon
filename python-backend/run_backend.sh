#!/bin/bash
# Lumeon Backend Startup Script

echo "Starting Lumeon AI Backend..."

# Check if virtual environment exists
if [ ! -d "venv" ]; then
    echo "Virtual environment not found. Creating..."
    python3 -m venv venv
fi

# Activate virtual environment
source venv/bin/activate

# Check if dependencies are installed
if [ ! -f "venv/lib/python*/site-packages/fastapi" ]; then
    echo "Installing dependencies..."
    pip install -r requirements.txt
fi

# Start server
echo "Starting FastAPI server..."
uvicorn app.main:app --reload --port 8000 --host 0.0.0.0
