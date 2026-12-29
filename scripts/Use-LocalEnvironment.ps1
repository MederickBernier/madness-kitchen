# Dot-source from the repository root: . ./scripts/Use-LocalEnvironment.ps1
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path -Parent $PSScriptRoot
$taskEnvFile = Join-Path $taskRoot '.env'
if (-not (Test-Path -LiteralPath $taskEnvFile)) {
    $taskPassword = [Guid]::NewGuid().ToString('N')
    Set-Content -LiteralPath $taskEnvFile -Value "POSTGRES_PASSWORD=$taskPassword"
}
$taskPasswordLine = Get-Content -LiteralPath $taskEnvFile | Where-Object { $_.StartsWith('POSTGRES_PASSWORD=') } | Select-Object -First 1
if (-not $taskPasswordLine) { throw 'The ignored .env file needs POSTGRES_PASSWORD.' }
$taskPassword = $taskPasswordLine.Substring('POSTGRES_PASSWORD='.Length)
if ($taskPassword.Contains(';') -or $taskPassword.Contains('"') -or $taskPassword.Contains("'")) { throw 'For this local helper use a generated alphanumeric database password.' }
# Compose gives shell variables precedence over .env. Keep the container and
# application on the same ignored local password even in an existing shell.
$env:POSTGRES_PASSWORD = $taskPassword
$env:ConnectionStrings__Kitchen = "Host=127.0.0.1;Port=54329;Database=madness_kitchen_dev;Username=madness;Password=$taskPassword"
$env:KITCHEN_TEST_CONNECTION = "Host=127.0.0.1;Port=54329;Database=madness_kitchen_test;Username=madness;Password=$taskPassword"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
Remove-Variable taskPassword, taskPasswordLine
