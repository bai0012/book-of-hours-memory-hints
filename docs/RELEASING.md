# 发布约定 / Release policy

| 分支 / Branch | 产品与功能 / Product | Release | 安装包 / Player ZIP |
|---|---|---|---|
| [`main`](https://github.com/bai0012/book-of-hours-memory-hints/tree/main) | Book Memory Hints：已掌握书籍的详情回忆图标 / Mastered-book detail hints | [0.2.2 · 稳定 / Stable](https://github.com/bai0012/book-of-hours-memory-hints/releases/tag/v0.2.2) | [BookMemoryHints-Native-0.2.2.zip](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/v0.2.2/BookMemoryHints-Native-0.2.2.zip) |
| [`feature/consider-memory-hints`](https://github.com/bai0012/book-of-hours-memory-hints/tree/feature/consider-memory-hints) | Book Memory Hints：另加首次成功调查后的家具/物品详情提示 / Adds discovered investigation hints | [0.3.0 · 预发布 / Pre-release](https://github.com/bai0012/book-of-hours-memory-hints/releases/tag/v0.3.0) | [BookMemoryHints-Native-0.3.0.zip](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/v0.3.0/BookMemoryHints-Native-0.3.0.zip) |
| [`feature/memory-source-highlights`](https://github.com/bai0012/book-of-hours-memory-hints/tree/feature/memory-source-highlights) | 独立 Memory Source Highlights：回忆槽点击与全局教诲中键高亮 / Slot and global Lesson shortcut | [0.1.1 · 预发布 / Pre-release](https://github.com/bai0012/book-of-hours-memory-hints/releases/tag/memory-source-highlights-v0.1.1) | [MemorySourceHighlights-Native-0.1.1.zip](https://github.com/bai0012/book-of-hours-memory-hints/releases/download/memory-source-highlights-v0.1.1/MemorySourceHighlights-Native-0.1.1.zip) |

## 不混淆产品与历史版本

书籍版使用 `v<version>` 标签；独立高亮版使用 `memory-source-highlights-v<version>` 标签。已发布标签与历史安装包不重新指向新提交。文档/打包修订若需要更新稳定附件，递增补丁版本并发布新标签，而不是把不同源码打成旧标签包。

调查版和高亮版标记 GitHub pre-release，不覆盖 main 稳定版的 Latest。各 Release 正文提供中英功能、安装、知识与验证范围说明。发布到 GitHub 不等于更新 Steam 工坊；工坊需通过游戏的 MOD 管理器另行上传。

## 每次发布

1. 检查分支、Git 工作区、README/英文说明、CHANGELOG、清单、程序集版本和运行日志版本一致。
2. 使用该产品的构建脚本完成 Release 编译与离线检查，按改动与既有证据完成需要的原生回归。
3. 检查原生 ZIP 的 DLL 白名单，排除游戏程序集、旧入口、测试探针、存档和本地工具。
4. 提交源码/文档并创建指向该提交的不可移动发布标签。源码附件从该标签 `git archive` 生成，确保与 GitHub Source code 一致。
5. 为安装 ZIP 与源码 ZIP 生成 `SHA256SUMS.txt`；只把这些制品上传 Release，不提交到 Git。
6. 先创建草稿、上传并核对附件名/大小/服务端 SHA-256，然后发布。新预发布版本明确使用非 Latest，main 稳定版才更新 Latest。

源码归档示例（将标签和输出路径换成当前产品）：

```powershell
git archive --format=zip --prefix=source/ --output=artifacts/source.zip TAG
Get-FileHash artifacts/package.zip -Algorithm SHA256
```

附件的文件名、版本和产品必须一致；`BookMemoryHintsNative` 与 `MemorySourceHighlightsNative` 不互相替代。完整验证边界保留在技术文档，不能把合成探针宣称为完整实际游玩测试。

## English

Book-detail releases use `v<version>`; the independent highlighter uses `memory-source-highlights-v<version>`. Preserve historical tags. Publish native ZIPs, exact-tag source ZIPs and SHA-256 sums as release assets; keep compiled artifacts out of Git. Upload and verify a draft before publishing. Feature pre-releases must not replace the stable release as Latest. GitHub publication does not update Steam Workshop.
