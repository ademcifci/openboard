# Shared by win-smoke.ps1 and win-keys.ps1 (dot-source it).
#
# A test run starts its own copy of the app. If the script is cut short (Ctrl+C, a closed terminal, a piped
# command stopped early) that copy used to stay open on screen in whatever state the test left it. The copy's
# process id is written to a file so that this run's cleanup, or the next run, closes exactly that process and
# never an OpenBoard you started yourself.

$script:TestAppPidFile = Join-Path ([System.IO.Path]::GetTempPath()) "openboard-test-app.pid"

function Stop-StaleTestApp {
    if (-not (Test-Path -LiteralPath $script:TestAppPidFile)) { return }
    $id = 0
    if ([int]::TryParse((Get-Content -LiteralPath $script:TestAppPidFile -ErrorAction SilentlyContinue), [ref]$id)) {
        $process = Get-Process -Id $id -ErrorAction SilentlyContinue
        # The name check guards against the id having been reused by an unrelated program.
        if ($process -and $process.ProcessName -eq "OpenBoard.Win") {
            Write-Host "Closing a test copy of OpenBoard left open by an earlier run (process $id)."
            Stop-Process -Id $id -Force -ErrorAction SilentlyContinue
        }
    }

    Remove-Item -LiteralPath $script:TestAppPidFile -ErrorAction SilentlyContinue
}

# Call after closing the copy on purpose, so cleanup has nothing left to report.
function Unregister-TestApp {
    Remove-Item -LiteralPath $script:TestAppPidFile -ErrorAction SilentlyContinue
}

function Register-TestApp($process) {
    Set-Content -LiteralPath $script:TestAppPidFile -Value $process.Id
}
