# 更新记录

## 0.3.0 — 预发布（2026-11-29）

- 新增家具、装饰、动物、材料和消耗品的调查回忆提示，首次成功调查并实际产生对应回忆后解锁。
- 从当前导入定义的 `scrutiny` 确定性 Spawn 提取奖励，支持实例性相上的触发器，不维护 ID 映射表。
- 按角色在独立文件中保存已观察的物品/回忆组合；不修改原版存档。旧存档物品需重新调查，已有掌握书籍无需重新阅读。
- 调查完成后自动刷新原版属性栏，复用现有回忆图像、本地化和性相详情。
- 保守跳过不可调查的固定装饰、隐藏物品、随机与动态效果；补充持久化、角色隔离、异常及 UI 回归检查。
- 内置加载器版本字段使用纯数字 `0.3.0`；本次创建 GitHub 预发布，不自动更新工坊。
- 完善中英说明、分支索引、旧存档重调查规则、独立知识备份/重置、开发复现和故障排查。

English: investigation detail hints unlock after actual memory production, using separate per-character files. Existing mastered books work immediately. Bilingual install, migration, backup and compatibility documentation is included.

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
