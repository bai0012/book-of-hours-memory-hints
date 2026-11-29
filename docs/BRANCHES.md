# 分支与下载 / Branches and downloads

| 分支 / Branch | 产品与功能 / Product | Release | 安装包 / Player ZIP |
|---|---|---|---|
| [`main`](https://github.com/bai0012/book-of-hours-memory-hints/tree/main) | Book Memory Hints：已掌握书籍的详情回忆图标 / Mastered-book detail hints | [0.2.2 · 稳定 / Stable](https://github.com/bai0012/book-of-hours-memory-hints/releases/tag/v0.2.2) | [BookMemoryHints-Native-0.2.2.zip](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/v0.2.2/BookMemoryHints-Native-0.2.2.zip) |
| [`feature/consider-memory-hints`](https://github.com/bai0012/book-of-hours-memory-hints/tree/feature/consider-memory-hints) | Book Memory Hints：另加首次成功调查后的家具/物品详情提示 / Adds discovered investigation hints | [0.3.0 · 预发布 / Pre-release](https://github.com/bai0012/book-of-hours-memory-hints/releases/tag/v0.3.0) | [BookMemoryHints-Native-0.3.0.zip](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/v0.3.0/BookMemoryHints-Native-0.3.0.zip) |
| [`feature/memory-source-highlights`](https://github.com/bai0012/book-of-hours-memory-hints/tree/feature/memory-source-highlights) | 独立 Memory Source Highlights：回忆槽点击与全局教诲中键高亮 / Slot and global Lesson shortcut | [0.1.1 · 预发布 / Pre-release](https://github.com/bai0012/book-of-hours-memory-hints/releases/tag/memory-source-highlights-v0.1.1) | [MemorySourceHighlights-Native-0.1.1.zip](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/memory-source-highlights-v0.1.1/MemorySourceHighlights-Native-0.1.1.zip) |

新增开发分支 [`feature/aspect-intersection-filter`](https://github.com/bai0012/book-of-hours-memory-hints/tree/feature/aspect-intersection-filter)：独立 **Aspect Intersection Filter 0.1.0**，中键性相图标叠加 AND 条件，左键空白清除；尚无独立 Release。详见该分支 README 与 [实现文档](aspect-intersection-filter.md)。

上表为已发布产品；本分支另含第四个开发产品。各分支 README 介绍各自主要产品；预发布与开发版本仍需完整实际游玩和第三方组合确认。

- **Book Memory Hints 0.2.2 与 0.3.0 是同一个 MOD 的不同版本**，使用同一个 `BookMemoryHintsNative` 文件夹。选择一个版本，不要同时启用两份。
- **Memory Source Highlights 是独立 MOD**，使用 `MemorySourceHighlightsNative` 文件夹，可单独使用，也可和上述任一书籍详情版本配合。已验证与 0.3.0 共存。
- 高亮 MOD 不负责在详情栏追加图标；书籍详情 MOD 不负责全局中键快捷操作。
- 0.3.0 与高亮 MOD 各自记录自己的调查知识。高亮 MOD 只读复用 0.3.0 的记录，不覆盖对方文件。书籍掌握一直由原版状态判断。

## 下载文件如何选择

玩家下载 `*-Native-*.zip`，不要把源码 ZIP 或 GitHub 自动生成的 Source code 当安装包。每个 Release 都附带安装 ZIP、与标签一致的源码 ZIP、`SHA256SUMS.txt`。编译制品只放 Release，不提交进 Git 历史。

`releases/latest` 指向 `main` 的稳定书籍版。调查版和高亮版请使用上表的独立 Release 链接，不要通过 latest 猜测产品。

## English

Choose **one** Book Memory Hints version: 0.2.2 for book-only detail hints, or the 0.3.0 pre-release for additional investigation hints. They share the same mod folder and must not be enabled as two copies.

Memory Source Highlights is a separate mod for highlighting existing memories and their known sources. It has its own folder and may run alone or alongside Book Memory Hints. Detail icons and source highlighting are separate features.

The fourth branch, `feature/aspect-intersection-filter`, develops **Aspect Intersection Filter 0.1.0**, an independent middle-click AND filter for actual item aspects. It uses its own `AspectIntersectionFilterNative` folder and has no independent Release yet. It can coexist with the other mods.

Players need the **Native ZIP**. Source ZIPs are for developers. Every release includes a native package, source matching the tag, and SHA-256 checksums. The two feature releases are marked pre-release; `/releases/latest` remains the stable book-only release.
