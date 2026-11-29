# 更新记录

## Aspect Intersection Filter 0.1.1 — 2026-11-29

- 修复实际中键点击原生性相图标不触发：图片子 Button 接收事件，增加该入口并保留父框入口。
- 移除条件栏与新增 Canvas，只保留物品金色边框。
- 防止原生转发的性相/物品/交互控件点击被误认为空白点击。
- 原生探针从实际 Artwork 经 Unity 事件层级分发，替代直接调用父框方法；83 项逻辑与 33 项原生检查通过。

English: fix middle-click routing through native aspect child Buttons; remove the condition bar; guard forwarded interactive clicks from clearing. Tests now dispatch from native artwork through Unity event hierarchy.

## Aspect Intersection Filter 0.1.0（开发版）— 2026-11-29

- 新独立分支 `feature/aspect-intersection-filter`，原生管理器加载，依赖官方 GHIRBI。
- 中键性相图标累加/移除条件，按每项至少 1 点取交集；左键空白清除。
- 自有持续金色边框、原生条件图标状态栏及命中计数，不改实际性相或原版高亮状态。
- 目录/载荷事件驱动刷新，处理遮蔽物品、语言、窗口与卸载；无需额外存档。
- 独立构建/安装/卸载/测试工具、中英文说明；83 项逻辑与 30 项隔离原生检查通过。

English: independent native AND aspect filter, middle-click toggle, empty-click clear, persistent owned gold borders, native status icons and event-driven updates. Development build; no independent Release published yet.

下列为原书籍 MOD 的历史记录。

## 0.2.2 — 2026-11-29

- 完善中英文 README、分支/产品索引、原生安装/升级/卸载、开发环境、故障排查与发布说明。
- 明确书籍稳定版、调查预发布版和独立高亮 MOD 的区别，避免重复启用同一 MOD 的本地/工坊副本。
- 发布包同步提供英文说明及通用文档；源码附件严格对应发布标签，附 SHA-256 校验。
- 仅文档、打包与版本标识修订，游戏功能沿用 0.2.1。

English: bilingual documentation and packaging revision; gameplay behavior is unchanged from 0.2.1. Historical tags remain unchanged.

## 0.2.1 — 2026-11-28

- 使用原版“回忆：启示”（mem.revelation）图像作为项目 logo。
- 增加工坊要求的 100×100 `cover.png`，构建包和安装脚本同步包含封面。
- 构建包文件名自动跟随 synopsis 中的版本号，补充图像来源说明。
- 阅读回忆识别、掌握状态判断及 UI 行为保持 0.2.0 的实现。

## 0.2.0 — 2026-11-28

- 改用游戏内置 DLL MOD 加载器，需启用官方 GHIRBI，不再依赖 BepInEx。
- 回忆详情通过原版性相网格显示图片和数值，替代纯文字性相列表。
- 正确处理重复预览、物品切换、隐藏和语言刷新。
- 完成 22 项原生加载及 UI 集成检查；离线及旧档解析检查共 917 条断言通过。

## 0.1.0 — 2026-11-28

- 完成当前游戏版本的数据、程序集和 UI 调查。
- 实现掌握状态判断、运行时阅读回忆提取和书籍属性栏图标。
- 提供 BepInEx MVP、编译/安装脚本及验证记录。
