[CmdletBinding()]
param([switch]$NoBuild)

$ErrorActionPreference = 'Stop'
$taskProjectRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'Use-LocalEnvironment.ps1')

# PostgreSQL is provided by Docker Desktop. Resolve Compose from this script,
# so launching from another directory cannot select a different project.
docker compose --project-directory $taskProjectRoot --file (Join-Path $taskProjectRoot 'compose.yaml') up -d --wait --wait-timeout 90 db
if ($LASTEXITCODE -ne 0) {
    throw 'The Docker PostgreSQL service could not become ready. Check that Docker Desktop is running with its Linux engine.'
}

if (-not $NoBuild) {
    dotnet restore (Join-Path $taskProjectRoot 'MadnessKitchen.slnx') --locked-mode -m:1
    if ($LASTEXITCODE -ne 0) { throw 'Dependency restore failed.' }
    dotnet build (Join-Path $taskProjectRoot 'MadnessKitchen.slnx') --no-restore -m:1
    if ($LASTEXITCODE -ne 0) { throw 'Application build failed. Stop any running app from this checkout before rebuilding.' }
}

# Migrations, seeding, and administrator provisioning remain explicit commands.
dotnet run --project (Join-Path $taskProjectRoot 'src/MadnessKitchen.Web') --no-build --no-launch-profile --urls http://localhost:5150
if ($LASTEXITCODE -ne 0) { throw 'The development application stopped with an error.' }
