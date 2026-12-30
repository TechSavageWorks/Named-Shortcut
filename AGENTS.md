# Named Shortcut standing instructions

## Standing release rules

Follow the [shared release standard](https://github.com/TechSavageWorks/.github/blob/main/docs/CROSS_AGENT_HANDOFF.md#standing-release-rules) for every release. Where this app ships on Windows, build, validate, sign as required, publish, and verify its Windows release before starting the related README, tour, screenshots, or demo. Required release metadata stays in the release path. For apps without a Windows deliverable, ship the primary deliverable first.

Reduce runner wait, reuse only matching verified results, cache pinned dependencies and compiler outputs where safe, and run independent work in parallel. Aim for 5–8 minutes from release start to verified publication where feasible, without skipping required tests, signing, or platform checks.

Read first: this file, then [docs/REPOSITORY_STANDARDS.md](docs/REPOSITORY_STANDARDS.md) (the shared TechSavage1989 repository standard, identical in every app repo; change it everywhere or nowhere). Where they differ, this file wins.

## What this is
Named Shortcut adds **Create desktop shortcut** to the right-click menu for every file and folder on Windows 10 and 11. Apps get a desktop icon named after the app (a copy of their Start menu shortcut if one exists); other files and folders get a shortcut with just their name. Per-user, no admin rights.

## Layout
- `src/Program.cs` the whole C# program (.NET Framework 4.8, WinForms): setup window, shortcut maker, menu registration. `--install` / `--uninstall` add or remove the menu entry without the window.
- `src/menu/` the Windows 11 `IExplorerCommand` handler `NamedShortcutMenu.dll` (plain Win32 C++, CLSID `FA22340A-E2FB-4464-A75F-76E767A8913E`), built with MinGW-w64.
- `src/msix/` the sparse package manifest (`TechSavageWorks.NamedShortcut`) and its icons. The release workflow fills in `__PUBLISHER__` and `__VERSION__`.
- `.github/workflows/release.yml` builds, signs (Azure Artifact Signing) and publishes.
- `docs/` the shared standard and `docs/images/logo.png` (converted from `src/app.ico`).

## Build
- Program: `dotnet build src/NamedShortcut.csproj -c Release` (or `src\build.bat` on Windows).
- Menu handler: `sh src/menu/build.sh <outdir>` (needs `g++-mingw-w64-x86-64`).
- Release: Actions > Release > Run workflow with a version such as `1.2.0`. A release is never replaced. Release asset names (`NamedShortcut_Windows_x64_Portable.zip`, `NamedShortcut.exe`, `NamedShortcutMenu.dll`, `NamedShortcut.msix`, `SHA256SUMS`) are what users and the README expect; don't rename them.

## Rules
- The msix Publisher must equal the signing certificate's subject exactly; the workflow sets it from the signed exe.
- Never sign again what is already signed (owner, 2026-12-30; every signature counts toward the monthly allowance all his apps share). While `src/menu/` is unchanged, a release keeps the signed `NamedShortcutMenu.dll` of the latest release, and it stops before signing when that copy is not usable. `resign_menu` signs it again on purpose, for example for a newer compiler.
- The menu runs the program from the folder it was added from: keep that message in the setup window and README.
- Docs-only changes don't bump the version or publish anything.

## Cloud agent handoffs

For Claude Code and Codex Cloud, follow the [shared handoff standard](https://github.com/TechSavageWorks/.github/blob/main/docs/CROSS_AGENT_HANDOFF.md). Record approved project scope in the issue or draft PR before editing. Push small, reviewed checkpoints during the work and before long builds; include actual test results, blockers, and the next step. Have one writer per task branch, and preserve this repository’s existing release rules. The GitHub checkpoint captures pushed work only.
