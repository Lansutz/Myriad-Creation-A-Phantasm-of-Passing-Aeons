# D246 事件/谋划选项后果预览与检定透明化（2026-12-31）

> 承接研究笔记 §7.1–7.2 的 RPG 检定展示线；按大宪章 §0.6–0.7（先盘点、批判借鉴、贴合现有系统）执行。

## 1. 现有模块与缺口

- `Simulation.Planning/TabletopChoice.cs` 的 `TabletopChoicePreview` 已提供 `actorProfile`（骰子/属性/技能/情境修正）、`difficulty`、`bands`（四档区间与精确概率）和 `contestProbabilities`。
- 但预览没有把**选项的 `outcomes` 分支**（resultCode/resultSummary/effectId/effectAmount）映射到各结果档；UI 即使知道“35% 失败”也看不到失败的具体后果摘要，需要再去猜或读别处。BG3/D&D 经验与此前批评都指出：检定可见但后果不可预期会造成规划任意感与读档焦虑；反之完全隐藏又损失扮演乐趣。可取的折中是“结果档、概率、修正与后果摘要都可见”。
- 现有结算 `Resolve` 通过 `FindBranch`/`ApplyFallbackResult` 决定结果码；预览必须复用同一映射，避免“预览一套、结算另一套”。

## 2. 设计

1. 新增 `TabletopChoiceOutcomePreview`：`outcome`、`bandId`、`minTotal`、`maxTotal`、`probability`、`isFullSuccess`、`resultCode`、`resultSummary`、`effectId`、`effectAmount`。
2. `TabletopChoicePreview.outcomePreviews`：
   - **Deterministic**：1 条，`bandId="deterministic"`，概率 1，展示 `FindDeterministicBranch` 或 `deterministicResultCode/Summary`。
   - **SingleCheck**：与 `bands` 一一对应 4 条，复用 `FindBranch(option, band.outcome)`；无分支时使用与 `ApplyFallbackResult` 相同的保底码 `success/partial_success/failure`。
   - **Contest**：2 条 `contest_win`/`contest_loss`，概率取 `successProbability` 与 `1-successProbability`，分支按 `FindBranch(Success/Failure)`。
3. 不改变任何结算逻辑、概率或 RNG；只在 `BuildPreview` 追加只读数据，`EvaluateOption`、`EvaluateChoices`、`EvaluateChoiceForTargets`、`TabletopChoiceResolutionResult.preview` 自动携带。

## 3. 测试与验证

- EditMode 新增 `TabletopChoiceOutcomePreviews_ReflectBranchesAndProbabilities`：单检四档对齐 band、概率和 1、大成功回落成功分支、失败摘要/效果载荷、拼点胜败各 1 与概率和 1。
- 新增 `verifier/v74/OutcomePreviewCheck`：单检分支/保底/确定选项/拼点与结算保留预览，以及 `TabletopChoice.cs` 接线与 EditMode 测试登记；Debug/Release 均 `OUTCOME_PREVIEW_CHECK_OK assertions=39 wiring=6`。
- 回归 v33–v74 Debug/Release 全过、A2 正常。

## 4. 未完成

- 未实现真正的 Unity UI 控件绘制（结果卡片/概率条/禁用原因排版）；`outcomePreviews` 目前是 UI 可消费的数据契约。
- 被动检定/团体检定、优势/劣势骰、逐项修正来源列表仍未实现；真实 Unity EditMode/PlayMode 验收仍在 D213 收口。
