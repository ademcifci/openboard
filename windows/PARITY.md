# OpenBoard: Mac vs Windows parity

How to read this. The Windows port is not a clone of the Mac app (see `CLAUDE.md`). It follows Windows
guidance and skips Mac-only features on purpose. This list shows where the two differ so gaps are visible.

- **Windows status**: `Same` (equivalent behavior, code found), `Windows-native` (different on purpose, code found),
  `Missing` (Mac has it, Windows does not), `Skipped by design`, `Unchecked` (not looked at in code yet).
- Same / Windows-native were only written after finding the code under `windows/OpenBoard.Win/`.
- **How tested**: `cargo test` (core rules), `win-keys` (`tools/win-keys.ps1`, real keystrokes via UI Automation),
  `PresetCheck`, `BackupCheck`, `win-smoke` (`tools/win-smoke.ps1`), or `Manual only`.
- Win-keys covers only: Ctrl+, (and not twice), Ctrl+K and Esc, Alt+1, right-click a card (does nothing), clicking the
  selected card's title (renames), the card `...` menu items, Delete (asks first, Esc keeps), Delete in the title field
  (does nothing), F2 (moves the cursor into the title field).
- Rows were checked by reading code, not by running every feature; `Manual only` means no automated test exists.
- Not yet built or run: the ARM64 build (`build.ps1 -Arch arm64`); this machine is x64 with no ARM64 Rust target.
- Mac source: `AGENTS.md`, `Sources/OpenBoard/*.swift`. Windows source: `windows/OpenBoard.Win`.

## Navigation

| Feature | Mac | Windows status | Where on Windows | How tested |
|---|---|---|---|---|
| Sidebar with projects, resizable, hide (Ctrl/Cmd+S) | yes | Windows-native (menu "Hide sidebar") | `MainWindow.xaml` (`MenuToggleSidebarItem`), `SidebarProjectRow.cs` | win-smoke (navigation) |
| Arc-style project pages, swipe paging, sidebar peek | yes | Skipped by design | n/a | n/a |
| Project dots at the bottom of the sidebar (one coloured dot per project, click to open, tooltip with key and name) | yes | Same | `MainWindow.xaml.cs` (`RebuildSpaceDots`) | Manual only |
| Home page | yes | Same | `MainPage.xaml.cs`, `HomeProjectTile.cs`, `HomeTaskRow.cs` | win-smoke |
| Project tabs: Overview, Board, Modules, Labels | yes | Same | `ProjectPage.xaml.cs`, `OverviewPage`, `ModulesPage`, `LabelsPage` | win-smoke |
| Pins (tasks, modules) in sidebar, reorder by drag or Move up/down | yes | Same | `MainWindow.xaml.cs` (`AddSidebarPinsSection`, `AddSidebarPinRow`) | Manual only (drag not tested) |
| Sidebar sections for modules and labels | yes | Same (setting "Show modules and labels in the sidebar") | `AppSettingsDialog.cs` | Manual only |
| Project list (Cmd+P) | yes | Same | `ProjectPickerDialog.cs`, palette "All projects..." | Manual only |
| Next/previous project | swipe | Windows-native (Ctrl+Alt+Left/Right, Alt+1..9) | `MainWindow.xaml.cs` (`CycleProject`) | win-keys (Alt+1) |
| Open on launch option | yes | Same | `AppSettingsDialog.cs`, `AppPreferences.cs` | Manual only |

## Projects

| Feature | Mac | Windows status | Where on Windows | How tested |
|---|---|---|---|---|
| Create project (key, name, icon, color) | yes (New Project page) | Windows-native (dialog) | `MainWindow.xaml.cs` (`OnMenuNewProjectClick`), Ctrl+Shift+N | win-smoke |
| Rename project | yes | Same | Ctrl+Alt+R, `BeginRenameProjectAsync` | Manual only |
| Change icon (emoji / symbol) | yes | Same | `IconPickerDialog.cs`, Ctrl+Alt+I | Manual only |
| Project settings (name, key, labels) | yes | Same | `ProjectSettingsDialog.cs` | Manual only |
| Manage projects: reorder, archive, restore | yes | Same | `ManageProjectsDialog.cs`, Ctrl+Alt+P | Manual only |
| Archive / delete project | yes | Same | File menu items | cargo test (core rules) |
| Per-project theme editor (colors, grain, sidebar mode) | yes | Windows-native (a theme editor exists) | `ThemeEditorDialog.cs`, Ctrl+Shift+T | Manual only |
| Per-project accent choice, glass card styles | yes | Skipped by design | n/a | n/a |
| Modules: create, edit, delete | yes | Same | `ModulesPage.xaml.cs`, `ModuleListRow.cs` | cargo test (core rules) |
| Labels: create, edit, delete | yes | Same | `LabelsPage.xaml.cs`, `LabelListRow.cs` | cargo test (core rules) |
| Cycles | removed from app | Skipped by design | n/a | n/a |

## Work items

| Feature | Mac | Windows status | Where on Windows | How tested |
|---|---|---|---|---|
| Create item (title, notes, lane, priority, type, due, labels, module) | yes | Same | `NewTaskDialog.cs` | cargo test (core rules) |
| Edit in the sheet (Cmd+O) | yes | Same | File/Task "Open...", `NewTaskDialog.cs` | Manual only |
| Add new items to top of lane (setting) | yes | Same | `AppSettingsDialog.cs` | Manual only |
| Due-date presets (Today, Tomorrow, In a week, In two weeks, No due date) | yes | Same (task panel button and new-task dialog) | `DuePresets.cs`, `TaskPanelPage.xaml(.cs)`, `NewTaskDialog.cs` | PresetCheck (dates only; UI Manual) |
| Archive / restore | yes | Same | `ArchivedTasksDialog.cs`, Task menu | cargo test (core rules) |
| Delete with confirmation | yes | Same (setting to skip confirm) | `MainWindow.xaml.cs` (Delete accelerator) | win-keys |
| Rename (F2, or click the selected card's title) | yes | Windows-native (moves the cursor into the task panel's title field; the card itself is not edited in place) | `MainWindow.xaml.cs` (F2), `BoardPage.Drag.cs` | win-keys |
| Move to next/previous lane, mark done | yes | Same | Task menu in `MainWindow.xaml` | Manual only |
| Copy ID (card menu and task panel) | yes | Same | `BoardPage.Menu.cs`, `TaskPanelPage.xaml` | win-keys (menu item present) |
| Sub-tasks, estimates, extra fields | no | n/a | n/a | n/a |

## Board

| Feature | Mac | Windows status | Where on Windows | How tested |
|---|---|---|---|---|
| Kanban board, backlog as first column | yes | Same | `BoardPage.xaml.cs`, `BoardPage.Loading.cs` | win-smoke |
| List layout, default layout setting | yes | Same | `BoardPage.List.cs`, `AppSettingsDialog.cs` | Manual only |
| Drag cards between lanes / reorder | yes | Windows-native (own drag code) | `BoardPage.Drag.cs` | Manual only |
| Card actions: `...` button, top right (Open editor, Rename, Mark done, Status, Priority, Type, Labels, Pin, Copy ID, Archive, Delete); no right-click menu | yes | Windows-native | `BoardPage.Menu.cs` | win-keys (items present); actions themselves Manual only |
| Card display toggles (ID, priority, due, labels, module), compact cards | partly | Windows-native | `BoardDisplayMenu.cs` | Manual only |
| Show/hide backlog column, Done lane shows | yes | Same | `BoardDisplayMenu.cs` | Manual only |
| Filters (hide done, priority, type, due soon, module, label) | yes | Same | `BoardPage.xaml.cs` (`BoardFilterKind`) | Manual only |
| Lane add / rename / reorder / delete, "Counts as" To do / In progress / Done | yes | Same (lane `...` and right-click menu) | `BoardPage.xaml.cs` (`AttachLaneHeaderMenu`) | cargo test (core rules); UI Manual only |
| Multi-select cards | no | n/a | n/a | n/a |

## Task panel

| Feature | Mac | Windows status | Where on Windows | How tested |
|---|---|---|---|---|
| Right-hand inspector with Details and History tabs | yes | Same | `TaskPanelPage.xaml(.cs)` | win-smoke |
| Property pickers (lane, priority, type, due, labels, module) | yes | Same | `Design/PropertyPicker.cs`, `TaskPanelPage.xaml` | Manual only |
| History entries (folds repeated text edits) | yes | Same (list shown; fold rule is in core) | `TaskPanelPage.xaml.cs` (`LoadHistoryAsync`) | cargo test (core rules) |
| Autosave title/notes after a short pause (the panel refuses to switch tasks until it has run) | yes | Same | `TaskPanelPage.xaml.cs` | win-smoke (autosave and conflict self-test); win-keys (a ticked checklist box is saved); BackupCheck (stale saves) |
| Open editor button | yes | Same | `TaskPanelPage.xaml.cs` | Manual only |
| Mark done / Archive buttons | yes | Same | `TaskPanelPage.xaml` | Manual only |

## Notes

| Feature | Mac | Windows status | Where on Windows | How tested |
|---|---|---|---|---|
| Markdown editor with Live Preview (hides markup off the caret line) | yes | Windows-native (editor with toolbar plus rendered preview) | `LiveMarkdownNotesControl.cs`, `MarkdownPreview.cs` | Manual only |
| Bold / italic shortcuts | Cmd+B / Cmd+I | Same (Ctrl+B / Ctrl+I) | `LiveMarkdownNotesControl.cs` | Manual only |
| Headings, quote, checklist, inline code buttons | no toolbar | Windows-native | `LiveMarkdownNotesControl.cs` | Manual only |
| Fenced code panel with language label, copy button and syntax colors (light and dark) | yes | Same (in the preview; a regex tokenizer, fewer languages than the Mac) | `MarkdownPreview.cs` (`BuildCodeFence`, `AppendCode`) | win-smoke (in-app self-test checks the text and that color is applied) |
| Checklist boxes you can click (real check boxes in the preview; the click rewrites the note and autosaves) | yes | Windows-native | `MarkdownPreview.cs`, `ChecklistText.cs`, `LiveMarkdownNotesControl.cs` | PresetCheck (line rewrite); win-keys (tick a box, note saved) |
| Links (http/https), strikethrough, horizontal rules | yes | Same | `MarkdownPreview.cs` | win-smoke (in-app self-test) |

## Search and palette

| Feature | Mac | Windows status | Where on Windows | How tested |
|---|---|---|---|---|
| Search across all projects (Ctrl/Cmd+K) | yes | Same | `CommandPaletteDialog.cs`, core `search.rs` | win-keys (Ctrl+K, Esc), cargo test |
| Results: projects, work items, modules | yes | Same | `CommandPaletteDialog.cs` | Manual only |
| Command bar commands | long list | Windows-native (about 35 commands, by page) | `PaletteCommands.ForContext` | win-keys (task commands listed) |
| Palette task commands (Mark done, Rename, Pin, Move to next/previous lane, Archive, Delete); shown only while a task is selected | yes | Same | `CommandPaletteDialog.cs`, `MainWindow.xaml.cs` (`TryRunShellPaletteCommandAsync`) | win-keys (commands listed); running them Manual only |
| Palette project and view commands (New module, Archive project, go to a tab, Kanban or list, hide or show sidebar) | yes | Same | same | Manual only |
| Palette: switch to a project, set priority, move to a named lane, filters | yes | Windows-native (projects come up as search results; priority and lane are in the card menu; filters in the board's Filters menu) | n/a | Manual only |

## Import, export, backups

| Feature | Mac | Windows status | Where on Windows | How tested |
|---|---|---|---|---|
| Export all data (JSON) | yes | Same | Ctrl+Shift+E, `DataTransferHelper.cs` | cargo test (core rules) |
| Export one project | yes | Same | File > Export project | cargo test (core rules) |
| Import JSON | yes | Same | Ctrl+Shift+I, `ImportJsonDialog.cs` | cargo test (core rules) |
| Load sample data | test only | Windows-native (palette, Home) | `CommandPaletteDialog.cs` | Manual only |
| Daily automatic backups, show backups | no | Windows-native (Windows only) | `Backups.cs`, `AppSettingsDialog.cs` | BackupCheck |
| Unreadable data file at startup: blocking dialog (Try again, Show in Explorer, Quit) | n/a | Windows-native | `MainWindow.xaml.cs` (`LoadProjectsOrExplainAsync`) | BackupCheck (damaged file fails to load and stays untouched); dialog Manual only |
| Stale saves are refused | yes | Same | `Backups.cs`, core | BackupCheck |
| Pick up writes from CLI/agents while open | polls data_version | **Unreliable**: a task added with the `openboard` command appeared once in about 0.6 s and other times not within 10 s. The Windows core opens a fresh connection for every call (`core/src/ffi.rs`, `with_store`), and SQLite says `PRAGMA data_version` only means something on one long-lived connection. | `AppSession.cs`, `MainWindow.xaml.cs` (`OnStorePollTick`), `core/src/ffi.rs` | none yet (a check was written and dropped; see the notes) |

## Settings

| Feature | Mac | Windows status | Where on Windows | How tested |
|---|---|---|---|---|
| Settings window (Ctrl+,) | yes | Same | `AppSettingsDialog.cs` | win-keys |
| Page frame and inset | yes | Same | `AppSettingsDialog.cs` | Manual only |
| Confirm before deleting | yes | Same | `AppSettingsDialog.cs` | win-keys |
| App icon | Columns style, light look (default; 10 styles in Settings) | Same artwork as the Mac default, fixed (no style picker); embedded in the exe, window and tiles; regenerate with `tools/make-icon.ps1` | `Assets/`, `OpenBoard.Win.csproj` (`ApplicationIcon`) | Manual only |
| Accent color choice | per project | Skipped by design (system accent) | n/a | n/a |
| Appearance: light/dark/system | yes | Windows-native (one window appearance setting) | `WindowAppearance.cs`, `AppSettingsDialog.cs` | win-smoke (light and dark runs) |
| Shortcuts list in Settings | no | Windows-native | `AppSettingsDialog.cs` ("Shortcuts") | Manual only |
| Data file: show in Explorer | no | Windows-native | `AppSettingsDialog.cs`, `MainWindow.ShowStoreInExplorer` | Manual only |

## Agents and CLI

| Feature | Mac | Windows status | Where on Windows | How tested |
|---|---|---|---|---|
| `openboard` command (JSON output, same rules) | yes | Same (shared Rust core) | `windows/build.ps1` ships `openboard.exe` | win-smoke (CLI) |
| `openboard mcp` server | yes | Same (shared core) | same binary | win-smoke (CLI) |
| Put CLI on PATH | build.sh links ~/.local/bin | Windows-native (button in Settings) | `CliPath.cs`, `AppSettingsDialog.cs` | PresetCheck (PATH logic) |
| Default store location | `~/Library/Application Support` | Windows-native | `AppSession.cs` | win-smoke |

## Keyboard shortcuts

| Feature | Mac | Windows status | Where on Windows | How tested |
|---|---|---|---|---|
| Search | Cmd+K | Same (Ctrl+K) | `MainWindow.xaml.cs` | win-keys |
| Settings | Cmd+, | Same (Ctrl+,) | `MainWindow.xaml.cs` | win-keys |
| New work item | Cmd+N | Same (Ctrl+N) | `MainWindow.xaml.cs` | Manual only |
| New project | Cmd+Shift+N | Same (Ctrl+Shift+N) | `MainWindow.xaml.cs` | Manual only |
| Project tabs | Cmd+1..4 | Windows-native (Ctrl+1..4; Ctrl+0 Home; Alt+1..9 projects) | `MainWindow.xaml.cs` | win-keys (Alt+1) |
| Hide sidebar | Cmd+S | Windows-native (Ctrl+\) | `MainWindow.xaml.cs` (`ToggleSidebar`) | Manual only |
| Page frame toggle | Opt+Cmd+F | Same (Ctrl+Alt+F) | `MainWindow.xaml.cs` | Manual only |
| Manage projects | Opt+Cmd+P | Same (Ctrl+Alt+P) | `MainWindow.xaml.cs` | Manual only |
| Delete / rename task | menu items | Windows-native (Delete, F2) | `MainWindow.xaml.cs` | win-keys |
| Import / export | menu | Windows-native (Ctrl+Shift+I / E) | `MainWindow.xaml.cs` | Manual only |
| Next/previous tab or lane via Ctrl+[ and Ctrl+] | no | Windows-native (accelerators on OEM keys) | `MainWindow.xaml.cs` | Manual only |
| Mac gestures (two-finger swipe, overscroll "+" page) | yes | Skipped by design | n/a | n/a |

## Gaps

Missing: none known.

Unchecked:
- Pick up writes from CLI/agents while the app is open: unreliable, see the row under Import, export, backups. Likely fix: give the poll a change token that works across connections (or keep one connection open for it).
