FROM python:3.9-slim
WORKDIR /app
ENV PYTHONDONTWRITEBYTECODE=1
COPY requirements.txt .
RUN python -m pip install --no-cache-dir -r requirements.txt
COPY backend/ ./backend/
COPY simulator/ ./simulator/
COPY SPEC.md .
CMD ["uvicorn", "backend.main:app", "--host", "0.0.0.0", "--port", "8000"]
