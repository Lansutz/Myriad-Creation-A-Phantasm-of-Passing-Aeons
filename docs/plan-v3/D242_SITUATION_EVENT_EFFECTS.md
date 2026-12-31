# D242 持续事态的事件效果、预检与示例内容

> 承接 D241；遵循 `RESEARCH_NOTES_SYSTEM_DESIGN.md` 的设计约束：真实因果可解释、低耦合、确定性、反刷屏、可模组化。

## 一、目标

让事件选项能真正推动/启动持续事态，而不是只能看进度钟空转：
- `SituationStart`：行动方政权启动一个事态（使用定义的起始进度）。
- `SituationAdjust`：调整行动方政权当前活跃事态的进度（可正可负）。
- 选项预检：不可执行的选项在预览与 AI 选择前禁用，给稳定原因码，避免“选了静默失败”（对齐 D230 外交预检与 D234 组织预检）。

## 二、实现

- **枚举**：`EventEffectKind.SituationStart=25`、`SituationAdjust=26`；均在 `IsRealmScopedChoiceEffect` 内，按行动方政权（`outcome.realmId`）执行。
- **校验**：两种效果必须带非空 `detail`（事态 id）；`SituationAdjust.amount` 必须有限。
- **世界执行**（`ApplySingleChoiceEventEffect`）：
  - `SituationStart`：`EventSituations.Start(detail, outcome.realmId, absoluteDay)`；同一政权同一事态已活跃时 `Start` 返回 null，不重置已有进度。
  - `SituationAdjust`：`EventSituations.Adjust(detail, outcome.realmId, effect.amount)`；不要求定义存在（不存在时无操作），活跃状态由预检保证。
- **预检**（`EvaluatePendingChoiceEventOptions` 追加 `ApplySituationOptionAvailability`）：
  - 空 detail → `missing_situation_id`；
  - 定义未注册 → `unknown_situation`；
  - `SituationStart` 已活跃 → `situation_already_active`；
  - `SituationAdjust` 未活跃 → `situation_not_active`。
- **内容**：`Events.json` 新增 2 条事件（共 26）：
  - `court.faction_tension`：`open_inquiry` 以 `SituationStart` 启动 `court.faction_dispute`，`ignore_tension` 写记忆旗标。
  - `court.faction_compromise`：`broker_compromise` 以 `SituationAdjust` 减 2 并记编年史，`press_advantage` 加 1 并记编年史，`take_no_action` 观望。
  - 效果引用既有事态 `court.faction_dispute`（D241 Situations.json），阶段事件仍走 D241 的延迟事件入队。

## 三、验证

- EditMode：`SituationEffects_ValidateAndDriveProgress`（效果校验、缺 detail 拒绝、事态启动/调整触发阶段）。
- 新增 `verifier/v70/SituationEffectsCheck`：枚举值、EventDefinition 校验、Events.json 26 条与两事件效果、世界/预检/测试/文档接线。
- 回归 v33–v70，A2 架构校验。
