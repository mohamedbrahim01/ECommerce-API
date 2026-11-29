#!/usr/bin/env bash
# Creates the first EF Core migration inside ECommerce.Infrastructure/Data/Migrations.
# Needs the .NET 10 SDK and the dotnet-ef tool:  dotnet tool install --global dotnet-ef
# Does NOT need a running database or JWT settings (a design-time factory is used).
set -euo pipefail
cd "$(dirname "$0")/.."

dotnet ef migrations add InitialCreate \
  --project src/ECommerce.Infrastructure \
  --startup-project src/ECommerce.Api \
  --output-dir Data/Migrations

echo "Migration created. The API applies it automatically on startup (Database:MigrateOnStartup=true)."
