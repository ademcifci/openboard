# Builds Release and packs a portable zip for distribution/winget.
param(
    [string]$Version = "0.0.0-local"
)

$ErrorActionPreference = "Stop"
$here = $PSScriptRoot
$dist = Join-Path $here "dist"
$stage = Join-Path $dist "OpenBoard-$Version-win-x64"

& (Join-Path $here "build.ps1")
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$outRoot = Join-Path $here "OpenBoard.Win\bin\x64\Release\net8.0-windows10.0.26100.0\win-x64"
# The exe is normally right in the output folder; fall back to a subfolder in case the layout changes.
$appDir = if (Test-Path (Join-Path $outRoot "OpenBoard.Win.exe")) {
    Get-Item -LiteralPath $outRoot
} else {
    Get-ChildItem -Path $outRoot -Recurse -Directory | Where-Object {
        Test-Path (Join-Path $_.FullName "OpenBoard.Win.exe")
    } | Select-Object -First 1
}
if (-not $appDir) {
    throw "Release build output not found under $outRoot"
}

if (Test-Path $stage) {
    Remove-Item -Recurse -Force $stage
}
New-Item -ItemType Directory -Force -Path $stage | Out-Null
Copy-Item -Path (Join-Path $appDir.FullName "*") -Destination $stage -Recurse -Force

$zip = Join-Path $dist "OpenBoard-$Version-win-x64.zip"
if (Test-Path $zip) { Remove-Item -Force $zip }
Compress-Archive -Path $stage -DestinationPath $zip -CompressionLevel Optimal

Write-Host "Created $zip"
Write-Host "For winget: see dist/winget/OpenBoard.Wininstaller.yaml (update version and SHA256)"