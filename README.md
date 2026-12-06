<p align="center">
  <img src="site/shared/icons/columns-light.png" alt="" width="96" height="96">
</p>

<h1 align="center">OpenBoard</h1>

<p align="center"><b>Plan. Organize. Execute.</b><br>
A small, native project manager for one person, on your Mac or your Windows PC, with room for your AI agents.</p>

<p align="center">
  <a href="https://github.com/igorsyrbu/openboard/releases/latest/download/OpenBoard.dmg">Download for Mac</a> ·
  <a href="https://github.com/ademcifci/openboard/releases/latest/download/OpenBoard-Setup.exe">Download for Windows</a> ·
  <a href="#build-from-source">Build from source</a> ·
  <a href="https://igorsyrbu.github.io/openboard/">Website</a>
</p>

> **OpenBoard was created by [Igor Syrbu](https://github.com/igorsyrbu)**
> ([igorsyrbu/openboard](https://github.com/igorsyrbu/openboard)): the design, the Mac app, and the
> Rust core that everything here is built on. This repository is a fork that adds **OpenBoard for
> Windows**, a native WinUI 3 app on the same core and the same data file. The original app, and
> the Mac downloads, live in Igor's repository.

<p align="center"><img src="site/shared/shots/readme-board.webp" alt="OpenBoard: a project's board in Kanban, with its modules and labels in the sidebar on a lavender theme." width="900"></p>

No accounts, no cloud, no seats. Your data stays in one file on your computer, and you can export
it as JSON whenever you like.

| The whole app | CPU when idle | Memory when idle | Accounts to make |
| --- | --- | --- | --- |
| 3.6 MB | 0.03% | 45 MB | 0 |

Measured on a MacBook Air (M1, 16 GB) with sample data: the installed app (agent command included),
then CPU and memory a minute after launch with the window open. These are the Mac app's numbers;
the Windows app bundles its runtime, so its installer is about 63 MB, and its idle CPU and memory
haven't been measured yet.

## Features

These are the Mac app's features and shortcuts. On Windows, ⌘ is Ctrl and ⌥ is Alt; see
[OpenBoard for Windows](#openboard-for-windows) for what differs.

- **Kanban or List.** Backlog as the first column, your own lanes after it. Drag a card and the
  lane makes room; ⌘] and ⌘[ move it a lane, ⌘↩ marks it done.
- **Work items** with ids like `WEB-12`, four types, five priorities, colored labels, due dates,
  modules, and notes. Click a title to rename it in place (⇧⌘R).
- **Task panel** beside the board with Details and **History**: every change to a work item, one
  entry per change, what it was and what it became, with the time.
- **Projects as spaces.** The sidebar shows one project at a time: Overview, Work items, Modules,
  and Labels, then pins and folding sections. Swipe two fingers to the next project (⌥⌘→, ⌃1–⌃9)
  and the window takes its colors.
- **A theme per project**: up to three colors, a light or dark sidebar, transparency, and grain,
  with an SF Symbol or any emoji as its icon (⇧⌘T, ⌃⌘I).
- **Home** (⌘0): what's overdue, due this week, and in progress across every project. Each
  project's Overview, Modules, and Labels show how much is done.
- **⌘K** searches every project (titles, ids, notes, labels, modules; words in any order, any
  language) and runs commands.
- **Window**: ⌘S hides the sidebar and the window buttons with it, and it peeks in from the left
  edge; the sidebar resizes by its edge; the page sits in a frame on the theme (⌥⌘F). Liquid Glass
  on macOS 26, with glass or solid cards.
- **Archive** work items: off the board and out of search, history kept, back in a click.
- **Your data**: one SQLite file, export everything or one project as JSON (⇧⌘E, ⌥⌘E), import
  merged or replacing (⇧⌘I), and a daily JSON backup.
- **Settings**: light, dark, or system; accent color; card density and what cards show; ten app
  icons in black and white.
- **Agents**: the `openboard` command and its MCP server let Claude, Codex, or any agent list,
  add, edit, move, and archive work items. The app shows each change within a second. See
  [AGENTS.md](AGENTS.md).
- **Keyboard first**: every action has a menu item and a shortcut.

Try it with test data: File › Import… and pick `samples/sample-data.json`.

## OpenBoard for Windows

A native Windows app (WinUI 3) with the same projects, boards, work items, modules, labels, search,
history, and import and export as the Mac app, on the same Rust core and the same SQLite file format.
It follows Windows conventions instead of copying the Mac's interface.

**Install.** Download [OpenBoard-Setup.exe](https://github.com/ademcifci/openboard/releases/latest/download/OpenBoard-Setup.exe)
and run it. It installs for your user (no administrator needed), adds a Start menu shortcut, and
appears in Settings › Apps, where you can uninstall it; uninstalling never deletes your projects. The
installer isn't code-signed, so Windows SmartScreen may say "Windows protected your PC": choose
**More info**, then **Run anyway**. A portable zip, `OpenBoard-<version>-win-x64.zip`, is on
[Releases](https://github.com/ademcifci/openboard/releases) too, and an MSI for deployment tools,
`OpenBoard-<version>-win-x64.msi` (`msiexec /i <file> /qn`; also per user). Use the installer or the MSI,
not both. It needs Windows 10 version 1809 or later on a 64-bit Intel or AMD PC (ARM isn't built or
tested yet).

**What's different from the Mac** (the full list is in [windows/PARITY.md](windows/PARITY.md)):

- Shortcuts use Ctrl and Alt: Ctrl+K search, Ctrl+N new work item, Ctrl+, settings, Alt+1–9 jump to
  a project, F2 rename, Delete (asks first), Ctrl+\ hide the sidebar.
- Each card has a **…** menu (status, priority, type, labels, pin, copy ID, archive, delete), and the
  Ctrl+K palette also runs task and project commands.
- You switch projects from the sidebar, its row of project dots, or Alt+1–9, instead of swiping.
- Notes are Markdown with a toolbar and a Preview toggle. Enter continues a list, and checklist boxes
  can be clicked in the preview.
- One window appearance (light, dark, or system), the system accent color, and one app icon.

**Your data** is `%LOCALAPPDATA%\OpenBoard\OpenBoard.sqlite`. Copy that file to a Mac and it opens
there too (use one app at a time), and JSON export and import move data either way.

**Agents.** `openboard.exe` is installed next to the app. In Settings, under Command line, choose
**Add openboard to PATH**, open a new terminal, and the commands in [Agents](#agents) work as they
do on the Mac. The app shows changes an agent makes within a few seconds.

**Build it yourself:** see [windows/README.md](windows/README.md). You need Rust and the .NET 8 SDK;
the installer also needs [Inno Setup](https://jrsoftware.org/isinfo.php).

## Install on Mac

**Download** the [latest DMG](https://github.com/igorsyrbu/openboard/releases/latest/download/OpenBoard.dmg),
open it, and drag OpenBoard into Applications. The app isn't notarized, so the first time you open
it macOS says it can't check the developer: open System Settings › Privacy & Security, scroll
down, and click **Open Anyway**. You only do this once.

Updates will install themselves in a later release. Until then, download the new DMG from
[Releases](https://github.com/igorsyrbu/openboard/releases) and replace the app; your data stays
where it is.

## Build from source

This is the Mac build; the Windows build is described in [windows/README.md](windows/README.md).

Requirements: macOS 15 or later, the Xcode Command Line Tools (`xcode-select --install`), and
Rust (`brew install rustup && rustup default stable`). Xcode itself isn't needed.

```bash
git clone https://github.com/igorsyrbu/openboard
cd openboard
./build.sh --open
```

This builds the Rust core, generates the Swift bindings, builds the app, installs it to
`~/Applications/OpenBoard.app`, and links the agent command to `~/.local/bin/openboard`.
`./build.sh --dmg` also writes `dist/OpenBoard-<version>.dmg`; `./build.sh --clean` removes all
build output.

## Agents

```bash
openboard help                                  # the guide, for people and agents
openboard add WEB "Fix the footer links" --label Bug
claude mcp add openboard -- openboard mcp       # or any MCP client
```

Agents use the same names and rules as the app, and archive instead of delete. The full guide is
[AGENTS.md](AGENTS.md).

## How it's built

```text
SwiftUI app (Sources/OpenBoard)
   |  generated Swift bindings (UniFFI)
Rust core (core/): models, rules, SQLite, export and import, the agent command
```

The Windows app is WinUI 3 (`windows/OpenBoard.Win`) over the same Rust core, through a C interface
(`core/src/ffi.rs`).

Data lives in `~/Library/Application Support/OpenBoard/OpenBoard.sqlite` on a Mac and in
`%LOCALAPPDATA%\OpenBoard\OpenBoard.sqlite` on Windows. The website is in
[site/](site/README.md). The second half of [AGENTS.md](AGENTS.md) is the map of the code and its
rules, for people and agents changing it.

## Contributing

Issues and pull requests are welcome; see [CONTRIBUTING.md](CONTRIBUTING.md).

## License

[MIT](LICENSE). The original app is copyright igorsyrbu; the Windows version is released under the
same license.
