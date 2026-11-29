# 回忆来源高亮 / Memory Source Highlights

0.1.1 预发布版，独立于 Book Memory Hints 的原生 DLL MOD。支持已核验的《司辰之书》`2026.1.f.3`、Unity `2022.3.62f3` / Windows Mono。

**本分支发布：**[Release](https://github.com/bai0012/book-of-hours-memory-hints/releases/tag/memory-source-highlights-v0.1.1) · [安装包](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/memory-source-highlights-v0.1.1/MemorySourceHighlights-Native-0.1.1.zip) · [English](../README_EN.md) · [更新记录](MEMORY_SOURCE_HIGHLIGHTS_CHANGELOG.md)

## 使用

**全局快捷操作（0.1.1 新增）：在任意位置用鼠标中键单击教诲。** 无需打开研究或放入技艺；按这张教诲的性相，高亮相容的现有回忆，以及能产出相容回忆的已掌握书籍、已调查物品。教诲留在原处，不会因为快捷操作被放入/移出槽位；左右键保持原版行为，拖拽不触发。

也可以沿用原来的槽位操作：

1. 打开“研究”（Consider），放入要升级的技艺和教诲。
2. 点击一个空的回忆槽位；魂质可以尚未放入。
3. 原版继续高亮可放入的现有回忆，同时额外高亮能产出合适回忆的**已掌握书籍**和**已成功调查物品**。
4. 先阅读或调查这些来源，取得回忆后，再把回忆放入升级槽位。

匹配的是产出的回忆是否满足当前槽位，不是书籍或物品自身的性相。所有高亮使用原版短时提示效果和节流。高亮来源仍需经过正常阅读/调查，不会变成可以直接塞进回忆槽的物品。

未掌握书籍、未调查物品、遮蔽物品不提示。槽位操作要求研究中放入技艺和教诲，且目标回忆槽为空、未封锁、研究未开始；点击教诲/魂质槽或工作站回忆槽不追加来源。全局中键快捷操作独立按被点击教诲的性相筛选，不采用当前打开技艺的性相；遮蔽、已失效或不具备可识别性相的教诲不触发快捷操作。

## 原生安装

需要游戏官方 **GHIRBI**。无需 BepInEx、Doorstop，也不修改原版游戏文件。

1. 关闭游戏，解压 `MemorySourceHighlights-Native-0.1.1.zip`。
2. 将完整的 `MemorySourceHighlightsNative` 文件夹放入：

   `%USERPROFILE%\AppData\LocalLow\Weather Factory\Book of Hours\mods`

3. 在原生 MOD 管理器中启用 **GHIRBI** 和 **Memory Source Highlights Native**，完整退出并重启。

正确结构：

```text
mods/
  MemorySourceHighlightsNative/
    synopsis.json
    cover.png
    dll/
      MemorySourceHighlightsNative.dll
      0Harmony.dll
      Harmony.LICENSE
```

可以和 Book Memory Hints 同时使用：一个负责详情栏，一个负责升级槽位的来源高亮。没有对原书籍 MOD 的 DLL 依赖，文件夹和 Harmony 标识也不同。同一个 MOD 的本地版和工坊版只启用一份。

## 防剧透与调查记录

书籍直接利用原生 `mastery.*`，旧存档已掌握书籍无需再读。

物品只在成功调查并实际产出对应回忆后解锁。同角色、同种物品的其他实例共享知识；新角色不继承。该 MOD 自行观察调查结果，独立记录于：

```text
<游戏当前存档目录>/MemorySourceHighlights/discoveries/<角色哈希>.json
```

若已使用 Book Memory Hints 0.3.0 的调查功能，本 MOD 会**只读复用**同角色 `BookMemoryHints/discoveries` 文件中的已发现信息。两个 MOD 各自保存各自的文件，不相互覆盖。

旧存档在安装本功能前的物品调查无法可靠回溯；没有独立记录的物品需再调查一次。原版存档不添加字段。知识按角色累计，读取同角色旧备份不撤销；这些目录不会自动随 Steam 原版存档同步，换电脑需一并备份。

## 编译、部署与验证

需要 .NET SDK 8 和本地正版游戏程序集；可先运行 `tools/bootstrap.ps1` 安装项目本地 SDK。

```powershell
.\tools\build-memory-source-highlights.ps1
.\tools\install-memory-source-highlights.ps1

# 自定义游戏位置或存档目录
.\tools\build-memory-source-highlights.ps1 -GameDir 'B:\SteamLibrary\steamapps\common\Book of Hours'
.\tools\install-memory-source-highlights.ps1 -ModsDir 'C:\your\mods'

# 独立游戏副本与独立 Unity 配置目录中的原生集成检查
.\tools\test-memory-source-highlights.ps1
# 同时启用已安装在测试配置中的书籍详情 MOD，检查共存
.\tools\test-memory-source-highlights.ps1 -WithBookMemoryHints
```

构建脚本生成 `artifacts/MemorySourceHighlights-Native-0.1.1.zip` 和源码 ZIP。不会自动安装或上传发布；安装脚本不会替玩家改正式启用列表。

关闭游戏后删除 `mods/MemorySourceHighlightsNative`，或执行 `tools/uninstall-memory-source-highlights.ps1` 卸载。独立知识文件默认保留；关闭游戏后可删除本 MOD 的 `MemorySourceHighlights/discoveries` 以重置，Book Memory Hints 的记录由其自行管理。

日志搜索 `[Memory Source Highlights]`。设置环境变量 `BOH_MEMORY_SOURCES_DEBUG=1` 后启动游戏，可记录每次匹配的原版物品数、额外来源数和跳过的不支持效果。

技术依据、支持边界和验证结果见随包的 `docs/MEMORY_SOURCE_HIGHLIGHTS_TECHNICAL.md`，或仓库 `docs/MEMORY_SOURCE_HIGHLIGHTS_TECHNICAL.md`。

## English

Place a Skill and a Lesson in **Consider**, then click an empty **Memory** slot. Existing compatible memories keep their native highlighting. The mod additionally highlights mastered books and successfully investigated items whose resulting memories fit that exact slot. Read or investigate a highlighted source normally, then use the resulting memory to upgrade the Skill.

**New in 0.1.1: middle-click a Lesson anywhere** to highlight memories and known sources matching that Lesson's Powers. You do not need to open Consider or insert a Skill. The shortcut leaves the Lesson in place; left/right clicks retain native behavior, and dragging does not activate it. It uses the clicked Lesson's Powers even when a different Skill is open in Consider.

This is an independent native DLL mod requiring official **GHIRBI**. Extract `MemorySourceHighlightsNative` into the game's `mods` folder, enable it in the built-in mod manager, and restart the game. BepInEx is not required. It can run alongside Book Memory Hints.

Unmastered books and undiscovered or shrouded items remain hidden. Discovery knowledge is stored separately per character under `MemorySourceHighlights/discoveries`; existing Book Memory Hints 0.3.0 knowledge is reused read-only. Native saves are unchanged. Items previously investigated without such records need one new investigation. Back up the discovery directories separately when moving saves to another computer.

Highlighting does not change slot acceptance, skill-upgrade costs, reading rewards, item consumption, or save fields. Random/dynamic outputs and scripted memory production outside the standard reading/scrutiny triggers are conservatively unsupported.
