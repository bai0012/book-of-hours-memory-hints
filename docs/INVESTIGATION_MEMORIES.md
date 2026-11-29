# 家具与物品调查回忆（0.3.0 预发布版）

## 当前版本调查依据

目标仍为 `2026.1.f.3`。本轮通过本地 ILSpy 与游戏 JSON 核验，未依赖未经验证的类名；`SecretHistories.Main.dll` SHA256 仍为 `1b93a4f72048ff2cbb72c7f67f6a0d2bde5c51e3e61bc203b724e90d109b9031`。本会话未连接 REA 服务，以下是本地程序集和数据观察结果。

- `core/recipes/2b_consider_generic.json` 的调查配方要求 `considerable` 与 `ability`，成功执行时带有 `scrutiny: 1`。动物、普通家具、饮料、蜡烛、食物、材料等使用同一催化标记；消耗品随后还会进入独立的消耗/疲劳处理。
- `RecipeCompletionEffectCommand.Execute` 将配方性相用于 `ElementStackXTriggerCommand`；其私有 `RunXTriggersOnStack(ElementStack)` 枚举物品自身以及性相定义中的匹配 XTriggers。`MorphEffectType.Spawn` 调用输出 Sphere 的 `ModifyElementQuantity`，Transform/Mutate 等是不同分支。
- 当前原始定义中有 689 个元素带 `scrutiny`，并非都能调查。按真实继承合并后，离线检查找到 656 种可调查且具有确定性回忆 Spawn 的物品。固定装饰与 Numen 可能保留不具备对应调查条件的字段，不应仅看到 `scrutiny` 就显示。
- 普通调查不会写入类似书籍 `mastery.*` 的持久标记。`CharacterCreationCommand` 原生保存角色 `DateTimeCreated` 和 `ActiveLegacyId`，载入时还原到 `Stable.Protag()`；这两个字段可用于区分角色，不依赖可修改/本地化的姓名或职业。

## 解锁与显示

遵循本次明确选择：家具和物品只在首次成功调查并实际产生对应回忆后解锁。安装前的调查无法可靠还原，需要重新调查一次。书籍仍以原生掌握状态解锁，已有掌握书籍不受影响。

1. 非书籍物品需要当前实例的 `considerable > 0`，且未被遮蔽。可读物品保留书籍路径，避免借调查提示绕过未掌握状态或泄露开局日记内容。
2. 从导入/继承完成的 Element 和正值实例性相中读取精确的 `scrutiny` 触发器，只接受固定正整数数量、100% 概率的 Spawn，目标必须是非隐藏、非 Aspect 的回忆。忽略随机效果、动态表达式、其他触发器及非回忆产物。
3. 使用 `RunXTriggersOnStack` 的 Harmony Prefix 捕获来源物品 ID、候选回忆和输出区原有数量；Postfix 只在原方法执行并正常返回时比较数量。只有对应回忆的实际数量增加才记录。异常、被其他插件跳过、取消操作或单纯获得同名回忆不解锁。记录的是来源种类与实际观察到的回忆 ID，内容 MOD 后加的其他回忆仍需重新发现。
4. 调查记录改变时通知当前详情窗口下一帧刷新；从不在原版效果循环中同步重建 UI。其他实例共享同种物品知识。切换物品、遮蔽、语言或内容重载使用现有窗口生命周期和缓存失效机制。
5. UI 完全复用原版回忆图标、悬浮详情及性相图标。新增 Hook 仅观察执行结果，不改参数、返回值、配方、真实性相、物品数量或消耗逻辑，也不执行预览配方。

## 独立记录文件

路径基于游戏当前 `MetaInfo.PersistentDataPath`（兼容独立测试/自定义配置目录）：

```text
<游戏存档目录>/BookMemoryHints/discoveries/<角色哈希>.json
```

角色哈希为 SHA256(`DateTimeCreated 转为 UTC 后的 Ticks + 换行 + ActiveLegacyId`)。命名存档、自动存档与同角色的备份共享调查知识；重命名、切换语言和本地/UTC 时间表示不改变身份。新角色有独立文件。知识按角色累计，载入该角色较早的备份不会撤销已发现信息。

文件包含格式版本和“物品 ID → 已观察回忆 ID 集合”，没有手动维护的映射表，也不会向原版存档插入数据。首次新增发现后写入；重复调查不重复写入。写入采用临时文件及原子替换，并保留 `.bak`。文件损坏或格式过新时不覆盖原文件、不推测解锁，本次会话新发现仍在内存可用并记录警告；写入失败同样不阻止原版流程。

这份独立文件不会自动随 Steam 原版存档同步。换电脑时需同时备份该目录；仅复制原版存档不会复制调查知识。卸载插件后存档继续由原版读取，调查记录保留供重装使用；需要重置时关闭游戏并删除相应角色文件及备份。

## 范围与风险

- 这是确定性 `scrutiny` 回忆提示，不是所有制作、交谈、分解或任意自定义配方的通用产出预测器。
- 新增触发器 Hook 依赖当前程序集的私有方法签名；若不兼容，现有启动异常处理会禁用插件并记录日志，原版继续运行。
- 若其他 MOD 将输出立即转移到另一 Sphere、在同一命令内再消耗掉新回忆，或者只用自定义脚本产生回忆，本实现可能保守地不记录；不会为未实际增加的候选奖励提前解锁。
- 不按原版存档快照回滚独立知识，也不尝试从旧存档推断曾调查过的家具。
- `DateTimeCreated` 与起始 Legacy 是原生身份依据；外部存档编辑器若复制这两者，会视作同一角色。

## Development summary (English)

Furniture and item hints unlock only after a completed investigation actually adds a supported memory to its output sphere. Existing saves need one new investigation; mastered book hints continue to use native mastery immediately.

The mod observes `ElementStackXTriggerCommand.RunXTriggersOnStack`, reads deterministic `scrutiny` Spawn definitions, and compares output quantities before and after execution. It never changes game effects or writes fields into native saves. Known item/memory pairs are stored in a separate JSON file per native character identity under `BookMemoryHints/discoveries`. Rename and language changes retain knowledge; new characters start separately. Knowledge is cumulative across saves of the same character. Back up this directory separately when transferring saves between computers.
