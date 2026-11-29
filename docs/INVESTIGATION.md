> 历史调查/初始方案：描述 0.1.0 阶段，可能包含后来替换的 BepInEx 方案。当前安装、功能和验证请以本分支 README 与原生技术说明为准。

# 当前安装版本技术调查（2026-11-28）

> 这是 0.1.0 编码前的调查记录。0.2.0 已改用内置 DLL 加载器和原版性相图片网格；当前实现以 [后续调查与实现](NATIVE_LOADER.md) 为准。

调查先于插件实现完成。依据是本机安装文件、ILSpy 9.1.0.7988 的逐类型反编译结果，以及下列公开参考源；没有把参考 MOD 的类型名直接当作本机 API。REA MCP 未连接，已安装 REA CLI 指向缺少编译产物的开发目录，因此此次程序集证据来自 ILSpy，而非 REA Evidence。原始反编译结果仅留在忽略目录 `investigation/`，不随发布包分发。

## 版本与环境

- 游戏目录：`B:\SteamLibrary\steamapps\common\Book of Hours`。
- `version.txt`：`2026.1.f.3`。
- `UnityPlayer.dll` 文件版本：Unity `2022.3.62f3`，Windows x64。
- 有 `MonoBleedingEdge/`、`bh_Data/Managed/SecretHistories.Main.dll`，没有 IL2CPP 布局；采用 BepInEx **5 x64 / Unity Mono**、Harmony、`net472`。
- 原安装未发现 BepInEx；开发机原先仅有 .NET 10 运行时，没有 SDK。工作目录内准备了 .NET SDK 8.0.428、ILSpy 及 BepInEx 5.4.23.6 的独立开发依赖。
- `SecretHistories.Main.dll` SHA256：`1b93a4f72048ff2cbb72c7f67f6a0d2bde5c51e3e61bc203b724e90d109b9031`。
- `SecretHistories.Enums.dll` SHA256：`aff8854aed32fb559eb9b05e733e0ef8cd8755987a430d1e481f1545ee29ad04`。
- `Assembly-CSharp.dll` SHA256：`b7892269083336f8affbbb1f3d562c6372ebbf9658b5ffdc523e30ce7c09360f`。主要模型及 UI 实际在 `SecretHistories.Main.dll`。

## 原始数据与阅读链

`bh_Data/StreamingAssets/bhcontent/core/` 按 `elements/`、`recipes/`、`verbs/`、`decks/` 等分类；翻译在 `bhcontent/loc_zh-hans`、`loc_jp`、`loc_ru`，默认英文在 core。实际文件含 UTF-16、大小写混合键、字符串中的换行与尾随逗号，不能假设是严格 UTF-8 JSON。

只读脚本 `tools/audit_data.py` 清点出 3124 个合并 ID；`tomes.json` 中有 **281** 个具备 reading 触发器的可读物，每个均有一个 `Spawn`、`Chance=100`、`Level=1` 的回忆产出，其中 **13** 个是同样具有 `memory` 性相的秘史（Numen）。解析失败数为 0。该脚本是调查工具，不是运行时映射表，也不替代游戏导入器处理 MOD。

| 已核实位置 | 行为与实现含义 |
| --- | --- |
| `elements/_prototypes.json` 的 `_book` | 提供 `readable:1`、`thing:1` 等继承属性。不能用 `t.` 前缀判定书籍。 |
| `elements/tomes.json` | `mystery.<principle>` 是阅读难度；`xtriggers` 中 `mastering.*` 通常生成课题，`reading.*` 生成重复阅读也会得到的回忆。 |
| `recipes/1_consider_books.json` 的 `study.mystery.*.mastering.begin` | 只给 `reading.*.intro`，不能因此解锁回忆。 |
| 同文件的 `study.mystery.*.mastering.yes` | 同时给 `mastering.*`、`reading.*` 催化性相，并 mutation `mastery.*` 到 `mystery.*` 的难度值。首次成功也有阅读回忆。 |
| 同文件的 `study.mystery.*.mastered` | 要求 `mastery.*` 达到相应 `mystery.*` 难度；只触发 `reading.*`，不再给首次课题。 |
| `Element` | `Aspects`、`XTriggers: Dictionary<string,List<MorphDetails>>`、`Xexts`、`Inherits`；`Label/Desc` 带 `Localise=true`。 |
| `Element.InheritFrom` | 处理运行时继承，合并性相与触发器。插件应读已经导入完成的 Element。 |
| `MorphDetails` | `MorphEffect` 是枚举，默认 Transform，必须显式筛选 Spawn；`Chance` 默认 100；`Level` 是字符串，允许引用催化性相。 |
| `ElementStackXTriggerCommand.RunXTriggersOnStack` | 遍历 `stack.GetAspects()`（包含元素自身及性相），从每个对应 Element 查触发器；有催化性相才触发。Spawn 调用输出 sphere，Mutate/Transform/Quantity 是不同机制。插件绝不执行该命令来“预测”产出。 |
| `RichEffectsParser.GetValue` | 整数字符串是常量；其他字符串引用催化性相，支持负号；`^` 在命令层特殊处理。 |

掌握状态属于 **书籍实例**，不是玩家全局的“读过这个 ID”集合。`ElementStack.GetAspectsDividedByQuantity(false)` 返回合并元素、mutation、immanence 后的单件性相，但返回的是内部缓存，**不可修改**。`GetAspectAssociations().Present` 也直接引用该缓存。这说明修改 GetAspects 或 Present 的返回字典会污染玩法，不能作为 UI 实现方式。

## 原版 UI、资源和本地化

实际调用链：`AureateNotifier.ShowCardElementDetails(Element, ElementStack)` → `AureateMasterDetailWindow.ShowDetailable(IDetailable)` → 私有 `ShowOrHideAspectAssociations` → `TryPopulateAspectsDisplay` → `AureateAspectsDisplay.DisplayAspects(AspectsDictionary)`。

- `AureateMasterDetailWindow` 用私有序列化字段 `aspectsPresentDisplay` 指向该物品的性相栏，另有 required/essential/forbidden/effects 栏。通过字段访问，不搜索场景路径。
- `AureateAspectsDisplay` 的 `DisplayAspects` 先清空，再创建原版 `AureateElementFrame`，记录在私有 `currentlyDisplayed` 列表。`DisplayAspect(string,int)` 可追加单个元素，维护相同列表；`ForceLayoutRebuildImmediate` 可刷新布局。
- `ClearCurrentlyDisplayedAspects` 使用延迟 `Object.Destroy`。插件自己的条目在切换时先禁用，避免同一帧的残留可见/交互；后续销毁仍由原版容器处理。
- `ElementFrame`/`AureateElementFrame.PopulateDisplay` 接受一般 Element，并不要求 `IsAspect=true`，所以直接传回忆也能复用同一图标组件与数字。
- 图标走 `ResourcesManager.GetAppropriateSpriteForElement`：性相取 aspects 资源，普通物品取 elements，并支持 manifestation 资源回退；原版 MOD 图片加载流程也可复用。
- `AureateElementFrame.OnPointerEnter` → `AureateNotifier.ShowAspectDetails` → `AureateMasterDetailWindow.PreviewAspect(Element,Sprite)`。点击也调用 ShowAspectDetails，退出传 null。
- **PreviewAspect 原版仅显示 Label/Desc/图片，不显示传入回忆的 Aspects。** 最小实现用仅用于框架展示的 Element 副本补充可见性相名称、数值，再交给原版悬浮详情。不能声称直接传入回忆就自动能看到这些数值。
- 名称/描述直接来自当前 Compendium；不写中文常量或单独翻译表。可见性相名称同样从 Compendium 取；新显示使用当前语言。语言/内容变化后须清缓存和刷新可见窗口。
- `CompendiumLoader.PopulateCompendium` 导入原版内容、MOD、原版翻译、MOD 翻译，处理继承和 final post import，最后发送 `Concursum.ContentUpdatedEvent`。`Concursum.SetNewCulture` 有 before/changing/after 事件。

## 安全 Hook 与风险边界

使用 UI 展示方法的 prefix/postfix，不 hook 配方执行、Spawn、mutation 写入、性相计算或存档。`ShowDetailable` 是最窄的书籍详情入口；原方法先跑，之后只给它自己的 present 栏追加图标。清除、隐藏与内容重载需要清理显示状态。所有回调捕获插件异常，原版方法继续执行；加载时检查私有字段和方法签名，不兼容时禁用插件并记录错误。

内容 MOD 按原版 `readable/mystery.*/mastery.*/reading.*` 协议添加书籍会自动兼容。自定义阅读脚本、非 Spawn、随机奖励、动态数量、重写 UI 的 MOD 不能仅凭书籍定义保证预测正确，应保守跳过并输出调试诊断；不会假装所有自定义配方均受支持。

## 纯 JSON 能否实现

可以用描述中的原版 TextRefiner 条件标记，生成在 `mastery.*` 存在时才出现的回忆提示；也可用 `<sprite>` 加性相文本。它安装简单，无 DLL Hook，但需预生成每本书及各语言文本，合并其他 MOD 时还要再生成；无法在不改变实际性相的前提下动态扩展原版性相栏和对应交互。添加真实性相或 mutation 则会影响匹配/存档。因此纯 JSON **不能完整满足本需求**，只适合作为降级的描述提示方案。

## 参考源及实际借鉴

- [Weather Factory 官方入口](https://weatherfactory.biz/modding/) 与安装自带 `MODDING_README.txt`：内容目录、覆盖规则、加载顺序。
- [chepash/book_of_hours_mods](https://github.com/chepash/book_of_hours_mods)，调查时 HEAD `15bd1eb738dacac0ae751409267d4279868a33fa`：`WorldIndex.cs` 用 mastery 与 reading 触发器读奖励，`AltPeekPlugin.cs` 展示原版详情窗口与 ElementFrame 的复用方式；`Directory.Build.props`、`tools/setup.ps1` 提供 net472/BepInEx 环境参考。该项目记录使用 Camera 作为 BepInEx 入口避免过早初始化，这是参考项目经验，仍需运行时核验。
- [swablueme/memory_skill_hints/readtomes.py](https://github.com/swablueme/memory_skill_hints/blob/main/readtomes.py)：从 xtriggers 提取阅读/掌握奖励，用 TextRefiner 条件修改描述，属于预生成数据方式，未提供动态性相栏 Hook。
- [Nexus #2](https://www.nexusmods.com/bookofhours/mods/2)：公开页为 Memory hint for book reading，作为描述提示参考。[Nexus #10](https://www.nexusmods.com/bookofhours/mods/10) 返回 403，未将不可读取的页面当作实现证据。
- [BepInEx 安装说明](https://docs.bepinex.dev/articles/user_guide/installation/index.html)：选择 Unity Mono、Windows x64 发行包。
