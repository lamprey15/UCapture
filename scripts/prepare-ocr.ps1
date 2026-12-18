$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$destination = Join-Path $root '.build/tessdata'
New-Item -ItemType Directory -Force $destination | Out-Null
# Official tessdata_fast, immutable commit and Git blob hashes. Only build-time networking.
$commit = '87416418657359cb625c412a48b6e1d6d41c29bd'
$models = @(
    @{ Name='eng.traineddata'; Size=4113088; Blob='bbef4675053b5b468cdb477053e28b1c698ba08e' },
    @{ Name='kor.traineddata'; Size=1677415; Blob='60986d44497689f3abace0b148199476d93292e1' }
)
foreach ($model in $models) {
    $path = Join-Path $destination $model.Name
    if (-not (Test-Path $path)) {
        Invoke-WebRequest -Uri "https://raw.githubusercontent.com/tesseract-ocr/tessdata_fast/$commit/$($model.Name)" -OutFile "$path.tmp"
        Move-Item "$path.tmp" $path -Force
    }
    $bytes = [IO.File]::ReadAllBytes($path)
    if ($bytes.Length -ne $model.Size) { throw "OCR model size mismatch: $($model.Name)" }
    $prefix = [Text.Encoding]::ASCII.GetBytes("blob $($bytes.Length)" + [char]0)
    $hash = [Convert]::ToHexString([Security.Cryptography.SHA1]::HashData([byte[]]($prefix + $bytes))).ToLowerInvariant()
    if ($hash -ne $model.Blob) { throw "OCR model integrity mismatch: $($model.Name)" }
    Write-Host "Verified official OCR model: $($model.Name)"
}
