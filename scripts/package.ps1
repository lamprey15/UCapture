$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    [xml]$project = Get-Content 'src/UCapture/UCapture.csproj'
    $version = [string]$project.Project.PropertyGroup.Version
    if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'A stable major.minor.patch version is required.' }
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'Velopack tool restore failed' }
    dotnet vpk pack --delta none --framework vcredist145-x64 --packId lamprey15.UCapture --packTitle 'u캡처' --shortcuts Desktop,StartMenuRoot --packVersion $version --packDir ./dist/win-x64 --mainExe UCapture.exe --icon ./src/UCapture/Assets/UCapture.ico --outputDir ./Releases
    if ($LASTEXITCODE -ne 0) { throw 'Installer packaging failed' }
} finally { Pop-Location }
