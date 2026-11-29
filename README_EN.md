# Book Memory Hints

**0.2.2 · Stable · branch `main`**

[简体中文](README.md) · [Release](https://github.com/bai0012/book-of-hours-memory-hints/releases/tag/v0.2.2) · [Native ZIP](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/v0.2.2/BookMemoryHints-Native-0.2.2.zip) · [Source ZIP](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/v0.2.2/BookMemoryHints-source-0.2.2.zip) · [Choose a branch/product](docs/BRANCHES.md)

Show reading memories in the native aspect bar for mastered books. Hover or click a memory to see its localized name, description, native aspect icons and values. Unmastered books stay hidden. Version 0.2.2 updates documentation and release guidance; gameplay behavior is unchanged from 0.2.1.

## Install and update

Verified target: Windows x64, Book of Hours `2026.1.f.3`, Unity `2022.3.62f3` / Mono. Uses the **built-in native DLL mod loader** and requires official **GHIRBI**. No BepInEx, Doorstop or original-game-file edits are required. Harmony 2.3.6 is included.

1. Close the game. Extract the complete `BookMemoryHintsNative` folder from **BookMemoryHints-Native-0.2.2.zip** into:

   `%USERPROFILE%\AppData\LocalLow\Weather Factory\Book of Hours\mods`

2. Enable official GHIRBI and **Book Memory Hints Native** in the game's mod manager, then fully exit and restart. Reloading a save does not reload DLLs.
3. Close the game before updating and overwrite the same folder. Enable only one Workshop/local copy of each mod. Source ZIPs are for developers, not player installation.

Choose either Book Memory Hints 0.2.2 or 0.3.0; they share one folder. Memory Source Highlights is a separate optional mod. See [installation](docs/INSTALLATION.md) for layout, migration, Workshop identifiers and rollback.

## Use

Select a mastered book and inspect the added memory icon. Native localized names, descriptions, aspect images and values appear in the preview.

Unmastered books and undiscovered/shrouded items remain hidden. Random or dynamic rewards, scripted production and UI replacements may be unsupported. This mod does not change actual item aspects, recipe acceptance, upgrade costs or rewards.

## Saves and knowledge

No extra reading history is saved. Existing mastered books work immediately, without adding fields to native saves.

This stable build supplies book-detail hints only. Investigation hints and source highlighting are separate choices in the branch index.

## Build, verify and remove

Use .NET SDK 8 and your own game assemblies. The build script does not install automatically:

```powershell
.\tools\bootstrap.ps1
.\tools\build.ps1
.\tools\install.ps1
```

Output: `artifacts/BookMemoryHints-Native-0.2.2.zip` and a source ZIP. Use `-GameDir` for the game installation, `-ModsDir` for a custom mod directory. To remove the mod, close the game, delete `BookMemoryHintsNative` or separately run `tools/uninstall.ps1`, then restart. Other mods and GHIRBI remain installed.

[Development](docs/DEVELOPMENT.md) · [Implementation](docs/NATIVE_LOADER.md) · [Validation scope](docs/VALIDATION.md) · [Troubleshooting](docs/TROUBLESHOOTING.md) · [Release policy](docs/RELEASING.md)

Native probes use an isolated game/profile and controlled fixtures. They do not constitute a full playthrough, hardware mouse test, save/reload acceptance or exhaustive third-party compatibility testing. Report versions, reproduction steps and relevant `Player.log` lines; remove personal information first.

Log prefix: `[Book Memory Hints]`. Debug variable: `BOH_MEMORY_HINTS_DEBUG=1` (restart the process).

Source code is [MIT](LICENSE). Game artwork and screenshots are excluded; see [asset credits](ASSET_CREDITS.md). Compiled artifacts are release assets only. Publishing on GitHub does not update Steam Workshop.
