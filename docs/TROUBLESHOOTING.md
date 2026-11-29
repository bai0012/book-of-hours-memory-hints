# 故障排查 / Troubleshooting

| 现象 | 优先检查 |
|---|---|
| 管理器找不到 MOD | `mods/正确文件夹/synopsis.json` 是否存在，是否多套一层目录，是否误下源码 ZIP |
| 看得到 MOD 但功能不生效 | 官方 GHIRBI 和本 MOD 都已启用，且启用后完整重启；检查是否重复启用本地/工坊副本 |
| 未掌握书籍不显示/不高亮 | 这是防剧透规则；需要该实例 mastery 达到相应 mystery 难度 |
| 旧存档家具没有提示 | 0.3.0/高亮版没有可回溯的原生调查标记；若没有独立记录，需要再成功调查一次 |
| 只有书籍，没有物品详情图标 | 0.2.2 仅支持书籍；物品详情需要调查分支 0.3.0 |
| 图标有了，但点回忆槽或中键没高亮来源 | 详情图标和来源高亮是不同 MOD；启用 Memory Source Highlights |
| 点击研究回忆槽没追加来源 | 研究中应有技艺和教诲，目标槽为空、活动且未封锁，研究未开始；制作工作站的回忆槽不适用 |
| 中键教诲没触发 | 高亮版需 0.1.1；点击实际可见教诲，不要拖拽；短时间连续点击受原版冷却限制；教诲需有受支持的升级性相 |
| 来源被高亮，但不能塞进回忆槽 | 应先阅读/调查来源，取得回忆后再放回忆；提示不会改变物品类型或槽位接受规则 |
| 相同物品换角色后不提示 | 调查知识按角色隔离；书籍仍按实例原生掌握判断 |
| 换电脑后物品知识消失 | 同步原版存档时需另行复制两个独立 discoveries 目录 |
| 删除高亮版记录后仍提示已知物品 | 高亮 MOD 还会只读导入书籍调查版保留的记录，检查另一个目录 |

## 日志与报告

在实际 Unity 配置/存档目录的 `Player.log` 搜索 `[Book Memory Hints]` 或 `[Memory Source Highlights]`。启用后完整重启，成功时包含版本号与 `enabled through the game's native DLL loader`。

需要详细诊断时，以环境变量 `BOH_MEMORY_HINTS_DEBUG=1` 或 `BOH_MEMORY_SOURCES_DEBUG=1` 启动对应 MOD 的游戏进程；修改变量后应重启进程。无效效果、随机/动态奖励可能被保守跳过。

报告问题请提供：游戏版本、MOD 名称/版本、启用的其他 MOD、复现步骤和相关日志片段。请先移除日志或存档中的个人信息；无需直接公开整个存档。

独立知识文件损坏/格式未知时保留原文件、不推测解锁，并记录警告；新发现可在本次会话使用。可关闭游戏后备份文件，再尝试还原有效 `.bak`。不要把损坏 JSON 当原版存档编辑。

## English

Confirm the Native ZIP folder layout, official GHIRBI, and a full restart. Avoid duplicate Workshop/local copies. Book-only 0.2.2 does not provide item hints, and the detail mod does not provide source highlighting. The highlighter's global middle-click shortcut requires 0.1.1.

Unknown items and unmastered books are intentionally hidden. Old investigations without a knowledge file must be repeated. A highlighted source must be read/investigated normally; it does not become a memory or change slot acceptance.

For reports, include the game and mod versions, other enabled mods, steps, and relevant `Player.log` lines. Debug variables are `BOH_MEMORY_HINTS_DEBUG=1` and `BOH_MEMORY_SOURCES_DEBUG=1`. Back up independent knowledge directories when moving saves. Corrupt knowledge files are preserved and reported rather than overwritten.
