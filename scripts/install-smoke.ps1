$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') {
    throw 'Run this installer test on an isolated GitHub Windows runner.'
}
$root = Split-Path $PSScriptRoot -Parent
$report = Join-Path $root 'validation\installer'
New-Item -ItemType Directory -Force -Path $report | Out-Null
$installers = @(Get-ChildItem (Join-Path $root 'Releases') -Filter '*Setup.exe')
if ($installers.Count -ne 1) { throw 'Expected exactly one generated Setup.exe.' }
$installRoot = Join-Path $env:TEMP ('UCapture-install-' + [Guid]::NewGuid().ToString('N'))
$log = Join-Path $report 'install.log'
$setup = Start-Process -FilePath $installers[0].FullName -ArgumentList @(
    '--silent', '--installto', ('"{0}"' -f $installRoot), '--log', ('"{0}"' -f $log)
) -PassThru
if (-not $setup.WaitForExit(120000)) {
    $setup.Kill()
    throw 'Installer test timed out.'
}
if ($setup.ExitCode -ne 0) { throw "Installer failed: exit $($setup.ExitCode)." }
$exe = Join-Path $installRoot 'current\UCapture.exe'
if (-not (Test-Path $exe)) { throw 'Installed executable was not found.' }
$desktop = [Environment]::GetFolderPath('DesktopDirectory')
$programs = [Environment]::GetFolderPath('Programs')
$shell = New-Object -ComObject WScript.Shell
foreach ($folder in @($desktop, $programs)) {
    $path = Join-Path $folder 'u캡처.lnk'
    if (-not (Test-Path $path)) { throw "Installer did not create shortcut: $path" }
    $link = $shell.CreateShortcut($path)
    if (-not $link.TargetPath.StartsWith($installRoot, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Shortcut points outside the test installation: $path"
    }
}
@{ Install = 'passed'; DesktopShortcut = 'passed'; StartMenuShortcut = 'passed' } |
    ConvertTo-Json | Set-Content -Encoding utf8 (Join-Path $report 'installer-results.json')
& (Join-Path $PSScriptRoot 'ui-smoke.ps1') -Executable $exe -ReportName 'installed-runtime'
