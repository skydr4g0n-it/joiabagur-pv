# jpv-ai slice B — enrich + health only (context: ai-service/)
FROM python:3.11-slim-bookworm AS build

COPY --from=ghcr.io/astral-sh/uv:0.11.7 /uv /uvx /bin/

WORKDIR /app

ENV UV_COMPILE_BYTECODE=1 \
    UV_LINK_MODE=copy

COPY pyproject.toml README.md ./
COPY src ./src

RUN uv sync --no-dev --no-editable

FROM python:3.11-slim-bookworm AS final

WORKDIR /app

ENV PATH="/app/.venv/bin:$PATH" \
    PYTHONDONTWRITEBYTECODE=1 \
    PYTHONUNBUFFERED=1

RUN groupadd --system appuser && useradd --system --gid appuser --home-dir /app appuser

COPY --from=build --chown=appuser:appuser /app/.venv ./.venv
COPY --chown=appuser:appuser prompts ./prompts

USER appuser

EXPOSE 8000

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
    CMD ["python", "-c", "import urllib.request,sys; sys.exit(0 if urllib.request.urlopen('http://127.0.0.1:8000/health', timeout=3).status == 200 else 1)"]

CMD ["uvicorn", "jbg_ai.api.main:create_app", "--factory", "--host", "0.0.0.0", "--port", "8000"]