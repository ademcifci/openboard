# Capture the OpenBoard window to compare UI (requires app running).
param(
    [string]$ProcessName = "OpenBoard.Win",
    [string]$OutDir = "$env:TEMP\OpenBoard-shots",
    [int]$Width = 0,
    [int]$Height = 0,
    [string]$Label = ""
)

$ErrorActionPreference = "Stop"
$toolDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$proj = Join-Path $toolDir "WinShot\WinShot.csproj"
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$base = if ($Label.Length -gt 0) { $Label } else { "openboard-{0:yyyyMMdd-HHmmss}" -f (Get-Date) }
$outFile = Join-Path $OutDir ("{0}.png" -f $base)
dotnet build $proj -c Release -v q | Out-Null
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$shotArgs = @($ProcessName, $outFile)
if ($Width -gt 0 -and $Height -gt 0) {
    $shotArgs += @("--size", "$Width", "$Height")
}
& dotnet run --project $proj -c Release --no-build -- @shotArgs
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Saved $outFile"