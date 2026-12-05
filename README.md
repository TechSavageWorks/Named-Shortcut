<p align="center"><img src="src/msix/Assets/Square150x150Logo.png" width="112" alt="Named Shortcut icon"></p>

<h1 align="center">Named Shortcut</h1>

<p align="center">Right-click any file or folder → <b>Create desktop shortcut</b>, named after the app or file.</p>

<p align="center"><a href="#download">Download</a> | <a href="#getting-started">Get started</a> | <a href="#features">Features</a> | <a href="#development">Development</a></p>

## Features

- **Create desktop shortcut** in the right-click menu for every file and folder. On Windows 11 it's in the **main** menu, not under "Show more options".
- **Apps** get a desktop icon like an installer would make: a copy of their Start menu shortcut if they have one, otherwise a shortcut named from the app's own details (`EdgeIconOnlyFavorites.exe` → "Edge Icon-Only Favorites", `Network_Toolkit_1.21.83_Portable.exe` → "Network Toolkit"), with the app's icon.
- **Other files and folders** get a shortcut with just their name ("Report", not "Report.pdf - Shortcut").
- Running it again on the same item updates that shortcut instead of making a copy; works on several selected items at once.
- Per-user, no administrator rights. Everything is signed with Azure Artifact Signing.

## Download

Get **NamedShortcut_Windows_x64_Portable.zip** from the [latest release](../../releases/latest). It holds:

| File | What it is |
| --- | --- |
| `NamedShortcut.exe` | The program (setup window and shortcut maker) |
| `NamedShortcutMenu.dll` | Windows 11 main-menu handler |
| `NamedShortcut.msix` | Signed package that registers the handler with Windows 11 |
| `Assets\` | Icons for the package |

## Requirements

Windows 10 or 11, x64, .NET Framework 4.8 (built into Windows). The main-menu entry needs Windows 11; on Windows 10 the entry goes in the normal right-click menu.

## Getting started

1. Extract the zip to a folder you'll keep, e.g. `D:\Apps\Named Shortcut`. The menu runs the program from there, so don't move or delete it afterwards.
2. Run `NamedShortcut.exe` and click **Add to right-click menu**.
3. Right-click any file or folder → **Create desktop shortcut**.

To take it out of the menu, run `NamedShortcut.exe` again and click **Remove**. If you move the folder, click **Remove**, move it, then **Add to right-click menu** again.

## How it works

On Windows 11, **Add to right-click menu** registers `NamedShortcut.msix` as a sparse package (`Add-AppxPackage -ExternalLocation <this folder>`). The package gives the app the identity Windows 11 needs for main-menu entries and points Explorer at `NamedShortcutMenu.dll`, which starts `NamedShortcut.exe` with the selected paths. If the package can't be registered, or on Windows 10, it falls back to a per-user registry entry (shown under "Show more options" on Windows 11).

## Development

- `src/` – the C# program (.NET Framework 4.8 WinForms). Build: install the .NET SDK (`winget install Microsoft.DotNet.SDK.8`), then run `src\build.bat`.
- `src/menu/` – the Windows 11 `IExplorerCommand` handler (plain Win32 C++, CLSID `FA22340A-E2FB-4464-A75F-76E767A8913E`). Build with MinGW-w64: `sh src/menu/build.sh <outdir>`.
- `src/msix/` – the sparse package manifest and icons. The release workflow fills in the version and the signing certificate's subject as the publisher, packs it with `makeappx` and signs it.

**Release:** in GitHub, **Actions → Release → Run workflow**, enter a version such as `1.1.0`. The workflow builds everything, signs the exe, DLL and msix, and publishes the zip, the individual files and `SHA256SUMS`.
