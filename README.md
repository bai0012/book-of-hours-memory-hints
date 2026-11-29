<img src="docs/images/logo.png" alt="Book Memory Hints" width="100" align="right">

> 本分支新增独立 MOD **Memory Source Highlights（回忆来源高亮）**：升级技艺时点击回忆槽，或在任意位置中键单击教诲，高亮能产出合适回忆的已掌握书籍与已调查物品。安装和使用见 [独立 MOD 说明](docs/MEMORY_SOURCE_HIGHLIGHTS.md)。下文保留原书籍回忆提示 MOD 的说明。

# 司辰之书：书籍阅读回忆提示

**0.2.1 原生加载版**：已掌握书籍的原版性相栏中显示阅读回忆；悬浮或点击回忆图标，显示本地化名称、描述，以及**原版性相图片和数值**。未掌握书籍不显示回忆。

[下载最新 Release](https://github.com/bai0012/book-of-hours-memory-hints/releases/latest) · [0.2.1 安装包](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/v0.2.1/BookMemoryHints-Native-0.2.1.zip)

[查看简体中文界面示例](docs/images/preview-zh-hans.png)（包含测试书籍及回忆信息）。

## 本版变化

- 回忆详情使用原版 `AureateAspectsDisplay` / `AureateElementFrame` 显示性相图片，替代 0.1.0 的纯文字列表。
- 使用游戏内置 DLL MOD 加载器，**不再需要 BepInEx、Doorstop 或修改游戏安装文件**。
- 需安装并在游戏 MOD 菜单启用官方 **GHIRBI**，这是当前版本内置加载器的要求；本 MOD 不修改或绕过该检查。
- 书籍掌握判断、阅读回忆提取、旧存档兼容和不改变实际性相的原则保持一致。

支持目标：Windows x64、游戏 `2026.1.f.3`、Unity `2022.3.62f3` / Mono。依赖的 Harmony 2.3.6 已随原生安装包附带。

## 安装

1. 关闭游戏。如曾安装 0.1.0 BepInEx 版，删除游戏目录的 `BepInEx/plugins/BookMemoryHints/BookMemoryHints.dll`，避免两版同时加载。共享 BepInEx 和其他插件可以保留。
2. 解压 `BookMemoryHints-Native-0.2.1.zip`，将里面完整的 `BookMemoryHintsNative` 文件夹放入：

   `%USERPROFILE%\AppData\LocalLow\Weather Factory\Book of Hours\mods`

   也可在游戏设置中使用“浏览文件”找到该目录。
3. 在游戏 MOD 菜单启用官方 **GHIRBI** 和 **Book Memory Hints Native**，然后完整退出并重新启动游戏。只重新读取存档不会重新加载 DLL。

安装后的核心结构：

```text
mods/
  BookMemoryHintsNative/
    synopsis.json
    cover.png
    dll/
      BookMemoryHintsNative.dll
      0Harmony.dll
      Harmony.LICENSE
```

无需安装其他代码加载器。GHIRBI 可从游戏官方发布的 Steam Workshop 项目获取；已有 GHIRBI 的玩家直接启用即可。

本版已包含 100×100 的 `cover.png`。在游戏 MOD 管理界面可通过上传按钮发布到创意工坊；首次上传生成的 `serapeum_catalogue_number.txt` 请保留，以便后续更新同一条目。

## 编译与脚本安装

需要正版游戏文件与 .NET SDK 8。脚本下载的 SDK 保存在项目 `.tools/`，Harmony 与编译引用通过 NuGet 还原。

```powershell
.\tools\bootstrap.ps1
.\tools\build.ps1 -GameDir 'B:\SteamLibrary\steamapps\common\Book of Hours'
.\tools\install.ps1 -GameDir 'B:\SteamLibrary\steamapps\common\Book of Hours'
```

安装脚本复制到本地原生 MOD 目录，并移除本插件的旧版 BepInEx DLL；不修改 `mods.txt` 或替玩家启用 GHIRBI。自定义存档目录可使用 `-ModsDir 'C:\your\mods'`。编译命令本身不自动安装。

输出：

- `src/BookMemoryHints/bin/Release/net472/BookMemoryHintsNative.dll`
- `artifacts/BookMemoryHints-Native-0.2.1.zip`
- `artifacts/BookMemoryHints-source-0.2.1.zip`

单独编译：

```powershell
dotnet build .\src\BookMemoryHints\BookMemoryHints.csproj -c Release '-p:GameDir=B:\SteamLibrary\steamapps\common\Book of Hours'
```

发布包不包含游戏程序集、原始书籍数据、用户存档或开发探针。

## 显示与兼容范围

- 从当前书籍实例的 `readable`、`mystery.*`、`mastery.*` 判断；mastery 达到相应 mystery 难度后才解锁对应阅读通道。
- 从已经导入和继承完成的运行时 Element/XTriggers 获取 `reading.*` 的确定性 Spawn，目标必须有 `memory` 性相。支持秘史 Numen；排除首次课题和 intro。
- 多个确定性回忆分别显示，同一通道重复 Spawn 合计数量，不同通道相同回忆去重并取最大数量。
- 回忆性相网格克隆自该窗口的原版网格，使用游戏图片、间距、数量标签与自动换行。沿用原版规则：数量 1 通常不额外印数字。
- 性相小图标是悬浮详情中的说明，不会抢占鼠标、改变选中物品或关闭自身的父级预览。回忆主图标的原版悬浮/点击交互保持可用。
- 切换书籍、普通物品或语言、关闭详情时，正确清理/刷新图标。没有每帧扫描、额外阅读存档、真实性相写入或玩法 Hook。
- 随机效果、动态数量、非 Spawn、通配符产出和自定义脚本奖励暂时保守跳过。采用其他掌握状态或重写 UI 的内容 MOD 需要专门适配。

## 卸载与调试

关闭游戏，删除 `mods/BookMemoryHintsNative` 文件夹；或者执行：

```powershell
.\tools\uninstall.ps1 -GameDir 'B:\SteamLibrary\steamapps\common\Book of Hours'
```

然后重启游戏。无需移除存档中的任何记录。脚本不删除 GHIRBI、其他 MOD 或共享加载器。

日志在原版存档目录的 `Player.log` 中，搜索 `[Book Memory Hints]`。成功加载时包含 `0.2.1 enabled through the game's native DLL loader`。需要跳过效果的诊断信息时，在带有环境变量 `BOH_MEMORY_HINTS_DEBUG=1` 的进程中启动游戏。

## 验证与技术资料

```powershell
# 默认 build.ps1 也会执行全部原版书籍数据检查
.\.tools\dotnet\dotnet.exe run --project .\tests\BookMemoryHints.Tests -c Release -- 'B:\SteamLibrary\steamapps\common\Book of Hours'

# 额外只读检查既有存档
.\.tools\dotnet\dotnet.exe run --project .\tests\BookMemoryHints.Tests -c Release -- 'B:\SteamLibrary\steamapps\common\Book of Hours' 'C:\path\to\save.json'

# 在独立游戏副本及独立 Unity 配置目录验证原生加载与 UI；需要本机已安装官方 GHIRBI
.\tools\runtime-probe.ps1
```

探针 DLL 只能用于独立测试环境。详见 [0.2.1 原生加载及图标实现](docs/NATIVE_LOADER.md)、[验收记录](docs/VALIDATION.md)。初始版本的 [技术调查](docs/INVESTIGATION.md) 和 [实现方案](docs/IMPLEMENTATION_PLAN.md) 保留为历史依据。

源码采用 MIT 许可；logo 采用原版“回忆：启示”图像，图像归属见 [ASSET_CREDITS.md](ASSET_CREDITS.md)。Harmony 许可随 DLL 附带。
