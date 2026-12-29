$ErrorActionPreference = 'Stop'
$taskProjectRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'Use-LocalEnvironment.ps1')
$taskComposeFile = Join-Path $taskProjectRoot 'compose.yaml'
$taskExists = docker compose --project-directory $taskProjectRoot --file $taskComposeFile exec -T db psql -U madness -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname = 'madness_kitchen_test'"
if ($LASTEXITCODE -ne 0) { throw 'Unable to inspect the local Compose database.' }
if (($taskExists | Out-String).Trim() -ne '1') {
    docker compose --project-directory $taskProjectRoot --file $taskComposeFile exec -T db createdb -U madness madness_kitchen_test
    if ($LASTEXITCODE -ne 0) { throw 'Unable to create the local test database.' }
}
Write-Output 'Local test database is ready. No database was reset.'
