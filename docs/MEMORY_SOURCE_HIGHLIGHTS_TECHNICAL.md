# 回忆来源高亮：实现与验证

## 版本与证据

本分支从 `main` 的 `4e7e8fd` 创建。新项目 `src/MemorySourceHighlights` 不改动原 BookMemoryHints 工程，独立程序集/入口为 `MemorySourceHighlightsNative`，当前版本 `0.1.1`，Harmony ID 为 `bookofhours.memorysourcehighlights`。

当前安装游戏为 `2026.1.f.3`，`SecretHistories.Main.dll` SHA256：`1b93a4f72048ff2cbb72c7f67f6a0d2bde5c51e3e61bc203b724e90d109b9031`。通过本地 ILSpy 与 JSON 核实下列接口；本轮没有连接 REA 服务，不将本地观察称作 REA Evidence。

- `core/elements/skills.json` 中技艺定义含 `skillingup` 触发器及动态 `slots`。魂质槽 Essential 为 `ability`，教诲槽为 `lesson`，回忆槽为 `memory`；Required 列出该技艺的性相。不同级别通过 `IfAspectsPresent` 控制动态槽位出现。
- `SituationDominion.AddDependentSpheres` 使用技艺定义的实际 SphereSpec 创建槽位；`UnstartedState.IsActiveInThisState` 根据 SphereSpec 的活动状态决定该槽是否可用。
- `ThresholdSphere.OnPointerClick` 依次调用 `AureateNotifier.ShowSlotDetails` 与 `Meniscate.AttentionPlsOnElementsThatFitSlotSpec`。
- `Meniscate.AttentionPlsOnElementsThatFitSlotSpec` 在原版节流后调用私有 `FindMatchingElementTokens(SphereSpec)`，并对其结果调用 `Token.AttentionPls()`。
- `SphereSpec.CheckPayloadAllowedHere` 使用 Forbidden、Essential（全部满足）、Required（至少一个满足）检查 payload；包含 payload 自身 ID，不能用书籍自身的性相代替回忆。
- 调查的 `ElementStackXTriggerCommand.RunXTriggersOnStack`、确定性 `scrutiny` Spawn 与书籍 `reading.*`/`mastery.*` 的语义沿用上一开发分支已核实的逻辑。

## Hook 与筛选流程

在 **`ThresholdSphere.OnPointerClick` Prefix/Finalizer** 中记录并恢复当前实际点击的槽位，原方法正常返回或异常时都清理作用域。在 **`Meniscate.FindMatchingElementTokens` Postfix** 中返回原版匹配结果与额外来源的去重并集。该方法属于显示收集步骤，不是槽位接受或拖放方法。没有改动 CheckPayloadAllowedHere、CanAcceptToken、技能升级配方、产出数量、物品性相或消耗逻辑。

每次原版请求高亮时重新检查现场条件，不缓存上一次窗口上下文：

1. 只处理本次实际点击的 Threshold 槽位；它的所属 Situation 必须打开、未开始，且该槽在其当前活动列表中。即使两个窗口复用同一个 SphereSpec，也不会互相借用上下文；非点击的原生筛选查询不追加来源。
2. 目标槽为空、未被封锁，Essential 含 `memory` 且不要求 `lesson`。
3. 已放入一个含 `skillingup` 触发器的技艺，以及至少一份教诲。目标 SphereSpec 必须与该技艺实际动态槽位定义相同引用，避免依赖名称/语言/技艺 ID，也避免同名工作站槽误触发。
4. 从 HornedAxe 的 World、Threshold 目录枚举来源；排除失效、遮蔽、内容隐藏的 Sphere/Token/实例。
5. 已掌握书籍读取可重复阅读的确定性 Spawn，已调查物品读取精确 `scrutiny` 的确定性 Spawn。缓存定义解析，按实例读取掌握和变体性相。
6. 将产出回忆构造成一个未注册、不会保存的临时 ElementStack，用原版 `CheckPayloadAllowedHere` 判断是否可放入当前回忆槽。每个来源只加入一次，真实来源 Token 和字典不改写。
7. 原版为并集调用 AttentionPls，保留现有回忆的原色、短时动画、结束机制及点击冷却。关闭/换槽后没有额外的持续高亮状态。

不存在每帧对象扫描。`Compendium.OnPostImportFinal`、`Concursum.SetNewCulture` 使定义缓存失效；`Watchman.ForgetEverything` 清理场景与角色缓存。加载/Hook 不兼容时禁用本 MOD 并记录日志；每个显示/观察操作独立保护，失败返回原版结果。

## 0.1.1：中键教诲快捷操作

本轮进一步核实 `Token.OnPointerClick(PointerEventData)`：在表现组件未处理时会进入普通点击/双击逻辑，没有独立的教诲中键处理。新增 Prefix 仅接管未拖拽、中键、可见有效教诲且具有受支持性相的情况；左右键和其他物品继续原版处理。接管后不进入卡片普通点击/双击链，避免自动移卡、开窗或影响双击计时。

教诲可以在 World、研究或其他当前可见容器中，无需升级现场。`SourceMatcher.LessonMemorySlot` 从当前导入的、含 `skillingup` 的技艺定义提取真正用于回忆槽 Required、且同时存在于技艺自身的性相，再与被点击教诲的实例性相求交集。无需硬编码原则 ID、UI 排序组或假定教诲所有性相都是原则；不把 memory/persistent/boost 等标记当成匹配目标。无有效目标时不构造宽泛的“所有回忆”筛选。

构造仅用于显示的临时 SphereSpec（Essential memory=1，Required 为教诲对应原则、阈值 1），在受控的线程作用域内调用原版 `AttentionPlsOnElementsThatFitSlotSpec`。原生搜索提供已有回忆，已有 Postfix 在这个精确临时筛选器作用域中追加已知来源；finally 恢复作用域，沿用原版节流和动画。快捷操作始终跟随教诲，不借用已打开研究的技艺性相。

新增输入和显示 Hook 不改动原版槽位、教诲位置/数量/性相、读取/调查产出或升级逻辑。卡片失效、遮蔽、容器隐藏或正在拖拽时不触发快捷操作。

## 独立知识与共存

`DiscoveryStore`、`MemoryResolver` 和调查观察由上一开发分支的已验证源码复用到独立命名空间，无旧 MOD DLL 依赖。新 MOD 保存 `MemorySourceHighlights/discoveries/<hash>.json`；只读导入 `BookMemoryHints/discoveries/<hash>.json`，每次点击读取一次，不在逐书籍循环中读文件。旧文件损坏/格式未知时忽略并记录一次警告，不覆盖。

角色哈希使用原生保存的 `DateTimeCreated` 转 UTC 后的 Ticks 与 `ActiveLegacyId`，不依赖姓名或职业。新 MOD 通过调查命令 Prefix/Postfix 比较输出区回忆实际数量，记录首次增加；取消、非 scrutiny 产物和未增加的候选回忆不解锁。只写自己的独立文件，采用临时文件、原子替换与备份。重命名、语言切换、保存文件名变化不改变知识身份，同角色旧备份共享累计知识。

## 验证范围

0.1.0（2026-11-29）检查结果：Release 编译 0 警告、0 错误；133,684 条离线断言通过。独立运行与同时启用 Book Memory Hints 0.3.0 时，均通过 34 项原生集成检查。安装/卸载在工作区隔离目录验证，其他 MOD 的哨兵文件哈希保持不变；四个新 PowerShell 脚本均通过语法解析。安装 ZIP 核验只有生产 DLL 和 Harmony DLL，不含游戏程序集或探针。

0.1.1（2026-11-29）检查结果：Release 编译 0 警告、0 错误；133,842 条离线断言通过，新增 75 种原版教诲的全局筛选与非原则标记排除检查。独立运行和与 Book Memory Hints 0.3.0 共存时均通过 50 项原生集成检查。新增检查覆盖实际 Token.OnPointerClick 中键入口、无需研究窗口、研究内教诲、按教诲而非当前技艺筛选、已有回忆/来源并集、防剧透、原生冷却、左右键透传、拖拽/遮蔽排除、卡片位置/数量/性相不变、作用域清理及中英切换。

- 编译基于真实游戏程序集，目标 net472；离线测试使用 net8 和真实游戏数据模型。
- 离线断言覆盖原版 281 本书、656 种可调查回忆来源、知识持久化与异常、73 种技艺的 584 个回忆槽，以及全体回忆/教诲对这些槽位的原生匹配规则。
- 原生集成探针在独立游戏副本、独立 Unity 配置目录运行。通过原版 ThresholdSphere.OnPointerClick → Meniscate 原生搜索 → 生产 Postfix → Token.AttentionPls，检查原版回忆保留、相容书籍追加、不相容/未掌握/未调查排除、实际调查后解锁、移走教诲、封锁/占用/关闭/运行中的槽、同 ID 非技艺槽、去重、点击冷却、角色隔离、文件重载及中英切换。
- 探针使用受限 Sphere/Token 替身放置合成实例，并在这些测试 Token 的 AttentionPls 入口计数；不需要在 UI 场景中创建世界表现对象。该替身、错误场景拦截和计数 Hook 仅在测试程序集，绝不打包给玩家。实际原版动画复用原函数；上述结果不能替代完整游玩、保存/读档与所有第三方 MOD 的组合测试。
- 中键检查调用原版 Token.OnPointerClick；受理的快捷操作在生产 Prefix 中结束，未受理的左右键/非教诲输入经过原生点击入口进入测试 NullManifestation，计数透传而不执行合成卡片的移动和窗口逻辑。此计数替身同样仅限测试 DLL，不代表已做真实鼠标硬件端到端测试。

原生结果位于测试副本的 `sources-probe-result.txt` 与 `unity-sources-probe.log`。复现方法见使用说明中的测试脚本。正式游戏文件、正式 MOD 启用列表和原版存档未被该测试流程改写。

## 兼容边界

- 仅覆盖当前已注册、可见 World/Threshold 中的来源，不扫描未解锁房间、隐藏容器、其他角色或内容定义来凭空高亮物品。
- 只做标准确定性阅读/调查的回忆来源提示；随机产出、动态表达式、自定义脚本、其他制作/交谈来源保守跳过。
- 来源提示不保证已具备实际阅读/调查所需魂质、工作台或其他条件；回忆槽的性相匹配由原版判定。
- 副作用被其他 MOD 立即转移/消耗的调查回忆可能无法记录；不为未实际增加的回忆提前解锁。
- 两个新建角色若被存档编辑器复制原生身份字段，将视作同角色。独立记录不随原版快照回滚、不自动随 Steam 同步。
- Hook 依赖当前私有方法签名；更换游戏版本后应重跑程序集与原生探针检查。
