# OpenBoard for Windows

Native WinUI 3 app sharing the **Rust core** and **SQLite** format with the macOS OpenBoard.

OpenBoard was created by [Igor Syrbu](https://github.com/igorsyrbu) ([igorsyrbu/openboard](https://github.com/igorsyrbu/openboard));
this is its Windows version. The [main README](../README.md) says what the app does and how the
Windows version differs from the Mac one, and [PARITY.md](PARITY.md) lists every feature on both.

## Prerequisites

- [Rust](https://rustup.rs/) (stable)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- **Windows 10 1809+** or Windows 11
- **Windows App SDK** workloads (installed automatically via NuGet when you build)

Optional: **Visual Studio 2022** with “WinUI application development” for debugging in the designer.

## Build

From this folder:

```powershell
.\build.ps1
```

Debug build and launch:

```powershell
.\build.ps1 -Debug -Run
.\tools\win-smoke.ps1
.\tools\capture-ui.ps1   # PNG under %TEMP%\OpenBoard-shots (app must be running)
```

`win-smoke.ps1` builds and exercises the CLI. Close OpenBoard before rebuilding if the DLL is locked.

This compiles `core` as `openboard_core.dll`, copies it to `runtimes/win-x64/native/`, and builds an **unpackaged** `OpenBoard.Win` exe (Windows App SDK bundled via `WindowsAppSDKSelfContained`). `-Run` starts it in a new window.

## Distribution

The release version is in the [VERSION](VERSION) file: edit it to bump the release. `package.ps1` uses it
unless you pass `-Version`.

Release build, portable zip, installer, and MSI:

```powershell
.\package.ps1                      # dist\OpenBoard-<version>-win-x64.zip
.\package.ps1 -Installer           # also dist\OpenBoard-Setup.exe
.\package.ps1 -Installer -Msi      # also dist\OpenBoard-<version>-win-x64.msi
.\tools\win-installers.ps1         # installs, upgrades and uninstalls them for real, and checks the result
```

The installer needs [Inno Setup](https://jrsoftware.org/isinfo.php) 6 or later
(`winget install JRSoftware.InnoSetup`); its script is `installer/OpenBoard.iss`. It installs for the
current user without administrator rights (to `%LOCALAPPDATA%\Programs\OpenBoard`, or all users if you
choose that), adds a Start menu shortcut and an optional desktop one, registers an uninstaller in
Settings › Apps, and upgrades an existing install in place. Uninstalling removes the program only; the
projects in `%LOCALAPPDATA%\OpenBoard` stay. Silent install: `OpenBoard-Setup.exe /VERYSILENT /CURRENTUSER`.

`OpenBoard-Setup.exe` has no version in its name, so `releases/latest/download/OpenBoard-Setup.exe`
always points at the newest release. The installer and the app are not code-signed, so SmartScreen
may warn on first run. A winget manifest template for the installer lives in `dist/winget/`; the
script prints the installer's SHA256 for it.

**MSI.** For deployment tools there is also a Windows Installer package, `OpenBoard-<version>-win-x64.msi`
(WiX 5, restored from NuGet, so nothing to install; the project is `installer/msi`). Like the `.exe` it is
per user: no administrator rights, installs to `%LOCALAPPDATA%\Programs\OpenBoard`, adds a Start menu
shortcut, appears in Settings › Apps, and keeps your projects when uninstalled. Silent install:
`msiexec /i OpenBoard-0.2.0-win-x64.msi /qn`. A newer MSI upgrades an older one, and an older one is
refused. It has no wizard, only a progress bar. Install the `.exe` or the MSI on an account, not both: they
use the same folder.

The MSI build turns off four WiX checks (ICE03, ICE38, ICE64, ICE91; reasons are in
`installer/msi/OpenBoard.Msi.wixproj`), so `tools/win-installers.ps1` is what proves it installs,
upgrades and uninstalls cleanly. Run it before releasing. It refuses to run if OpenBoard is already
installed, and never touches your projects.

## Data location

| Platform | Default store |
| --- | --- |
| Windows | `%LOCALAPPDATA%\OpenBoard\OpenBoard.sqlite` |
| macOS | `~/Library/Application Support/OpenBoard/OpenBoard.sqlite` |

The same file opens on either OS if you copy it (use one writer at a time).

## Agents (CLI / MCP)

`.\build.ps1` also builds `openboard.exe` and copies it next to `OpenBoard.Win.exe`.

Install on PATH (optional):

```powershell
.\install-cli.ps1
```

The CLI uses the Windows default store above and **creates the database** on first use (no Mac app required).

```powershell
openboard projects
openboard add WEB "First project"
```

Override the file with `--store` or `OPENBOARD_STORE`.

## Architecture

```text
OpenBoard.Win (WinUI 3, C#)
    → OpenBoard.Core (P/Invoke)
        → openboard_core.dll (Rust, UniFFI + small C ABI in core/src/ffi.rs)
            → OpenBoard.sqlite
```

Long term, replace the thin C ABI with full UniFFI C# bindings when we add them.

## What works today

- **Shell:** Spaces sidebar, Mica, inset page card (toggle + inset in Settings), menu bar, home dashboard.
- **Board:** Kanban and list, drag-move in both layouts, lanes, filters, task panel with **live Markdown** (editor + preview, fenced code + copy, links, reading view).
- **Projects / tasks:** modules, labels, pins, themes, import **merge or replace**, per-project export, archives, delete, CLI/MCP.
- **Shortcuts:** aligned with macOS where it fits (see **Settings** in the app).

Run `.\tools\win-smoke.ps1` and `.\build.ps1 -Run` after changes.