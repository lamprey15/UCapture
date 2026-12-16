param(
    [string]$Executable = '',
    [ValidatePattern('^[A-Za-z0-9-]+$')][string]$ReportName = 'runtime'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$exe = if ($Executable) { $Executable } else { Join-Path $root 'dist\win-x64\UCapture.exe' }
$output = Join-Path (Join-Path $root 'validation') $ReportName
New-Item -ItemType Directory -Force -Path $output | Out-Null
$process = Start-Process -FilePath $exe -ArgumentList @('--smoke-test', '--smoke-output', ('"{0}"' -f $output)) -PassThru
if (-not $process.WaitForExit(90000)) {
    $process.Kill()
    throw 'Published application runtime test timed out after 90 seconds.'
}
$resultPath = Join-Path $output 'runtime-results.json'
if (-not (Test-Path $resultPath)) { throw 'Application did not write a runtime report.' }
Get-Content $resultPath
$result = Get-Content $resultPath -Raw | ConvertFrom-Json
if ($process.ExitCode -ne 0 -or $result.Overall -ne 'passed') {
    throw 'Published application runtime validation failed. See runtime-results.json.'
}
