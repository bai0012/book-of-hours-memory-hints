# 原生 DLL 加载与回忆性相图标

本次改动直接核实当前 `2026.1.f.3` 的游戏程序集和场景资源，再进行实现。初始 0.1.0 的 BepInEx 方案已被本版原生入口取代。

此实现自 0.2.0 引入。0.2.1 增加了“回忆：启示”项目 logo 和工坊封面，未改动下述加载及 UI 逻辑；图像来源见 [ASSET_CREDITS.md](../ASSET_CREDITS.md)。

0.3.0 预发布分支将同一 UI 扩展到已成功调查的家具和物品，增加只读的调查触发器观察与独立角色记录。下述“不写存档、不 Hook 配方”的说明描述 0.2.x 书籍/UI 部分；新功能的记录和 Hook 边界见 [调查回忆技术说明](INVESTIGATION_MEMORIES.md)。

## 内置加载器的真实接口

安装自带 `bh_Data/StreamingAssets/MODDING_README.txt` 的 CUSTOM DLL LOADING 小节说明了 DLL 目录、命名与 `Initialise` 入口。本机反编译进一步确认：

- `SecretHistories.Infrastructure.Modding.ModManager.LoadModDLLs()` 先对所有已启用 MOD 加载 DLL，再逐个调用初始化。
- `TryLoadDllsForMod(Mod)` 查找 `dll/<GetNameAlphanumericsOnly()>.dll`，旧的 `main.dll` 仅为兼容回退。
- `Mod.GetNameAlphanumericsOnly()` 按正则 `[^a-zA-Z0-9_]+` 去掉名称中的空格和其他字符。
- `Mod.TryInitialiseAssembly()` 从加载的程序集查找同名全局类型，再调用其 public static `Initialise()`，或接受一个 MOD 参数的同名入口。
- `ModManager.Safety.IsDLLAllowed()` 要求已启用官方 GHIRBI；未满足时禁用 DLL MOD。本项目遵循该要求，没有 Hook 或修改该检查。
- `AssemblyLoadingForModsAttempted` 防止一次进程内重复加载，故启用/停用后必须重启游戏。

本版 `synopsis.json` 名称为 `Book Memory Hints Native`，对应 `BookMemoryHintsNative.dll` 和全局类 `BookMemoryHintsNative`。该入口调用 `BookMemoryHints.Plugin.Initialise()`，创建一个跨场景 MonoBehaviour 管理 Harmony 和 UI 生命周期；生产程序集不引用 BepInEx。

Harmony 采用 [Lib.Harmony 2.3.6 官方 NuGet 包](https://www.nuget.org/packages/Lib.Harmony/2.3.6) 的依赖合并版，net472 目标无需另行分发 MonoMod 等依赖。本机已有原生 Inventory Expansion MOD 的 Harmony 版本也是 2.3.6；本次保持同一版本以减少程序集绑定差异。安装包包含 `0Harmony.dll` 与其许可，不复制其他 MOD 的 DLL。

## 回忆性相图片

原版 `AureateMasterDetailWindow.PreviewAspect(Element, Sprite)` 只渲染标题、描述和大图，没有物品性相网格。本次在该明确重载上增加 postfix，仅为当前书籍追加的回忆图标补充网格。

场景资源已核实：`aspectDetailDescription` 指向的 TextMeshProUGUI，其直接父级是原版 VerticalLayoutGroup。实现通过该字段取得实际组件父级，不查找硬编码场景路径。

`MemoryAspectRow` 克隆当前窗口 `aspectsPresentDisplay` 的原版网格，放在回忆描述之后；立即禁用并销毁克隆带入的书籍性相条目，随后使用回忆可见性相的独立字典调用原版 `DisplayAspects`。性相图片和数量标签由原版 AureateElementFrame / ResourcesManager 生成，网格获得可用宽度后自动换行。

主回忆图标直接使用真实、已本地化的 Element；不再创建拼接文字描述的临时 Element。性相小图标仅作悬浮预览说明，不截获鼠标，避免触发原版退出预览的逻辑。重复打开预览复用同一网格并禁用旧图标；退出、切换、关闭和组件销毁时清理。语言变化沿用已有内容缓存失效和详情刷新机制。

没有写入 Element.Aspects、ElementStack.Mutations 或存档，也没有 Hook 阅读、配方匹配、物品消耗或存档方法。

## 验证边界

原生探针和生产 MOD 都由游戏内置加载器调用 Initialise；探针确认 AppDomain 中没有 BepInEx 程序集，并在测试副本移除了 Doorstop 启动文件。使用本机已经安装的官方 GHIRBI 清单，不生成替代 gatekeeper。正式游戏目录和正式 MOD 启用列表未被修改。

UI 集成使用真实场景的原版详情窗口及性相预制件、合成书籍实例；不是完整的玩家保存/重载或所有配方回归。完整验证结果见 VALIDATION.md。
