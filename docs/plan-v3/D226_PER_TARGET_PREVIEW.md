# D226 逐目标选项预览（per-target choice preview）

日期：2026-12-28（核心验证通过／未验收）

## 0. 目标

D225 让逐目标选项在结算时对每个目标独立掷点，但玩家/AI 界面看到的 `TabletopChoiceEvaluation` 仍只有按主目标算的一组概率。本批为逐目标选项补齐「每个目标各自的可用性、禁用原因、AI 权重与检定/系列赛概率预览」，让 UI 能在选择前展示「对甲胜率高、对乙胜率低」这类信息，也为后续逐目标 AI 选项目标提供数据基础。

## 1. 选项评估 DTO

- 新增 `[Serializable] TabletopChoiceTargetEvaluation`：`targetCharacterId`、`targetRealmId`、`isVisible`、`isEnabled`、`disabledReason`、`effectiveAiWeight`、`preview`（`TabletopChoicePreview`）。
- `TabletopChoiceEvaluation` 增 `perTargetResolution`（默认 false）与 `List<TabletopChoiceTargetEvaluation> targetPreviews`（默认空）。既有字段与默认行为不变，仅增量。

## 2. 规划检定系统入口

- `PlanCheckSystem.EvaluateChoiceForTargets(actorId, targetIds, targetRealmIds, options, optionId)`：
  - 对每个目标人物调用既有 `EvaluateChoices(actorId, targetCharacterId, options)`，取同一 `optionId` 的评估复制出该目标的可见性/禁用原因/AI 权重/预览；目标政权按同下标配对（缺省 -1）。
  - 目标列表为空返回空列表；找不到选项时该目标标记 `isVisible=false`、`isEnabled=false`、`disabledReason="option_not_found"`。
  - 所有目标使用同一套 `TabletopChoiceEngine` 规则与角色快照，不引入新公式。

## 3. 世界层接线

- `GameWorld.EvaluatePendingChoiceEventOptions`：
  - 仍先按主目标评估所有选项（兼容旧 UI 与 AI 选择）。
  - 对事件定义中 `perTargetResolution=true` 的选项，按评估 `optionId` 对齐后写入 `evaluation.perTargetResolution=true`，并调用 `PlanChecks.EvaluateChoiceForTargets` 填 `targetPreviews`；目标清单取待决实例 `targetCharacterIds/targetRealmIds`（空回退主目标）。
  - 非逐目标选项保持 `perTargetResolution=false` 与空 `targetPreviews`。
- `GetPendingChoiceEventInbox` 的每个 `ChoiceEventInboxItem.options` 因此自动携带逐目标预览，无需增加新字段。

## 4. 测试与验证

- EditMode：`KnowledgeAndEventTests.PerTargetPreview_EvaluatesEachTargetIndependently`（同一拼点选项对弱/强目标的胜率预览不同，逐目标 DTO 保留各自概率）。
- 新增 `verifier/v54/PerTargetPreviewCheck`：基于 v45 选项层验证器，覆盖 `EvaluateChoiceForTargets` 的目标/政权配对、概率差异、目标检定画像差异、AI 权重、未知选项 `option_not_found`、空列表、DTO 默认值，以及选项层/规划系统/世界层/EditMode 接线；Debug/Release `PER_TARGET_PREVIEW_CHECK_OK assertions=57 wiring=8`。
- v33–v54 Debug/Release 全量与 A2 结果见 `verifier/runs/v54-runs.log`。

## 5. 已知边界（未做）

- 逐目标 AI 选择仍未按目标分别选选项：`ResolveChoiceByAi` 继续以主目标预览选一个选项，再对该选项做逐目标结算。
- 逐目标预览不包含「目标对选项的可见性因目标而异」的完整 UI 绘制；当前仍复用既有 `TabletopChoiceEngine` 的评估规则（条件主要读发起者画像）。
- 事件 UI 控件绘制、多国组织事件、真实 Unity COMPILE_OK/EditMode/PlayMode/整世界存档/WebGL/独立复核仍未做；D215 兵种系统改进仍独立待办。
