# Aspect Intersection Filter / 性相交集筛选

**0.1.1 · 开发版 · 分支 `feature/aspect-intersection-filter`**

[English](README_EN.md) · [实现与验证](docs/aspect-intersection-filter.md) · [其他 MOD](docs/BRANCHES.md)

《司辰之书》的独立界面 MOD。**中键点击性相图标，持续高亮同时拥有全部所选性相的物品；左键点击空白处取消。**

例如，中键点“铸”，再中键点“工具”，只为两者兼具的物品显示金色边框。再次中键点同一性相会移除该条件。没有新增条件栏、计数器或面板。

## 使用

- 每项表示该性相**至少 1 点**。点击“铸 6”仍按“拥有铸”筛选，不要求达到 6。
- 条件取交集（AND），支持任意原版可点击性相及内容 MOD 定义的性相。
- 读取物品**实际拥有的当前性相**，包括变异；不推测阅读、制作或调查的回忆产出。
- 搜索可见世界物品、打开的输入槽与输出区域；不揭示遮蔽物品或隐藏内容。
- 新增、消耗、移动、性相变更及窗口开关后刷新。加载另一局、场景切换或退出时清除，不保存条件。
- 左键点桌面空白或原生空白面板可取消；移除最后一个条件也可取消。右键、背景拖动和普通物品点击不会取消。
- 筛选期间保留原版性相详情，暂停这些图标的单性相循环脉冲，避免遮盖交集结果。

## 原生安装与卸载

已核验 Windows x64、游戏 `2026.1.f.3`、Unity `2022.3.62f3` / Mono。使用**游戏原生 DLL 加载器与官方 GHIRBI**，无需 BepInEx；Harmony 2.3.6 随包附带。

1. 关闭游戏。将 `AspectIntersectionFilter-Native-0.1.1.zip` 中完整的 `AspectIntersectionFilterNative` 文件夹解压到：

   `%USERPROFILE%\AppData\LocalLow\Weather Factory\Book of Hours\mods`

2. 在原生 MOD 菜单启用官方 **GHIRBI** 与 **Aspect Intersection Filter Native**。
3. 完全退出并重启游戏。更新时关闭游戏后覆盖同名文件夹；同一个 MOD 的本地/工坊副本只启用一份。

卸载时关闭游戏，删除 `AspectIntersectionFilterNative` 后重启，或运行 `tools/uninstall-aspect-intersection-filter.ps1`。不修改存档、配方、实际性相、数量或原版图片材质，无需清理额外记录。

这是独立的第四个功能分支，可与书籍回忆提示、回忆来源高亮配合使用。本 MOD 中键点**性相图标**，来源高亮 MOD 中键点**教诲卡牌**。开发版尚无独立 Release；现有产品下载见分支索引。

## 构建与验证

需要 .NET SDK 8 与本地正版游戏程序集，不分发游戏 DLL。

```powershell
.\tools\bootstrap.ps1
.\tools\build-aspect-intersection-filter.ps1
# 可选：关闭游戏后部署到玩家配置目录
.\tools\install-aspect-intersection-filter.ps1
# 隔离游戏副本与 Unity 配置目录中的原生检查
.\tools\test-aspect-intersection-filter.ps1
```

输出 `artifacts/AspectIntersectionFilter-Native-0.1.1.zip`，构建不自动部署。脚本支持 `-GameDir`，安装/卸载另支持 `-ModsDir`。独立解决方案为 `AspectIntersectionFilter.sln`；原书籍项目与工具保留，不属于本安装包。

83 项筛选逻辑与 33 项隔离原生集成检查通过，新增原生图片子按钮的 Unity 事件分发检查；已检查中英切换与 Book Memory Hints 0.3.0、Memory Source Highlights 0.1.1 共存。测试使用真实内容/原生预制体与受限目录替身。完整实鼠标游玩、各类家具布局、真实读档流程及全部第三方组合仍需实际验证，见实现文档。

启动游戏进程前设置 `BOH_ASPECT_FILTER_DEBUG=1` 可启用诊断，日志前缀 `[Aspect Intersection Filter]`。完全无效时检查 GHIRBI、启用状态、目录嵌套及完全重启；不支持的新 UI 版本会记录错误并停用 MOD。

源码 [MIT](LICENSE)；封面复用原版“回忆：启示”，见 [图像来源](ASSET_CREDITS.md)。编译制品、游戏副本与反编译输出不提交 Git，制品仅放 GitHub Release。
