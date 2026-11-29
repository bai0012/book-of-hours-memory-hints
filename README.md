# Memory Source Highlights / 回忆来源高亮

**0.1.1 · 预发布 / Pre-release · 当前分支 `feature/memory-source-highlights`**

[English](README_EN.md) · [Release](https://github.com/bai0012/book-of-hours-memory-hints/releases/tag/memory-source-highlights-v0.1.1) · [安装包](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/memory-source-highlights-v0.1.1/MemorySourceHighlights-Native-0.1.1.zip) · [源码包](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/memory-source-highlights-v0.1.1/MemorySourceHighlights-source-0.1.1.zip) · [分支与产品选择](docs/BRANCHES.md)

独立的回忆来源高亮 MOD。升级技艺时点击空回忆槽，或在任意位置中键单击教诲，高亮相容的现有回忆，以及能产出相容回忆的已掌握书籍和已调查物品。

## 安装与更新

支持已核验的 Windows x64、游戏 `2026.1.f.3`、Unity `2022.3.62f3` / Mono。使用**游戏原生 DLL MOD 管理器**，需要官方 **GHIRBI**；无需 BepInEx、Doorstop 或修改原版游戏文件，Harmony 2.3.6 已附带。

1. 关闭游戏，下载 **MemorySourceHighlights-Native-0.1.1.zip**，将整个 `MemorySourceHighlightsNative` 文件夹解压到：

   `%USERPROFILE%\AppData\LocalLow\Weather Factory\Book of Hours\mods`

2. 在原生管理器启用官方 GHIRBI 和 **Memory Source Highlights Native**，完全退出后重新启动。
3. 更新时关闭游戏后覆盖同名文件夹；同一个 MOD 的本地/工坊版仅启用一份。源码 ZIP 不是玩家安装包。

Book Memory Hints 0.2.2 与 0.3.0 二选一；高亮 MOD 使用不同文件夹，可独立或配合使用。完整目录结构、旧 BepInEx 迁移、工坊条目标识保留、升级/回退见 [安装说明](docs/INSTALLATION.md)。

## 使用

- **槽位方式：**研究（Consider）中放入技艺和教诲，点击空的回忆槽。魂质可尚未放入；研究需未开始，槽位活动且未封锁。
- **全局快捷方式：**在任意位置中键单击教诲，无需打开研究。按被点击教诲的性相筛选，不采用当前打开技艺的性相；左右键和拖拽保持原样。
- 来源需先正常阅读/调查，取得回忆后才放入槽位。提示不会把书籍/物品变成回忆，不保证已具备所有阅读/调查条件。
- 点击教诲/魂质槽或制作工作站回忆槽不追加来源；全局中键操作则独立于升级现场。

来源/详情提示遵循书籍掌握和物品发现规则。随机产出、动态表达式、自定义脚本和重写 UI 的组合可能需要适配；不改变配方匹配、升级消耗、实际物品性相或产出逻辑。

## 存档与知识

可独立记录调查知识于 `MemorySourceHighlights/discoveries`，并只读复用调查版的 `BookMemoryHints/discoveries`。没有独立记录的旧调查需重做一次；书籍原生掌握直接生效。

独立知识按角色累计，改名或切换语言不丢失，回退同角色旧存档不会撤销。独立目录不会保证随 Steam 原版云存档同步，迁移需另行备份。卸载保留知识文件，重置及导入关系见安装说明。

## 开发、验证与卸载

需要 .NET SDK 8 与本地正版游戏程序集：

```powershell
.\tools\bootstrap.ps1
.\tools\build-memory-source-highlights.ps1
.\tools\install-memory-source-highlights.ps1
```

构建生成 `artifacts/MemorySourceHighlights-Native-0.1.1.zip` 和源码 ZIP，不自动部署。安装脚本可用 `-ModsDir` 指定实际配置目录。卸载前关闭游戏；删除 `MemorySourceHighlightsNative` 或单独运行 `tools/uninstall-memory-source-highlights.ps1` 后重启。其他 MOD 和官方 GHIRBI 保留。

[开发环境与复现](docs/DEVELOPMENT.md) · [功能/技术说明](docs/MEMORY_SOURCE_HIGHLIGHTS.md) · [验证记录与边界](docs/MEMORY_SOURCE_HIGHLIGHTS_TECHNICAL.md) · [故障排查](docs/TROUBLESHOOTING.md) · [发布约定](docs/RELEASING.md)

原生检查使用隔离游戏副本、合成实例/受限替身；完整实际游玩、真实鼠标、保存/读档和所有第三方组合仍需确认。初始调查文档保留作历史依据，当前行为以本分支说明与代码为准。

日志搜索 `[Memory Source Highlights]`；详细诊断变量为 `BOH_MEMORY_SOURCES_DEBUG=1`，设置后重启游戏进程。

源码采用 [MIT](LICENSE)；原版图像与截图归原权利人，不适用源码 MIT，见 [图像来源](ASSET_CREDITS.md)。编译制品只上传 Release，不进入 Git 历史。GitHub 发布不会自动更新 Steam 工坊。
