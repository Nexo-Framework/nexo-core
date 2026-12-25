#!/bin/sh
# Ricompila tutto (serve .NET SDK; per la NUI anche Node). Su Windows gli stessi comandi valgono in PowerShell.
set -e
cd "$(dirname "$0")"
for p in src/*/*/*.csproj; do dotnet build "$p" -c Release -v q --nologo; done
(cd web && npm ci --no-fund --no-audit && npm run build)
