$ErrorActionPreference = 'Stop'
$taskExists = docker compose exec -T db psql -U madness -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname = 'madness_kitchen_test'"
if ($LASTEXITCODE -ne 0) { throw 'Unable to inspect the local Compose database.' }
if (($taskExists | Out-String).Trim() -ne '1') {
    docker compose exec -T db createdb -U madness madness_kitchen_test
    if ($LASTEXITCODE -ne 0) { throw 'Unable to create the local test database.' }
}
Write-Output 'Local test database is ready. No database was reset.'
