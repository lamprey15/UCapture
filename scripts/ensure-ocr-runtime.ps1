$ErrorActionPreference = 'Stop'
# CI only: prepare the official native dependency before published/installed runtime tests.
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'Use the normal installer on user PCs.' }
$installed = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64' -ErrorAction SilentlyContinue
if ($null -ne $installed -and $installed.Installed -eq 1 -and ([version]$installed.Version.TrimStart('v')) -ge [version]'14.50.35719') { return }
$path = Join-Path $env:TEMP ('UCapture-vcredist-' + [Guid]::NewGuid().ToString('N') + '.exe')
try {
    Invoke-WebRequest 'https://aka.ms/vs/18/release/vc_redist.x64.exe' -OutFile $path
    $signature = Get-AuthenticodeSignature $path
    if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation') { throw 'Microsoft runtime signature verification failed' }
    $process = Start-Process $path -ArgumentList '/install','/quiet','/norestart' -Wait -PassThru
    if ($process.ExitCode -notin @(0,3010,1638)) { throw "Native runtime install failed: $($process.ExitCode)" }
} finally { Remove-Item $path -Force -ErrorAction SilentlyContinue }
