# Next session

OpenBoard's Windows port has the main project, board, task, search, import/export, backup and CLI workflows. Keep the app native to Windows: do not reproduce macOS-only gestures or window styling. The user considers Markdown complete for now and does not want a web-based editor or further icon work. Keep Windows CI manual-only; do not add automatic CI triggers.

## Pick up next

1. Verify the new Home page, dialog layouts and resizable sidebar/task panel interactively on Windows, including pointer and keyboard resizing, focus return, and narrow windows. The inspector width is stored in Windows preferences.
2. Do a hands-on accessibility pass with Narrator, Windows contrast themes and enlarged system text. Automated checks cover selected contrast pairs and common dialogs, not every screen or control state.
3. Investigate the intermittent task-panel conflict-reload failure observed once during the dialog capture suite. Later runs passed, so the cause is not established; retain the existing draft and external-change safety checks.
4. Complete a practical workflow pass for board and list dragging across lanes, import merge/replace, backup restore, and external CLI edits. Do not use the real store for destructive tests.

## Still unverified by hand (after the UX review)

- Alt access keys on the title-bar menu, and double-click maximise on the title bar (smoke only checks the passthrough rect).
- A real Enter keystroke in the new task title (smoke calls the same submit path).
- The 800 x 600 effective minimum window size at 150 % scaling and when moving between monitors (only 125 % was run).
- The open label-colour flyout on Labels, and the labels flyout in the task panel.
- Narrator and Windows contrast themes (see item 2).

## Local checks

- From `windows/`, run `.\build.ps1 -Run` to build and launch the x64 app.
- Run `powershell.exe -ExecutionPolicy Bypass -File .\tools\win-smoke.ps1` for the isolated UI and CLI checks. Set `OPENBOARD_UI_CAPTURE_DIR` to an existing empty directory to capture Home, board, task panel and common dialogs in light/dark and wide/narrow layouts; the dialog gallery runs only when capture is enabled.
- From `core/`, run `cargo test` for shared-core rules.
- Run `dotnet run --project windows/tools/BackupCheck/BackupCheck.csproj` for isolated backup, restore and task-conflict checks.

The smoke tests use temporary stores and preferences. Generated Windows build output under `windows/artifacts/`, `bin/`, `obj/` and `runtimes/` is not source and is ignored.
