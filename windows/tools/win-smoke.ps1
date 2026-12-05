# Build, CLI smoke, UI launch probe, and optional board navigation self-test.
param(
    [int]$UiSeconds = 5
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

Write-Host "CLI projects…"
& $cli projects | Out-Null
if ($LASTEXITCODE -ne 0) { throw "openboard.exe projects failed" }

if (Test-Path $ui) {
    Write-Host "Navigation self-test (open project board)…"
    Push-Location $out
    $env:OPENBOARD_NAV_SELFTEST = "1"
    $nav = Start-Process -FilePath $ui -PassThru
    if (-not $nav.WaitForExit(20000)) {
        Stop-Process -Id $nav.Id -Force
        Remove-Item Env:\OPENBOARD_NAV_SELFTEST -ErrorAction SilentlyContinue
        throw "Board navigation self-test timed out after 20 s"
    }
    Remove-Item Env:\OPENBOARD_NAV_SELFTEST -ErrorAction SilentlyContinue
    if ($nav.ExitCode -ne 0) {
        $log = Join-Path $env:TEMP "OpenBoard-win-crash.log"
        throw "Board navigation self-test failed (exit $($nav.ExitCode)). See $log"
    }

    Write-Host "UI launch (${UiSeconds}s)…"
    $p = Start-Process -FilePath $ui -PassThru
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