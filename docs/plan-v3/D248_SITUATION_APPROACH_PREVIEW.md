# D248 持续事态应对方式取舍预览（2026-12-31 / 2027-01-01）

> 承接 D243 未做的“Approach 取舍预览”；按大宪章 §0.6–0.7 核对现有模块、参考证据与原则。

## 1. 现有模块与缺口

- `EventSituationDirector` 已有 `SetApproach`、`GetActiveDrift`、`GetDriftBreakdown`、`Tick` 与 `GetActiveStates`；世界层 `TickEventSituations` 会按日扣 `treasuryPerDay` 并在国库不足时自动清空 approach。
- 但 UI/玩家在切换 approach 前拿不到一份统一预览：每种 approach 的“若采用后的有效漂移、每时段财政成本、当前国库是否够用、预计到解决/失败的天数、当前是否正在使用、事态是否仍活跃”。D243 只暴露了事后漂移分解，没有事前取舍视图。
- Stellaris Situation 的公开设计说明强调：玩家通过 Approach 回应事态、Approach 有持续成本/效果、tooltip 列出全部贡献因素、进度条可从中间双向拉动（见研究笔记 §6 与 Dev Diary #245）。本批将这一“成本/漂移透明取舍”落到 Myriad 的确定性规则中，不引入隐藏修正。

## 2. 设计

新增核心数据契约（`EventSituation.cs`）：

1. `SituationApproachOptionPreview`：`key/name/summary/driftDelta/effectiveDrift/treasuryPerDay/isCurrent/isAffordable/isAvailable/disabledReason/daysToResolve/daysToFail`。
2. `SituationApproachPreview`：`definitionId/realmId/isActive/disabledReason/progress/minProgress/maxProgress/baseDailyDrift/currentApproachKey/currentEffectiveDrift/realmTreasury/canClearApproach/options`。
3. `EventSituationDirector.GetApproachPreview(definitionId, realmId, realmTreasury)`：
   - 定义不存在返回 null；未启动返回 `isActive=false, disabledReason="situation_not_active"`；已结束返回 `isActive=false, disabledReason="situation_ended"`，逐选项 `isAvailable=false` 并给同样原因。
   - 每个 approach 的 `effectiveDrift = baseDailyDrift + driftDelta`；`isAffordable = realmTreasury >= treasuryPerDay`（与 Tick 扣款一致）；`isCurrent` 仅活跃且 key 等于当前 `approachKey`；`canClearApproach` 仅活跃且当前有 approach。
   - `daysToResolve/daysToFail` 按 `ceil(进度差 / |effectiveDrift|)` 确定性估算；该方向漂移不为正/负或已越过边界时返回 `-1/0`，避免除零与无限。
4. 世界层 `GameWorld.GetSituationApproachPreview(situationId, realmId)`：调用 `EnsureChoiceEventDefinitions`，从 `realms[realmId].treasury` 取当前国库调用核心预览；不改变 Tick、存档或任何结算。

## 3. 测试与验证

- EditMode 新增 `SituationApproachPreview_ReportsTradeoffsAffordabilityAndEndStates`：未启动/活跃/当前/结束状态，成本可负担性，有效漂移，预计天数，当前标记与清空标记。
- 新增 `verifier/v76/SituationApproachPreviewCheck`：未定义返回 null、未启动/已结束原因码、活跃预览漂移/成本/天数（调停 -0.45 预计 9 天失败、施压有效 0 两端 -1）、国库 0.01/0.05 边界、切换当前与 canClearApproach、正漂移 8 天解决与零漂移 -1、世界层包装接线；Debug/Release 均 `SITUATION_APPROACH_PREVIEW_CHECK_OK assertions=35 wiring=7`。
- 回归 v33–v76 Debug/Release 全过、A2 正常。

## 4. 未完成

- 真实 Unity UI 面板/按钮/tooltip 绘制尚未实现；目前为 UI 可消费的数据契约。
- Stellaris 式更复杂贡献因素（事件临时修正、多来源合算）与“预计天数随未来阶段事件变化”的模拟估算未做；真实 Unity 验收仍在 D213 收口；D215 兵种系统改进独立顺延。
