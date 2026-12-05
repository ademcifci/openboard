# OpenBoard for Windows

Native WinUI 3 app sharing the **Rust core** and **SQLite** format with the macOS OpenBoard.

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

Portable zip (for GitHub releases or winget):

```powershell
.\package.ps1 -Version 1.2.3
```

Output: `dist/OpenBoard-<version>-win-x64.zip`. A winget manifest template lives in `dist/winget/`.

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