$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src\UCapture\UCapture.csproj'
& (Join-Path $PSScriptRoot 'prepare-ocr.ps1')
dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o (Join-Path $root 'dist\win-x64')
if ($LASTEXITCODE -ne 0) { throw '빌드 실패' }
Write-Host "완료: $root\dist\win-x64\UCapture.exe"
