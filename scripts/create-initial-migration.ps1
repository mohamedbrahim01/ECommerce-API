# Creates the first EF Core migration (PowerShell). Requires: dotnet tool install --global dotnet-ef
$ErrorActionPreference = "Stop"
Set-Location (Join-Path $PSScriptRoot "..")

dotnet ef migrations add InitialCreate `
  --project src/ECommerce.Infrastructure `
  --startup-project src/ECommerce.Api `
  --output-dir Data/Migrations
