# The Mac app (reference only)

This folder is the original **OpenBoard for Mac**, created by [Igor Syrbu](https://github.com/igorsyrbu)
([igorsyrbu/openboard](https://github.com/igorsyrbu/openboard)). This repository's Windows app started from it, and
it is kept here as something to read, not something to build.

- **Not built, tested or maintained here.** Nothing in `windows/` or `core/` uses anything in this folder (the Rust
  core in `../core/` is shared, but it lives outside). The Mac build scripts still assume the original layout, with
  `core/` next to `Sources/`, so `build.sh` and `Package.swift` do not work from this folder as it is. To build the
  Mac app, use [the original repository](https://github.com/igorsyrbu/openboard).
- **Do not edit it.** Changes to the Mac app belong in Igor's repository. Reading it is the point: it shows what the
  app does and why, and `../windows/PARITY.md` compares it feature by feature with the Windows app.

## What is here

| Path | What it is |
| --- | --- |
| `Sources/OpenBoard/` | The SwiftUI app. `Sources/OpenBoardCore*` is generated Swift bindings for the Rust core, built by `build.sh`. |
| `Package.swift`, `Info.plist.in`, `build.sh` | The Swift package, the app's Info.plist template, and the script that builds, installs and packages the Mac app. |
| `tools/` | `snap.sh` (screenshots and checks), `stress.sh` (memory), `make_icon.swift` (the app icon). |
| `site/` | The website, with the Mac download links and screenshots. |
| `github-workflows/` | The Mac release workflow (builds a DMG when a tag like `v0.2.0` is pushed) and the website publisher. They are parked here on purpose: GitHub only runs workflows from `.github/workflows/`, and the release one would start on any tag you push for a Windows release. |
| `AGENTS.md` | The map of the Mac code, its rules, and how it was tested. Its paths are relative to this folder. |

The shared parts stay at the repository root: `core/` (the Rust core, whose Swift glue `uniffi.toml` and macOS
`.cargo/config.toml` only matter for the Mac build), `samples/`, `LICENSE`, and the agent guide `AGENTS.md`.

## License

[MIT](../LICENSE), copyright igorsyrbu and OpenBoard contributors.
