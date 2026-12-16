$ErrorActionPreference = 'Stop'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue) -or -not ((dotnet --list-sdks) -match '^10\.')) {
    if (-not (Get-Command winget -ErrorAction SilentlyContinue)) { throw 'Microsoft App Installer(winget)를 먼저 설치하세요. https://aka.ms/getwinget' }
    winget install --id Microsoft.DotNet.SDK.10 --exact --source winget --accept-package-agreements --accept-source-agreements
    if ($LASTEXITCODE -ne 0) { throw '.NET SDK 설치 실패' }
    $env:Path = "$env:ProgramFiles\dotnet;$env:Path"
}
if (-not ((dotnet --list-sdks) -match '^10\.')) { throw '.NET 10 SDK를 찾을 수 없습니다. 터미널을 다시 열어 실행하세요.' }
& "$PSScriptRoot\build.ps1"
