# 验证记录（2026-11-29）

## 0.3.0 预发布分支：调查回忆

- Release 编译使用真实游戏引用，0 警告、0 错误。保留内置加载器与官方 GHIRBI；版本字段需使用纯数字，加载器不接受 `-dev` 后缀。本分支作为 GitHub 预发布交付。
- 2,856 条离线断言通过：原有 281 本书及 13 个秘史产出回归、656 种具有确定性调查回忆的可调查物品、未发现/发现/遮蔽/不可调查状态、多回忆、同时生效的性相来源数量合计、自定义 `reading.scrutiny` 通道与书籍掌握隔离。
- 独立记录检查覆盖：初始无文件、重复调查不写入、原子替换与备份、重新创建存储对象后仍保留、角色身份与本地/UTC 时间表示、损坏/不完整/未知格式不覆盖、写入失败仍可在本次会话使用。
- 在独立 Unity 配置目录完成 41 项原生加载及 UI 检查，涵盖原有书籍、真实调查触发器与 Harmony Hook、无新增回忆不解锁、正常产出后自动刷新、同种实例共享、其他物品不泄露、消耗品、遮蔽物品、角色隔离、重命名、记录文件重载、内容缓存失效、中英切换和切回书籍清理。
- 新调查集成检查执行当前游戏真实 `ElementStackXTriggerCommand`，包含 Spawn 分派与物品自变换；输出使用开发探针的受限 Sphere/Token 替身，避免在 UI 场景中生成真实世界表现对象。替身仅在测试 DLL 中，不进入玩家安装包。此检查不代表整套原版调查/消耗配方和完整保存/载入流程已端到端验收。
- 已检查 [家具调查回忆界面](images/investigation-memory-zh-hans.png)：椅子的“回忆：触感”及其性相图像使用原生 UI 渲染。
- 独立记录位于测试配置的 `BookMemoryHints/discoveries` 子目录；没有向正式存档插入字段或修改正式 MOD 启用配置。构建包仅附带生产 DLL，不包含探针与游戏程序集。

实现依据、旧存档需重新调查的规则、独立记录备份以及兼容性边界见 [调查回忆技术说明](INVESTIGATION_MEMORIES.md)。

## 0.2.1 封面与打包

- 项目 logo 对应游戏元素 `mem.revelation`（回忆：启示），从当前游戏资源导出，原图为 256×256。
- 工坊封面 `packaging/native/cover.png` 为 100×100 PNG，已人工检查。
- 编译、安装及发布包包含根目录 `cover.png` 和图像来源说明，版本统一为 0.2.1。
- 本版未改变阅读回忆、掌握状态或 UI 逻辑；下述 22 项原生 UI 功能检查来自 0.2.0。本版重新执行构建和 861 条基础断言，并检查发布包与安装结果。

## 0.2.0 功能回归记录

目标是 Windows x64、Book of Hours `2026.1.f.3` / Unity `2022.3.62f3` / Mono。本版使用原生 DLL 加载器；0.1.0 的 BepInEx 入口已移除。

## 编译与离线检查

- Release 编译：真实游戏引用、Harmony 2.3.6，0 警告、0 错误。
- 基础离线检查：861 条断言通过，覆盖原版 281 本书、13 本秘史产出、未读/掌握/部分掌握/隐藏/非书籍，以及多个回忆、无效效果、缓存失效与不修改输入。
- 附加原有存档检查：共 917 条断言通过；55 个已掌握实例无需新增阅读记录即可解析回忆。源存档只读。
- 回忆展示数据是独立字典，正确过滤隐藏性相；修改 UI 字典不影响真实回忆的性相与描述。

## 原生加载及 Unity 集成

在 `.tools/runtime-game` 的独立游戏副本和 `BMH Test Studio/BMH Test Copy` 的独立 Unity 配置目录运行。该副本移除了 Doorstop 启动文件，生产 MOD 和探针均通过官方内置 MOD 管理器加载；使用本机已安装的官方 GHIRBI 清单，未生成替代 gatekeeper，也未修改 DLL 许可检查。

22 项原生集成检查通过，覆盖：

- 没有加载 BepInEx 程序集；生产组件确由原生入口初始化。
- 未读隐藏、掌握后显示唯一回忆、真实回忆图像加载、同帧重复选择清理。
- 回忆详情以原版 AureateElementFrame 显示全部可见性相，各图像不是占位符，数量标签与真实值一致。
- 不再追加纯文字性相列表；反复预览复用同一行并立即禁用旧图标。
- 名称本地化、离开图标时隐藏性相行、切到非书籍时清理。
- UI 前后真实书籍性相和 mutation 不变，HideAll 清理。
- 当前书籍 mastery 变化后下一帧自动隐藏/解锁。
- 简体中文 → 英文 → 简体中文，原生回忆详情刷新。

原生加载日志记录了：`Loaded .../BookMemoryHintsNative/dll/BookMemoryHintsNative.dll`、`0.2.0 enabled through the game's native DLL loader` 和 `Successfully invoked Initialise() on a type named BookMemoryHintsNative`。日志中没有 BepInEx Chainloader 启动。

已人工检查 [当前原生界面截图](images/preview-zh-hans.png)：性相小图标位于回忆描述下方，沿用原版图片、数字、字体、间距与边框。截图通过相机离屏渲染真实 Canvas 捕获，避免隐藏窗口截图全黑。

## 可复现的测试方法

```powershell
.\tools\runtime-probe.ps1
# 非 Steam 安装或需要显式指定已安装的官方 gatekeeper：
.\tools\runtime-probe.ps1 -GhirbiDir 'C:\path\to\official\GHIRBI'
# 可同时增加只读旧档数据检查：
.\tools\runtime-probe.ps1 -SaveFile 'C:\path\to\save.json'
```

需要可运行 Unity 图形界面的 Windows 和数 GB 临时空间。测试生成独立游戏副本、独立 MOD 目录和启用列表；不操作正式游戏的 MOD 启用配置。结果在副本的 `probe-result.txt`、`unity-probe.log`、`probe-preview.png`。

探针直接加载原版 Library 场景并克隆真实详情面板，以合成的书籍实例测试 UI；为保留面板，探针临时拦截错误场景跳转。此拦截只在探针 DLL 中，绝不进入发布包。该测试绕过了完整新建/读取游戏流程，因此不能当作完整游玩稳定性或保存/重载验收。

## 安装及发布

- 原生安装/卸载脚本在独立测试目录验证，卸载目标只限本 MOD 文件夹；共享加载器、GHIRBI 和其他 MOD 保留。
- PowerShell 脚本通过语法解析。
- 安装包包含 synopsis、BookMemoryHintsNative.dll、0Harmony.dll 及许可、README、技术文档与截图。不包含 BepInEx、游戏程序集、书籍映射表、用户存档或开发探针。
- 正式游戏目录未安装加载器；正式游戏程序集和源存档未改写。实际发布前再次核对哈希。

## 仍需正式游玩确认

完整阅读配方完成、保存退出后重新进入、卸载后的完整载入、所有制作/消耗配方回归，以及每个第三方内容 MOD 的组合测试仍需玩家环境验证。原有实例掌握数据的解析与合成实例的 UI 行为均已验证，但不将二者合并冒充完整旧档载入测试。
