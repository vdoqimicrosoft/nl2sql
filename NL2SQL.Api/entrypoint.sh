#!/bin/bash
# ──────────────────────────────────────────────────────────────
# entrypoint.sh — Application bootstrapper (OPS-004, OPS-005)
#
# Supports:
#   - Waiting for PostgreSQL to become available before starting
#   - Applying database migrations (placeholder)
#   - Pulling configuration from environment variables:
#       ANTHROPIC_API_KEY, ANTHROPIC_URL, ANTHROPIC_MODEL
#       POSTGRES_HOST, POSTGRES_DB, POSTGRES_USER, POSTGRES_PASSWORD
#       ASPNETCORE_ENVIRONMENT
# ──────────────────────────────────────────────────────────────
set -euo pipefail

# ── Wait for PostgreSQL (DB-004: connection health check) ─────
POSTGRES_HOST="${POSTGRES_HOST:-localhost}"
POSTGRES_PORT="${POSTGRES_PORT:-5432}"
DB_READY=false

echo "[entrypoint] Waiting for PostgreSQL at ${POSTGRES_HOST}:${POSTGRES_PORT}..."

for i in {1..30}; do
    if (echo > /dev/tcp/${POSTGRES_HOST}/${POSTGRES_PORT}) 2>/dev/null; then
        DB_READY=true
        echo "[entrypoint] PostgreSQL is ready."
        break
    fi
    echo "[entrypoint] PostgreSQL not ready (attempt ${i}/30). Sleeping 2s..."
    sleep 2
done

if [ "${DB_READY}" = "false" ]; then
    echo "[entrypoint] WARNING: PostgreSQL not reachable after 60s. Starting anyway (DB may be unavailable)..."
fi

# ── Run database migrations (placeholder — extend as needed) ─
# TODO: Add migration tool (e.g. Flyway, DbUp, or EF migrations)
# dotnet NL2SQL.Api.dll --migrate

# ── Log environment (mask secrets) ────────────────────────────
echo "[entrypoint] ANTHROPIC_API_KEY set: ${ANTHROPIC_API_KEY:+yes (masked)}"
echo "[entrypoint] ASPNETCORE_ENVIRONMENT: ${ASPNETCORE_ENVIRONMENT:-Production}"

# ── Launch application ───────────────────────────────────────
echo "[entrypoint] Starting NL2SQL API..."
exec dotnet NL2SQL.Api.dll
