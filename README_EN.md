# Memory Source Highlights

**0.1.1 · Pre-release · branch `feature/memory-source-highlights`**

[简体中文](README.md) · [Release](https://github.com/bai0012/book-of-hours-memory-hints/releases/tag/memory-source-highlights-v0.1.1) · [Native ZIP](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/memory-source-highlights-v0.1.1/MemorySourceHighlights-Native-0.1.1.zip) · [Source ZIP](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/memory-source-highlights-v0.1.1/MemorySourceHighlights-source-0.1.1.zip) · [Choose a branch/product](docs/BRANCHES.md)

An independent source-highlighting mod. Click an empty skill-upgrade Memory slot, or middle-click a Lesson anywhere, to highlight compatible existing memories and known books/items that produce them.

## Install and update

Verified target: Windows x64, Book of Hours `2026.1.f.3`, Unity `2022.3.62f3` / Mono. Uses the **built-in native DLL mod loader** and requires official **GHIRBI**. No BepInEx, Doorstop or original-game-file edits are required. Harmony 2.3.6 is included.

1. Close the game. Extract the complete `MemorySourceHighlightsNative` folder from **MemorySourceHighlights-Native-0.1.1.zip** into:

   `%USERPROFILE%\AppData\LocalLow\Weather Factory\Book of Hours\mods`

2. Enable official GHIRBI and **Memory Source Highlights Native** in the game's mod manager, then fully exit and restart. Reloading a save does not reload DLLs.
3. Close the game before updating and overwrite the same folder. Enable only one Workshop/local copy of each mod. Source ZIPs are for developers, not player installation.

Choose either Book Memory Hints 0.2.2 or 0.3.0; they share one folder. Memory Source Highlights is a separate optional mod. See [installation](docs/INSTALLATION.md) for layout, migration, Workshop identifiers and rollback.

## Use

- **Slot:** insert a Skill and a Lesson in Consider and click an empty Memory slot. Soul is optional at this stage. Research must be unstarted and the slot active/unblocked.
- **Global shortcut:** middle-click a Lesson anywhere. No open research window is needed. Matching follows that Lesson's Powers; left/right clicks and dragging keep native behavior.
- Read/investigate a highlighted source normally, then use its resulting memory. Highlighting does not change slot acceptance or guarantee that all reading/investigation requirements are available.

Unmastered books and undiscovered/shrouded items remain hidden. Random or dynamic rewards, scripted production and UI replacements may be unsupported. This mod does not change actual item aspects, recipe acceptance, upgrade costs or rewards.

## Saves and knowledge

The mod stores its own investigation knowledge under `MemorySourceHighlights/discoveries` and can read Book Memory Hints 0.3.0 records without overwriting them. Items lacking a record need one new investigation. Book mastery works immediately.

Knowledge is cumulative per character and survives renaming/language changes. Loading an older save of that character does not roll it back. Back up these directories separately when moving saves; native Steam cloud saves do not guarantee their synchronization. Uninstalling preserves knowledge.

## Build, verify and remove

Use .NET SDK 8 and your own game assemblies. The build script does not install automatically:

```powershell
.\tools\bootstrap.ps1
.\tools\build-memory-source-highlights.ps1
.\tools\install-memory-source-highlights.ps1
```

Output: `artifacts/MemorySourceHighlights-Native-0.1.1.zip` and a source ZIP. Use `-GameDir` for the game installation, `-ModsDir` for a custom mod directory. To remove the mod, close the game, delete `MemorySourceHighlightsNative` or separately run `tools/uninstall-memory-source-highlights.ps1`, then restart. Other mods and GHIRBI remain installed.

[Development](docs/DEVELOPMENT.md) · [Implementation](docs/MEMORY_SOURCE_HIGHLIGHTS.md) · [Validation scope](docs/MEMORY_SOURCE_HIGHLIGHTS_TECHNICAL.md) · [Troubleshooting](docs/TROUBLESHOOTING.md) · [Release policy](docs/RELEASING.md)

Native probes use an isolated game/profile and controlled fixtures. They do not constitute a full playthrough, hardware mouse test, save/reload acceptance or exhaustive third-party compatibility testing. Report versions, reproduction steps and relevant `Player.log` lines; remove personal information first.

Log prefix: `[Memory Source Highlights]`. Debug variable: `BOH_MEMORY_SOURCES_DEBUG=1` (restart the process).

Source code is [MIT](LICENSE). Game artwork and screenshots are excluded; see [asset credits](ASSET_CREDITS.md). Compiled artifacts are release assets only. Publishing on GitHub does not update Steam Workshop.
