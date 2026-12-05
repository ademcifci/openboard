# Build, CLI smoke, UI launch probe, and optional board navigation self-test.
param(
    [int]$UiSeconds = 5,
    [switch]$SkipUi
)

$ErrorActionPreference = "Stop"
$windows = Split-Path $PSScriptRoot -Parent
Set-Location $windows

Write-Host "Building…"
& .\build.ps1
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$out = Join-Path $windows "OpenBoard.Win\bin\x64\Release\net8.0-windows10.0.26100.0\win-x64"
$cli = Join-Path $out "openboard.exe"
$ui = Join-Path $out "OpenBoard.Win.exe"

$testRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("openboard-smoke-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $testRoot | Out-Null
$previousLocalAppData = $env:LOCALAPPDATA
$previousSelfTest = $env:OPENBOARD_NAV_SELFTEST
$previousSelfTestLog = $env:OPENBOARD_NAV_SELFTEST_LOG
$previousTheme = $env:OPENBOARD_APP_THEME
$previousWidth = $env:OPENBOARD_NAV_SELFTEST_WIDTH
try {
    $env:LOCALAPPDATA = $testRoot
    $store = Join-Path $testRoot "OpenBoard\OpenBoard.sqlite"
    Write-Host "Isolated data: $testRoot"
    & dotnet run --project (Join-Path $PSScriptRoot "DumpProjects\DumpProjects.csproj") -- --seed $store
    if ($LASTEXITCODE -ne 0) { throw "Could not seed the isolated store" }

    Write-Host "CLI projects…"
    & $cli projects | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "openboard.exe projects failed" }

if (-not $SkipUi) {
    if (-not (Test-Path -LiteralPath $ui)) { throw "Windows executable not found: $ui" }
    Push-Location $out
    $env:OPENBOARD_NAV_SELFTEST = "1"
    foreach ($theme in @("light", "dark")) {
        foreach ($width in @(1320, 640)) {
            $env:OPENBOARD_APP_THEME = $theme
            $env:OPENBOARD_NAV_SELFTEST_WIDTH = "$width"
            $env:OPENBOARD_NAV_SELFTEST_LOG = Join-Path $testRoot "navigation-$theme-$width.log"
            Write-Host "Navigation and dialog self-test ($theme, width $width)…"
            $nav = Start-Process -FilePath $ui -PassThru -WindowStyle Hidden
            if (-not $nav.WaitForExit(35000)) {
                Stop-Process -Id $nav.Id -Force
                throw "Board navigation self-test timed out after 35 s"
            }
            if ($nav.ExitCode -ne 0) {
                throw "Board navigation self-test failed (exit $($nav.ExitCode)). See $env:OPENBOARD_NAV_SELFTEST_LOG"
            }
            Get-Content -LiteralPath $env:OPENBOARD_NAV_SELFTEST_LOG
        }
    }
    Remove-Item Env:\OPENBOARD_NAV_SELFTEST -ErrorAction SilentlyContinue

    Write-Host "UI launch (${UiSeconds}s)…"
    $p = Start-Process -FilePath $ui -PassThru -WindowStyle Hidden
    Start-Sleep -Seconds $UiSeconds
    if (-not $p.HasExited) {
        Stop-Process -Id $p.Id -Force
        Write-Host "UI still running after $UiSeconds s (ok)."
    }
    else {
        Write-Warning "UI exited with code $($p.ExitCode) — see $env:TEMP\OpenBoard-win-crash.log"
        exit 1
    }
    Pop-Location
}

Write-Host "Smoke passed."
} finally {
    $env:LOCALAPPDATA = $previousLocalAppData
    $env:OPENBOARD_NAV_SELFTEST = $previousSelfTest
    $env:OPENBOARD_NAV_SELFTEST_LOG = $previousSelfTestLog
    $env:OPENBOARD_APP_THEME = $previousTheme
    $env:OPENBOARD_NAV_SELFTEST_WIDTH = $previousWidth
}
