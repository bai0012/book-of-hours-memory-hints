# 开发与复现 / Development and reproduction

当前分支：`feature/memory-source-highlights`；主要产品：**Memory Source Highlights 0.1.1**；状态：预发布 / Pre-release。

## 环境与命令

需要 .NET SDK 8、本地正版游戏程序集和可运行 Unity 图形环境的 Windows。编译目标 net472；离线测试为 net8。框架引用与 Harmony 2.3.6 从 NuGet 还原。项目本地 SDK 在 `.tools/dotnet`；`local.props` 可用于本地路径，已忽略，不发布。

```powershell
.\tools\bootstrap.ps1
.\tools\build-memory-source-highlights.ps1
.\tools\install-memory-source-highlights.ps1
```

默认游戏目录为 `B:\SteamLibrary\steamapps\common\Book of Hours`，可对脚本传 `-GameDir`；安装/卸载可传 `-ModsDir`。编译不自动安装；安装脚本不替玩家改正式启用列表。

单独运行离线检查：

```powershell
.\.tools\dotnet\dotnet.exe run --project tests\MemorySourceHighlights.Tests -c Release -- 'B:\SteamLibrary\steamapps\common\Book of Hours'
```

## 原生探针边界

单独执行（原生检查不部署到正式配置目录）：

```powershell
.\tools\test-memory-source-highlights.ps1
```

脚本创建或复用 `.tools/runtime-game` 私有游戏副本，并将该副本的 Unity 公司/产品名改为测试标识，以使用独立配置目录。正式游戏目录、正式启用列表和正式存档不参与测试写入。探针使用本机真实官方 GHIRBI 清单，未伪造许可或修改 DLL 加载检查；不加载 BepInEx。

日志和结果在测试副本。探针直接加载原生场景，并使用合成实例/受限测试替身；完整游玩、真实鼠标硬件交互、保存/读档和所有第三方组合仍需人工验收，不能把离线解析与 UI 探针合并宣称为完整旧档端到端测试。

高亮分支的共存检查选项 `-WithBookMemoryHints` 要求先在隔离测试配置中安装书籍详情 MOD；它不自动从另一个 Git 分支获取生产 DLL，也不操作正式玩家安装。

## 代码、打包和许可

程序集引用从本地游戏 `bh_Data/Managed` 获取，生产引用不复制；安装 ZIP 仅分发生产 DLL、Harmony 及其许可、清单、封面和文档。源码 ZIP 不含游戏程序集、用户存档、`.tools`、bin/obj 或编译制品。

源码 MIT；原版图像与截图不属于源码许可，见 [ASSET_CREDITS](../ASSET_CREDITS.md)。具体 Hook、数据来源和兼容边界见本分支技术说明。私有方法签名与游戏版本绑定，更新游戏后需重新核验，不假定所有内容 MOD 都适用。

## English

Use .NET SDK 8 and your own installed game assemblies. Run the branch-specific build script above, then the separate install script if desired. Build output is not deployed automatically. The game directory and mod directory are different parameters.

Native probes run against an isolated copy and Unity profile. They exercise real loading/UI APIs with controlled fixtures, not a complete playthrough. The coexistence option requires the detail mod already installed in that isolated profile. Do not distribute game DLLs, saves, development probes or local credentials.
