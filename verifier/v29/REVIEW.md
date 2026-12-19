# v29 本地 Git 元数据恢复复核

## 最终结果

- 已在原工作树恢复 `.git`，当前分支为 `architecture-2-0-refactor`，HEAD 与远端同为 `4eaf651d6216595545285fb4924d64b2c58c4a34`。
- upstream 为 `origin/architecture-2-0-refactor`，origin 为 `https://github.com/Lansutz/Myriad-Creation-A-Phantasm-of-Passing-Aeons.git`。
- 混合重置只把 HEAD／索引对齐远端基线，没有 checkout 或 hard reset。`git status --porcelain=v1` 识别 243 个状态项：143 个工作树修改、33 个工作树删除和 67 个未跟踪项；暂存区差异为 0。
- 恢复前清单含 3470 个文件。排除验证过程必然追加的 `verifier/runs/v29-runs.log` 后，3469 个文件的恢复前后 SHA-256 完全一致，过滤清单 diff 为 0。
- 命令行本地写读验证成功：`git write-tree` 生成／读取树对象 `911e096f05c7348f09a49eed2ab2e3557c8a8ec9`，`git cat-file` 类型为 `tree`，`.git` 与索引可写。
- 命令行远端只读连通与 fetch 均已成功。未执行 push 或 push dry-run，因此本记录不声称已恢复或验证 GitHub 推送授权。

## 失败与修正

1. 第一次 `ls-remote` 因 GnuTLS 接收错误 exit 128；等待后仅重试一次，取得目标分支实际 SHA。
2. 原地 init 后第一次 fetch 遇到同类 TLS 错误；仅重试 fetch 一次成功，随后 mixed reset 和 upstream 设置成功。索引刷新耗时 237.22 秒，但未改工作树。
3. 首轮最终验证在第二次全量哈希时达到 300 秒工具时限，后清单仅 2784／3470 行，未据此宣称一致。随后只补哈希剩余 686 个文件，补齐 3470 行。
4. 补齐后的原始 diff 只有 `verifier/runs/v29-runs.log`，原因是验收过程持续追加日志。保留原始清单和 diff，另仅过滤这一追加日志后比较，3469 个文件一致，最终验证 exit 0。

## 操作边界

未执行 `reset --hard`、`checkout -- .`、`clean`、commit、push、merge 或分支删除，未修改 Git 用户身份或凭据。v28 及更早验证目录未覆盖。后续 `verifier/README.md` 的 v29 索引追加属于本任务要求的验证文档更新，不属于恢复前／后工作树不变性比较阶段。真实 Unity、Test Runner、WebGL、浏览器和发布验收状态不因 Git 恢复而改变。
