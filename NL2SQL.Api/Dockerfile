# syntax=docker/dockerfile:1
# ──────────────────────────────────────────────────────────────
# Multi-stage Dockerfile for NL2SQL API
# Stage 1: Build
# Stage 2: Runtime
# ──────────────────────────────────────────────────────────────

# ── Build stage ──────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy sln and project files first (layer-caching optimisation)
COPY NL2SQL.sln .
COPY NL2SQL.Core/NL2SQL.Core.csproj    NL2SQL.Core/NL2SQL.Core.csproj
COPY NL2SQL.Infrastructure/NL2SQL.Infrastructure.csproj  NL2SQL.Infrastructure/NL2SQL.Infrastructure.csproj
COPY NL2SQL.Api/NL2SQL.Api.csproj       NL2SQL.Api/NL2SQL.Api.csproj
COPY NL2SQL.Tests/NL2SQL.Tests.csproj  NL2SQL.Tests/NL2SQL.Tests.csproj

# Restore packages
RUN dotnet restore

# Copy source code
COPY . .

# Build in Release mode
RUN dotnet publish NL2SQL.Api/NL2SQL.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

# ── Runtime stage ────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Create non-root user for security
RUN groupadd --gid 1000 nl2sql && \
    useradd  --uid 1000 --gid nl2sql --shell /bin/bash nl2sql

# Copy published output
COPY --from=build /app/publish .
# Copy entrypoint
COPY NL2SQL.Api/entrypoint.sh .

# Expose HTTP port
EXPOSE 8080

# Make entrypoint.sh executable and run as non-root user
RUN chmod 755 entrypoint.sh
USER nl2sql

# Health-check (OPS-002: Kubernetes readiness/liveness probe)
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["./entrypoint.sh"]
