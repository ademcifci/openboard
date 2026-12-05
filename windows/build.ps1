# Builds the Rust core DLL and the WinUI app.
# Usage: .\build.ps1            Release build (x64)
#        .\build.ps1 -Debug     Debug Rust + Debug .NET
#        .\build.ps1 -Run       build, then launch the app
param(
    [switch]$Debug,
    [switch]$Run
)

$ErrorActionPreference = "Stop"
$here = $PSScriptRoot
$repo = Split-Path $here -Parent
$core = Join-Path $repo "core"
$env:CARGO_TARGET_DIR = Join-Path $core "target"
$runtimeDir = Join-Path $here "runtimes\win-x64\native"
$platform = "x64"
$rid = "win-x64"

$rustProfile = if ($Debug) { "dev" } else { "release" }
$dotnetConfig = if ($Debug) { "Debug" } else { "Release" }
$cargoArgs = if ($Debug) { @("build", "--lib", "--bin", "openboard") } else { @("build", "--release", "--lib", "--bin", "openboard") }

Write-Host "Rust core ($rustProfile)"
Push-Location $core
try {
    # Cargo writes progress to stderr; do not treat that as a PowerShell error.
    $prevEap = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    & cargo @cargoArgs
    $ErrorActionPreference = $prevEap
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
} finally {
    Pop-Location
}

$dllName = "openboard_core.dll"
$dllSource = Join-Path $core "target\$rustProfile\$dllName"
if (-not (Test-Path $dllSource)) {
    throw "Missing $dllSource — cargo build did not produce the DLL."
}

New-Item -ItemType Directory -Force -Path $runtimeDir | Out-Null
Copy-Item -Force $dllSource (Join-Path $runtimeDir $dllName)
Write-Host "Copied $dllName to $runtimeDir"

Write-Host ".NET ($dotnetConfig, $platform)"
$winProj = Join-Path $here "OpenBoard.Win\OpenBoard.Win.csproj"
Push-Location $here
try {
    & dotnet build OpenBoard.sln -c $dotnetConfig -p:Platform=$platform
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    $cliExe = Join-Path $core "target\$rustProfile\openboard.exe"
    if (Test-Path $cliExe) {
        $outRoot = Join-Path $here "OpenBoard.Win\bin\$platform\$dotnetConfig\net8.0-windows10.0.26100.0"
        $appExe = Get-ChildItem -Path $outRoot -Recurse -Filter "OpenBoard.Win.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($appExe) {
            Copy-Item -Force $cliExe (Join-Path $appExe.DirectoryName "openboard.exe")
            Write-Host "Copied openboard.exe next to OpenBoard.Win.exe"
        }
    }

    if ($Run) {
        $outRoot = Join-Path $here "OpenBoard.Win\bin\$platform\$dotnetConfig\net8.0-windows10.0.26100.0"
        $exe = Get-ChildItem -Path $outRoot -Recurse -Filter "OpenBoard.Win.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
        if (-not $exe) {
            throw "Built app not found under $outRoot — expected OpenBoard.Win.exe."
        }
        Write-Host "Launching $($exe.FullName)"
        Start-Process -FilePath $exe.FullName -WorkingDirectory $exe.DirectoryName
    }
} finally {
    Pop-Location
}