# 实现方案（编码前确定）

> 保留初始 0.1.0 方案作为历史记录。0.2.0 的原生加载及图片性相方案见 [后续实现](NATIVE_LOADER.md)。

1. **MVP**：C# / net472 / BepInEx 5 / Harmony。读取当前 Compendium 及选中 ElementStack，要求 readable、可见、对应 mastery 达到 mystery 难度。从匹配 `reading.*`（排除 intro）的确定性 Spawn 中识别 `memory` 元素，包含 Numen，不把首次课题混入重复阅读回忆。
2. **UI**：在原版 `ShowDetailable` 完成后，向该窗口的 `aspectsPresentDisplay` 追加原版回忆图标。用原版 `DisplayAspect/PopulateDisplay` 与资源加载；持有的只是 UI 对象，不修改任何 AspectsDictionary、Compendium Element 或存档。
3. **详情**：原版 PreviewAspect 不能显示回忆性相。为追加图标创建临时 Element 展示副本，Desc 末尾增加当前语言的可见性相名和数值，继续使用原版悬浮/点击详情与复制文本行为。后续若需要完整图标化的二级性相栏，可在经过布局验证后扩展。
4. **生命周期**：每个窗口管理自己添加的框架，切换先禁用旧条目；HideAll 解除对选中实例的观察。仅订阅当前书籍的变化；内容与语言重载清缓存并刷新，不使用 Update 扫描场景。
5. **保守兼容**：按 Element 缓存候选触发器，但每次显示重新读取实例 mastery，不缓存“已解锁”。支持新增 ID、继承、多回忆；随机效果、动态数量等未知语义跳过并诊断，避免展示错误的确定产出。
6. **工程**：源码、独立构建与安装/卸载脚本、固定版本依赖、发布 zip、中文 README、技术说明与验收清单。构建默认只写工作目录，部署须显式运行安装脚本。
7. **验证**：编译真实游戏引用；离线逻辑测试覆盖未读/旧掌握/部分 mastery/多产出/错误效果/重载/不修改输入；安装数据全量检查覆盖 281 本书；若可启动隔离运行验证则检查原版 UI 实例与悬浮效果。未实际运行的游戏验收项必须标明待验证。
