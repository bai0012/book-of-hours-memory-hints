# Aspect Intersection Filter

**0.1.1 · Development · `feature/aspect-intersection-filter`**

[简体中文](README.md) · [Implementation and validation](docs/aspect-intersection-filter.md) · [Other mods](docs/BRANCHES.md)

An independent Book of Hours UI mod. **Middle-click aspect icons to persistently highlight items containing ALL selected aspects. Left-click empty space to clear.**

Middle-click **Forge**, then **Tool**: only items containing both receive a gold border. Middle-click either aspect again to remove it. No added condition bar, counter or panel.

## Behavior

- Each criterion means **at least one point**. Clicking Forge 6 requests Forge presence, not a minimum of six.
- Criteria combine with **AND**. Custom content aspects work without a fixed list.
- Uses **actual current item aspects**, including mutations. Does not predict reading, crafting or investigation rewards.
- Searches visible world items and visible input/output areas. Shrouded items, hidden contents and non-item payloads are excluded.
- Updates after item, aspect, catalogue and window changes. Scene changes, loading another game and exiting clear the filter; criteria are not saved.
- Left-click empty tabletop or a native blank panel to clear. Removing the final criterion also clears. Right-clicking, background dragging and normal item clicks do not clear it.
- Native aspect tooltips remain available. Their repeating single-aspect hover pulses are suppressed while filtering so they do not obscure the intersection.

## Native installation

Verified on Windows x64, game `2026.1.f.3`, Unity `2022.3.62f3` / Mono. Requires **official GHIRBI and the built-in DLL loader**. No BepInEx; Harmony 2.3.6 is included.

1. Close the game. Extract the complete `AspectIntersectionFilterNative` folder from `AspectIntersectionFilter-Native-0.1.1.zip` into:

   `%USERPROFILE%\AppData\LocalLow\Weather Factory\Book of Hours\mods`

2. Enable official **GHIRBI** and **Aspect Intersection Filter Native** in the mod menu.
3. Fully quit and restart. Close the game before overwriting the folder for updates; enable only one local/Workshop copy.

To uninstall, close the game, delete `AspectIntersectionFilterNative` and restart, or run `tools/uninstall-aspect-intersection-filter.ps1`. No save changes, extra records, recipe changes, actual aspect changes, quantity changes or native material changes.

This is a separate fourth feature branch and may coexist with the book detail and memory source mods. This shortcut targets **aspect icons**; Memory Source Highlights targets **Lesson cards**. No independent Release is published yet; see the branch index for existing products.

## Build and validate

Requires .NET SDK 8 and locally installed game assemblies. Game DLLs are not redistributed.

```powershell
.\tools\bootstrap.ps1
.\tools\build-aspect-intersection-filter.ps1
# Optional deployment; close the game first
.\tools\install-aspect-intersection-filter.ps1
# Native integration in an isolated game copy and profile
.\tools\test-aspect-intersection-filter.ps1
```

Output: `artifacts/AspectIntersectionFilter-Native-0.1.1.zip`; building does not install. Scripts accept `-GameDir`; deployment scripts accept `-ModsDir`. Use `AspectIntersectionFilter.sln`. Original book projects and tools remain available but are not included in this mod package.

83 logic checks and 33 isolated native checks pass, including Unity event dispatch through the real artwork child Button. Chinese/English culture switching and coexistence with Book Memory Hints 0.3.0 and Memory Source Highlights 0.1.1 were checked. The probe uses real native content/prefabs and bounded catalogue doubles. Full physical mouse play, all furniture layouts, loading flows and arbitrary third-party combinations still require playtesting; see the implementation document.

Set `BOH_ASPECT_FILTER_DEBUG=1` before launching for logs prefixed `[Aspect Intersection Filter]`. If inactive, check GHIRBI, enablement, folder nesting and a full restart. Unsupported UI versions log an error and disable the mod.

Source: [MIT](LICENSE). Cover artwork reuses the credited Memory: Revelation image; see [asset credits](ASSET_CREDITS.md). Binaries, test copies and decompilation outputs stay out of Git; artifacts belong in GitHub Releases.
