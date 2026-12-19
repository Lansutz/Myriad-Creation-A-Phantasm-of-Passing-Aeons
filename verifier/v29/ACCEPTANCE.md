# v29 本地 Git 元数据恢复验收

## 范围

在不提交、不推送、不覆盖工作树的前提下，为 `/mnt/agents/output/.work/myriad-latest` 恢复本地 Git 元数据。目标分支为远端实际存在的 `architecture-2-0-refactor`，远端仓库为 `https://github.com/Lansutz/Myriad-Creation-A-Phantasm-of-Passing-Aeons.git`。本版本只验证版本控制基础设施，不改变 D200 产品结论，也不声称恢复远端推送授权。

## 必须满足

1. 恢复前记录关键产品、文档和验证文件的 SHA-256 清单；恢复后逐项一致，证明没有通过 hard reset、checkout 或重新克隆覆盖现有工作。
2. 在缺失 `.git` 的既有工作树内初始化元数据，当前分支必须是 `architecture-2-0-refactor`，origin URL 必须与目标仓库一致。
3. 通过命令行 Git 只读获取远端分支；若远端获取失败，不得把 HEAD 指向其他分支或伪造远端跟踪状态。
4. 只在获取成功后把本地 HEAD 和索引对齐到远端实际提交，使用不触碰工作树的 mixed reset；不得执行 `reset --hard`、`checkout -- .`、`clean`、commit 或 push。
5. 恢复后 `HEAD` 等于远端 `architecture-2-0-refactor` 的实际 SHA，分支 upstream 指向 `origin/architecture-2-0-refactor`，`git status` 能把当前工作树与远端基线的差异列为未提交改动。
6. 验证 `.git` 对命令行可写：`git write-tree` 能从当前索引写出树对象，且 `git cat-file` 能读取该对象；该操作不得形成提交。
7. 验证命令行远端只读连通性；推送授权只可根据实际只读权限信息说明，不以 dry-run 或真实 push 冒充授权恢复，不输出凭据。
8. 所有诊断、失败、恢复和验证命令均追加到 `verifier/runs/v29-runs.log`。v28 及更早目录不覆盖，verifier/README.md 只追加 v29 索引。

## 保留边界

本切片不提交、不推送、不合并、不清理本地改动，不声称 D196–D200 已进入任何提交或远端分支。真实 Unity、Test Runner、WebGL、浏览器和发布验收边界不变。
