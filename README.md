<p align="center">
  <img src="docs/images/logo.png" width="112" alt="Named Shortcut logo: a shortcut arrow over a red square on a dark tile">
</p>

<h1 align="center">Named Shortcut</h1>

<p align="center"><b>Right-click any file or folder and pick <i>Create desktop shortcut</i>: you get a desktop icon named after the app or file, not "something.exe - Shortcut".</b></p>

<p align="center">
  <a href="https://github.com/TechSavageWorks/Named-Shortcut/releases/latest"><img src="https://img.shields.io/github/v/release/TechSavageWorks/Named-Shortcut?label=latest&color=1765c5" alt="Latest release"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0b1f43" alt="Windows 10 and 11">
  <img src="https://img.shields.io/badge/.NET%20Framework-4.8-0b1f43" alt=".NET Framework 4.8">
  <img src="https://img.shields.io/badge/code-signed-08b9f2" alt="Code-signed">
</p>

<p align="center">
  <a href="#download">Download</a> · <a href="#getting-started">Get started</a> · <a href="#features">Features</a> · <a href="#updates-and-settings">Updates</a> · <a href="#development">Development</a>
</p>

## Features

Named Shortcut is for anyone who keeps portable apps and files in their own folders and wants tidy desktop icons for them, the way an installer would make them.

<table>
  <tr>
    <td width="33%" valign="top"><h3>🖱️ In the right-click menu</h3>On every file and folder. On Windows 11 it's in the main menu, not under "Show more options".</td>
    <td width="33%" valign="top"><h3>🏷️ Named after the app</h3><code>Network_Toolkit_1.21.83_Portable.exe</code> becomes "Network Toolkit", with the app's own icon.</td>
    <td width="33%" valign="top"><h3>📄 Clean file names</h3>Files and folders get just their name: "Report", not "Report.pdf - Shortcut".</td>
  </tr>
  <tr>
    <td valign="top"><h3>♻️ No duplicates</h3>Running it again on the same item updates that shortcut instead of making a copy.</td>
    <td valign="top"><h3>📚 Several at once</h3>Select several files or folders and make all their shortcuts in one go.</td>
    <td valign="top"><h3>🔒 Per-user and signed</h3>No administrator rights. The program, menu handler and package are signed.</td>
  </tr>
</table>

### What you get on the desktop

- **Apps** get a desktop icon like an installer would make: a copy of their Start menu shortcut if they have one, otherwise a shortcut named from the app's own details (`EdgeIconOnlyFavorites.exe` → "Edge Icon-Only Favorites", `Network_Toolkit_1.21.83_Portable.exe` → "Network Toolkit"), with the app's icon.
- **Names from file names:** when an app has no usable name in its details, version numbers and words such as `x64`, `portable`, `setup` and `win64` are dropped from the file name and run-together words are split.
- **Other files and folders** get a shortcut with just their name, keeping the file type's own icon. A whole drive is named "Drive D" and so on.
- **Same name, different target:** if a shortcut with that name already points somewhere else, the new one is called "Name (2)" instead of replacing it.

### Where the menu entry goes

- **Windows 11:** the main right-click menu, through a small signed package (`NamedShortcut.msix`) and menu handler (`NamedShortcutMenu.dll`).
- **Windows 10**, or if Windows 11 won't take the package: the normal right-click menu (on Windows 11, under "Show more options").

## Download

<p>
  <a href="https://github.com/TechSavageWorks/Named-Shortcut/releases/latest"><b>⬇️ Get the latest release</b></a> · <a href="https://github.com/TechSavageWorks/Named-Shortcut/releases">All releases</a>
</p>

Get **NamedShortcut_Windows_x64_Portable.zip**. The release also lists each file on its own.

| File | What it is |
| --- | --- |
| `NamedShortcut_Windows_x64_Portable.zip` | Everything below in one zip, plus the `Assets\` icons for the package. Get this one. |
| `NamedShortcut.exe` | The program: the setup window and the shortcut maker. |
| `NamedShortcutMenu.dll` | The Windows 11 main-menu handler. |
| `NamedShortcut.msix` | Signed package that registers the handler with Windows 11. |
| `SHA256SUMS` | Hashes for all of the above. |

## Requirements

- Windows 10 or 11, x64.
- .NET Framework 4.8 (built into current Windows 10 and Windows 11).
- The main-menu entry needs Windows 11; on Windows 10 the entry goes in the normal right-click menu.

## Getting started

1. Extract the zip to a folder you'll keep, for example `D:\Apps\Named Shortcut`. The menu runs the program from there, so don't move or delete it afterwards.
2. Run `NamedShortcut.exe` and click **Add to right-click menu**. The window shows where the entry went.
3. Right-click any file or folder and pick **Create desktop shortcut**.

## How to use

- **Make a shortcut:** right-click a file, folder or app and pick **Create desktop shortcut**. It appears on your desktop straight away.
- **Several items:** select them all, right-click and pick **Create desktop shortcut** once.
- **Take it out of the menu:** run `NamedShortcut.exe` again and click **Remove**.
- **Move the folder:** click **Remove**, move the folder, then run `NamedShortcut.exe` from its new place and click **Add to right-click menu** again.
- **From a script:** `NamedShortcut.exe --install` and `NamedShortcut.exe --uninstall` add or remove the menu entry without opening the window. `NamedShortcut.exe "<path>" ...` makes shortcuts for the paths given.

<details>
<summary><b>How the Windows 11 main-menu entry works</b></summary>

On Windows 11, **Add to right-click menu** registers `NamedShortcut.msix` as a sparse package (`Add-AppxPackage -ExternalLocation <this folder>`). The package gives the app the identity Windows 11 needs for main-menu entries and points File Explorer at `NamedShortcutMenu.dll`, which starts `NamedShortcut.exe` with the selected paths. If the package can't be registered, or on Windows 10, it falls back to a per-user registry entry (shown under "Show more options" on Windows 11).
</details>

## Updates and settings

Named Shortcut doesn't check for updates or update itself. To update, run `NamedShortcut.exe` and click **Remove**, replace the files in its folder with the ones from the new zip, then click **Add to right-click menu** again.

It keeps no settings file. Everything it adds is for your user account only:

| What | Where |
| --- | --- |
| Menu entry (Windows 10, or "Show more options") | `HKCU\Software\Classes\*\shell\NamedDesktopShortcut` and `HKCU\Software\Classes\Directory\shell\NamedDesktopShortcut` |
| Windows 11 main-menu entry | The sparse package `TechSavageWorks.NamedShortcut`, pointing at the folder you ran it from |
| Shortcuts it makes | Your desktop |

## Troubleshooting

- **The entry is only under "Show more options" on Windows 11:** `NamedShortcut.msix` and `NamedShortcutMenu.dll` must be in the same folder as `NamedShortcut.exe`. If they are and Windows still refused the package, the message after **Add to right-click menu** shows what Windows said.
- **The menu entry stopped working:** the folder was probably moved or deleted. Put it back, or click **Remove** and **Add to right-click menu** again from where it is now.
- **"Couldn't create the shortcut":** the message lists each item that failed and why, for example a desktop folder it can't write to.

## Development

Read [AGENTS.md](AGENTS.md) first. The repository standard is in [docs/REPOSITORY_STANDARDS.md](docs/REPOSITORY_STANDARDS.md).

- `src/` the C# program (.NET Framework 4.8 WinForms).
- `src/menu/` the Windows 11 `IExplorerCommand` handler (plain Win32 C++, CLSID `FA22340A-E2FB-4464-A75F-76E767A8913E`).
- `src/msix/` the sparse package manifest and icons. The release workflow fills in the version and the signing certificate's subject as the publisher, packs it with `makeappx` and signs it.

Build the program (install the .NET SDK first, for example `winget install Microsoft.DotNet.SDK.8`):

```bat
src\build.bat
```

Build the menu handler with MinGW-w64:

```bash
sh src/menu/build.sh <outdir>
```

**Release:** in GitHub, **Actions → Release → Run workflow**, and enter a version such as `1.2.0`. The workflow builds everything, signs the exe, DLL and msix, and publishes the zip, the individual files and `SHA256SUMS`.
