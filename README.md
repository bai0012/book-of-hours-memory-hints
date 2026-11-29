# Book Memory Hints / 书籍阅读回忆提示

**0.2.2 · 稳定版 / Stable · 当前分支 `main`**

[English](README_EN.md) · [Release](https://github.com/bai0012/book-of-hours-memory-hints/releases/tag/v0.2.2) · [安装包](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/v0.2.2/BookMemoryHints-Native-0.2.2.zip) · [源码包](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/v0.2.2/BookMemoryHints-source-0.2.2.zip) · [分支与产品选择](docs/BRANCHES.md)

选中已掌握书籍，在原版性相栏显示其阅读回忆；悬浮或点击回忆图标，可查看当前语言的名称、描述、性相图片与数值。未掌握书籍不显示回忆。0.2.2 为文档与发布说明修订，功能沿用 0.2.1。

## 安装与更新

支持已核验的 Windows x64、游戏 `2026.1.f.3`、Unity `2022.3.62f3` / Mono。使用**游戏原生 DLL MOD 管理器**，需要官方 **GHIRBI**；无需 BepInEx、Doorstop 或修改原版游戏文件，Harmony 2.3.6 已附带。

1. 关闭游戏，下载 **BookMemoryHints-Native-0.2.2.zip**，将整个 `BookMemoryHintsNative` 文件夹解压到：

   `%USERPROFILE%\AppData\LocalLow\Weather Factory\Book of Hours\mods`

2. 在原生管理器启用官方 GHIRBI 和 **Book Memory Hints Native**，完全退出后重新启动。
3. 更新时关闭游戏后覆盖同名文件夹；同一个 MOD 的本地/工坊版仅启用一份。源码 ZIP 不是玩家安装包。

Book Memory Hints 0.2.2 与 0.3.0 二选一；高亮 MOD 使用不同文件夹，可独立或配合使用。完整目录结构、旧 BepInEx 迁移、工坊条目标识保留、升级/回退见 [安装说明](docs/INSTALLATION.md)。

## 使用

选中已掌握书籍，查看追加的回忆图标。回忆悬浮详情使用原版图像、字体、间距和性相数值，跟随游戏语言；切换物品/语言时刷新。

只提示已掌握书籍的支持阅读奖励，排除初读教诲和 intro。随机产出、动态表达式、自定义脚本和重写 UI 的组合可能需要适配；不改变配方匹配、升级消耗、实际物品性相或产出逻辑。

## 存档与知识

本版不保存额外阅读记录。旧存档已掌握书籍直接生效；没有原版存档字段写入。

本稳定版只负责书籍详情，不包含家具调查记录或来源高亮；需要其他功能时按分支索引选择产品。

## 开发、验证与卸载

需要 .NET SDK 8 与本地正版游戏程序集：

```powershell
.\tools\bootstrap.ps1
.\tools\build.ps1
.\tools\install.ps1
```

构建生成 `artifacts/BookMemoryHints-Native-0.2.2.zip` 和源码 ZIP，不自动部署。安装脚本可用 `-ModsDir` 指定实际配置目录。卸载前关闭游戏；删除 `BookMemoryHintsNative` 或单独运行 `tools/uninstall.ps1` 后重启。其他 MOD 和官方 GHIRBI 保留。

[开发环境与复现](docs/DEVELOPMENT.md) · [功能/技术说明](docs/NATIVE_LOADER.md) · [验证记录与边界](docs/VALIDATION.md) · [故障排查](docs/TROUBLESHOOTING.md) · [发布约定](docs/RELEASING.md)

原生检查使用隔离游戏副本、合成实例/受限替身；完整实际游玩、真实鼠标、保存/读档和所有第三方组合仍需确认。初始调查文档保留作历史依据，当前行为以本分支说明与代码为准。

日志搜索 `[Book Memory Hints]`；详细诊断变量为 `BOH_MEMORY_HINTS_DEBUG=1`，设置后重启游戏进程。

源码采用 [MIT](LICENSE)；原版图像与截图归原权利人，不适用源码 MIT，见 [图像来源](ASSET_CREDITS.md)。编译制品只上传 Release，不进入 Git 历史。GitHub 发布不会自动更新 Steam 工坊。
