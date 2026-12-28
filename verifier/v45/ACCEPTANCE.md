# v45 规划/事件 CK3 风格选项检定层验收（D216b）

## 范围

按用户 2026-12-28 澄清：密谋/谋划谋略属于规划大系统，不是战争系统专属；所有事件涉及相对方能力鉴定都需要统一 TRPG 检定/拼点；但并非全部是纯拼点，还有 CK3 风格的**选项**（条件可见/禁用、AI 权重、选择前概率预览、成功/失败/部分成功分支）。兵种系统是另外一条线（D215），不并入本项。

- **选项核心**：`TabletopChoice.cs`
  - `TabletopChoiceResolution`：`Deterministic` / `SingleCheck` / `Contest` 三种结算方式。
  - `TabletopChoiceRequirement`：`AttributeAtLeast/AttributeBelow/SkillAtLeast/SkillBelow`；`hideWhenFailed=true` 隐藏选项，否则显示禁用并带 `failureText`。
  - `TabletopChoiceOption`：`optionId/label/description/tone/aiWeight`、检定属性/技能/难度/情境修正/骰式覆盖、拼点目标属性/技能/修正/先胜局数、结果分支（`resultCode/resultSummary/effectId/effectAmount`）、确定性结果码。
  - `TabletopChoicePreview`：选择前展示双方画像、个人检定四段区间概率、拼点系列赛概率与成功概率（CK3 式 tooltip 数据）。
  - `TabletopChoiceEngine`：`BuildPreview`、`EvaluateOption(s)`、`ChooseWeighted`（可见可用且权重 >0；全 0 等概率退化）、`Resolve`（确定性/单项/拼点分支映射；大成功无独立分支回落成功，部分成功无独立分支回落成功，否则失败；无分支时回落 `success/partial_success/failure`）。
- **统一入口**：`PlanCheckSystem` 新增 `BuildActorSnapshot`、`EvaluateChoices`、`ResolveChoice`、`ResolveChoiceByAi`（支持 `forcedOptionId` 模拟玩家点击）、`RecordChoice`；`LastChoice` 记录最近选择。RNG 仍由世界 seed + 当前日 + 稳定 choice/option id + index 派生；单项/拼点底层结果同步更新 `LastSingleCheck/LastContest`。
- **计划存档**：`Plan/PlanSaveData/PlanSystem` 新增并持久化 `lastChoiceId/lastChoiceOptionId/lastChoiceResultCode`，与既有单检/拼点快照并用。
- **真实消费者**：`IntriguePlanSystem.Execute` 改为构建 `plot.resolve`（标签「收网」）`TabletopChoiceOption`，经 `ResolveChoiceByAi` 结算；选项内部用 `Conspiracy + intrigue` vs `Conspiracy + counter_intrigue` 三局两胜拼点；成功 `intrigue_success`，失败 `intrigue_exposed` 并 +15 恶名；`RecordChoice` 写计划快照。密谋仍由 `PlanSystem` 的 `PlanType.Intrigue` 调度，归属规划大系统；战争/兵种系统不参与该流程。
- **边界**：没有新增具体事件内容/选项表（无内容消费者时不造事件库）；文化演化与事件队列尚未接线；D215 兵种系统仍未开始；真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做。

## 必须满足

1. 满足条件的选项可见可用且保留 AI 权重；条件失败且不隐藏则禁用、`effectiveAiWeight=0`、保留禁用原因与预览；`hideWhenFailed` 选项不可见。
2. 单项选项预览：70 谋略（+2）+40 密谋技能（+4）=+6；1d20+6 vs 15 成功概率 12/20；四段区间概率和为 1。
3. 拼点选项预览：双方修正分别为 +6/+2，系列赛概率和为 1，`successProbability` 等于发起方系列赛胜率。
4. 确定性选项走 Success 分支；单项选项结果档与 `TabletopCheckResult.outcome` 一致并映射到结果分支；禁用/隐藏分别返回 `option_disabled/option_hidden`；大成功与部分成功分支回落符合规则。
5. 拼点选项结果档由发起方是否获胜决定，结果码落到胜负分支；同种子可复现。
6. `PlanCheckSystem` 角色快照复制属性/技能；同 seed/day/choiceId/index 复现同一次选项检定；`ResolveChoiceByAi` 强制选择不标 `chosenByAi`、AI 选择标记；未知选项 `option_not_found`、无可用选项 `no_enabled_option`；`RecordChoice` 同时写选项、单项/拼点快照。
7. 接线断言：`PlanCheckSystem` 暴露选项入口；`IntriguePlanSystem` 使用 `TabletopChoiceOption + ResolveChoiceByAi + RecordChoice`；`Plan/PlanSaveData/PlanSystem` 贯通选项快照字段。
8. v45 Debug/Release `OPTION_CHOICE_CORE_CHECK_OK assertions=47 wiring=4`；v44 同步后仍 `TABLETOP_PLAN_CHECK_OK assertions=100 wiring=9`；v33–v45 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1581`；轨迹入 `verifier/runs/v45-runs.log`。