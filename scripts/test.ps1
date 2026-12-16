$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
dotnet run --project (Join-Path $root 'tests\SmokeTests.csproj') -c Release
if ($LASTEXITCODE -ne 0) { throw 'Windows smoke tests failed' }
