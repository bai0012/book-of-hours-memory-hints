# 安装、升级和卸载 / Install, update and remove

## 前提与目录

支持已核验的 Windows x64《司辰之书》`2026.1.f.3`、Unity `2022.3.62f3` / Mono。三个版本均使用**游戏内置 DLL MOD 加载器**，需要安装并启用官方 **GHIRBI**。Harmony 2.3.6 已随包提供；无需 BepInEx、Doorstop 或编辑原版游戏文件。

默认 MOD 目录：

```text
%USERPROFILE%\AppData\LocalLow\Weather Factory\Book of Hours\mods
```

可在游戏设置中使用“浏览文件”定位实际配置目录。自定义配置/存档位置请使用游戏实际目录，不要复制到 Steam 游戏安装目录的 `bh_Data`。脚本的 `-GameDir` 指安装目录，`-ModsDir` 指本地 MOD 目录，两者不同。

## 安装

1. 在 [分支与下载](BRANCHES.md) 选择产品，下载其 Native ZIP，关闭游戏。
2. 解压后，将**整个 MOD 文件夹**放入 `mods`，不要多套一层发布包目录，不要只复制 DLL。
3. 在原生 MOD 管理器中启用官方 GHIRBI 和对应 MOD；相同 MOD 的工坊版/本地版仅启用一份。
4. 完全退出并重新启动游戏。仅重新载入存档不会重新加载 DLL。

```text
mods/
  BookMemoryHintsNative/            # 0.2.2 或 0.3.0，二选一
    synopsis.json
    cover.png
    dll/
      BookMemoryHintsNative.dll
      0Harmony.dll
      Harmony.LICENSE
  MemorySourceHighlightsNative/     # 独立，可选
    synopsis.json
    cover.png
    dll/
      MemorySourceHighlightsNative.dll
      0Harmony.dll
      Harmony.LICENSE
```

## 升级与工坊

关闭游戏后，把新包覆盖到同名文件夹。先确认旧工坊副本没有同时启用；升级 0.2.2 → 0.3.0 也仍使用同名书籍 MOD 文件夹。

从旧 0.1.0 BepInEx 书籍版迁移时，只移除本插件的 `BepInEx/plugins/BookMemoryHints/BookMemoryHints.dll`。共享 BepInEx 和其他插件可以保留，避免旧入口与原生入口重复加载。

工坊上传需要包根目录的 `cover.png`。更新自己已发布的条目时，保留原文件夹的 `serapeum_catalogue_number.txt`，它标识原工坊条目；覆盖升级不会主动删除它。卸载前若将来还需更新该条目，请另行备份此文件。

## 旧存档与独立知识

- 三个版本都直接识别书籍原生掌握状态，旧存档已掌握书籍无需再读。
- 0.2.2 不保存额外知识。0.3.0 和高亮 MOD 的家具/物品需要成功调查并实际产出对应回忆后才解锁；没有独立记录的旧调查需要重做一次。
- 独立记录分别位于实际存档目录下的 `BookMemoryHints/discoveries` 和 `MemorySourceHighlights/discoveries`。高亮版只读复用前者，仍只写自己的目录。
- 记录按角色累计；改名/切换语言不改变身份，回滚同角色旧存档不会撤销知识。独立目录不保证由原版 Steam 云存档同步，换电脑需自行一并备份。

## 卸载、回退与重置

关闭游戏，删除相应 MOD 文件夹并重启，或使用本分支开发说明列出的卸载脚本。脚本保留官方 GHIRBI、其他 MOD、共享加载器与独立知识记录。原版存档没有增加 MOD 字段，无需编辑存档。

回退书籍版可关闭游戏后覆盖为 0.2.2；保留的 0.3.0 调查记录不会让 0.2.2 显示物品回忆。要重置知识，关闭游戏后删除对应角色的独立 JSON 及 `.bak`，不要删除原版存档。若两个知识目录都有相同记录，高亮 MOD 仍可从另一个目录读取；仅删自己的目录不保证完全隐藏已知物品。

## English

Install the official **GHIRBI** mod and enable it. Extract the complete Native ZIP mod folder into the game's actual `mods` directory, enable the mod in the built-in manager, then fully restart the game. No BepInEx is required. Keep only one local/Workshop copy of each mod enabled.

Book Memory Hints 0.2.2 and 0.3.0 share a folder: choose one version. Memory Source Highlights has a different folder and can coexist. Close the game before updating or removing files. Preserve `serapeum_catalogue_number.txt` when updating your own Workshop entry.

Native saves are not extended. Mastered books work immediately. Investigation knowledge, when used, is stored in separate per-character directories and should be backed up separately. Uninstalling preserves this knowledge; removing it is optional. The highlighter can still read knowledge retained by the other mod, so deleting only its own directory does not fully reset imported knowledge.
