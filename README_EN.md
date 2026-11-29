# Book Memory Hints

**0.3.0 · Pre-release · branch `feature/consider-memory-hints`**

[简体中文](README.md) · [Release](https://github.com/bai0012/book-of-hours-memory-hints/releases/tag/v0.3.0) · [Native ZIP](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/v0.3.0/BookMemoryHints-Native-0.3.0.zip) · [Source ZIP](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/v0.3.0/BookMemoryHints-source-0.3.0.zip) · [Choose a branch/product](docs/BRANCHES.md)

Adds furniture and item investigation hints to the book-detail mod. An item reward is revealed after a successful investigation actually produces that memory. Knowledge is shared by item type within the same character. Book hints still use native mastery.

## Install and update

Verified target: Windows x64, Book of Hours `2026.1.f.3`, Unity `2022.3.62f3` / Mono. Uses the **built-in native DLL mod loader** and requires official **GHIRBI**. No BepInEx, Doorstop or original-game-file edits are required. Harmony 2.3.6 is included.

1. Close the game. Extract the complete `BookMemoryHintsNative` folder from **BookMemoryHints-Native-0.3.0.zip** into:

   `%USERPROFILE%\AppData\LocalLow\Weather Factory\Book of Hours\mods`

2. Enable official GHIRBI and **Book Memory Hints Native** in the game's mod manager, then fully exit and restart. Reloading a save does not reload DLLs.
3. Close the game before updating and overwrite the same folder. Enable only one Workshop/local copy of each mod. Source ZIPs are for developers, not player installation.

Choose either Book Memory Hints 0.2.2 or 0.3.0; they share one folder. Memory Source Highlights is a separate optional mod. See [installation](docs/INSTALLATION.md) for layout, migration, Workshop identifiers and rollback.

## Use

Select a mastered book and inspect the added memory icon. Native localized names, descriptions, aspect images and values appear in the preview. Investigate furniture/items successfully once to reveal their supported memory rewards.

Unmastered books and undiscovered/shrouded items remain hidden. Random or dynamic rewards, scripted production and UI replacements may be unsupported. This mod does not change actual item aspects, recipe acceptance, upgrade costs or rewards.

## Saves and knowledge

Investigation knowledge is stored separately under `BookMemoryHints/discoveries` in the actual save profile. Old items without a discovery record need one new investigation; mastered books do not need rereading.

Knowledge is cumulative per character and survives renaming/language changes. Loading an older save of that character does not roll it back. Back up these directories separately when moving saves; native Steam cloud saves do not guarantee their synchronization. Uninstalling preserves knowledge.

## Build, verify and remove

Use .NET SDK 8 and your own game assemblies. The build script does not install automatically:

```powershell
.\tools\bootstrap.ps1
.\tools\build.ps1
.\tools\install.ps1
```

Output: `artifacts/BookMemoryHints-Native-0.3.0.zip` and a source ZIP. Use `-GameDir` for the game installation, `-ModsDir` for a custom mod directory. To remove the mod, close the game, delete `BookMemoryHintsNative` or separately run `tools/uninstall.ps1`, then restart. Other mods and GHIRBI remain installed.

[Development](docs/DEVELOPMENT.md) · [Implementation](docs/INVESTIGATION_MEMORIES.md) · [Validation scope](docs/VALIDATION.md) · [Troubleshooting](docs/TROUBLESHOOTING.md) · [Release policy](docs/RELEASING.md)

Native probes use an isolated game/profile and controlled fixtures. They do not constitute a full playthrough, hardware mouse test, save/reload acceptance or exhaustive third-party compatibility testing. Report versions, reproduction steps and relevant `Player.log` lines; remove personal information first.

Log prefix: `[Book Memory Hints]`. Debug variable: `BOH_MEMORY_HINTS_DEBUG=1` (restart the process).

Source code is [MIT](LICENSE). Game artwork and screenshots are excluded; see [asset credits](ASSET_CREDITS.md). Compiled artifacts are release assets only. Publishing on GitHub does not update Steam Workshop.
