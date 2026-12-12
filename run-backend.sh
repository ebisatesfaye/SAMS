#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)"
exec dotnet run \
  --project "$ROOT_DIR/backend/SAMS.API/SAMS.API.csproj" \
  --launch-profile http
