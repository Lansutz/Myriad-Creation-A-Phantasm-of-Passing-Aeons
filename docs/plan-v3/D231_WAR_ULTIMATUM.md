# D231 宣战事件效果、停战条件与边境最后通牒

日期：2026-12-30（核心验证通过／未验收）

## 0. 目标

D217 设计文档把「事件触发的计划/宣战等深度联动」列为未做；D228–D230 已让事件可以建立使馆与缔结/解除同盟并预检门槛。本批补上宣战动作：事件效果通过既有 `DiplomacyManager.DeclareWar` 正式宣战，同时补停战期事实/条件与选项预检，并新增「边境最后通牒」事件作为示例。

## 1. 事件定义与条件

- `EventEffectKind.DiplomacyWar = 17`：向 `TargetRealm` 宣战；`detail` 作为宣战理由文本（空则 `event:<eventId>`），调用 `DiplomacyManager.DeclareWar(actorRealm, targetRealm, reason)`。
- `EventConditionKind.TargetRealmHasTruce = 25`：`TargetRealm` 与 Actor 处于停战期（`truceUntilDay >= 0 && CurrentDay < truceUntilDay`）；读 TargetRealm 事实，缺失不成立，支持 `negate`。
- `EventRealmFacts.isTruceActive`（默认 false）：`BuildEventRealmFacts` 从既有 `DiplomaticRelation.truceUntilDay` 与 `_diplomacyManager.CurrentDay` 计算。

## 2. 世界层效果与预检

- `DiplomacyWar` 纳入 `IsRealmScopedChoiceEffect`，`AllTargets`/逐目标结算映射为 `TargetRealm`；`ApplySingleChoiceEventEffect` 新增分支，仅在外交管理器存在、双方政权 id 合法且不同时调用 `DeclareWar`（其内部处理停战期、重复开战等既有拒绝逻辑）。
- D230 预检扩展：含 `DiplomacyWar` 效果的选项在评估时检查目标政权事实，已处于战争返回 `already_at_war`，处于停战期返回 `truce_active`，目标缺失/同政权返回 `invalid_target_realm`；这些选项被禁用并附原因码，AI 也会跳过。

## 3. 内容

- `Events.json` 新增 `diplomacy.border_ultimatum`（边境最后通牒，共 15 个事件）：
  - `targetPolicy = NeighborRuler(8)`，权重 4、冷却 360 日、过期 45 日、优先级 5。
  - 条件：`IsRuler`、`TargetExists`、`TargetRealmIsNeighbor`、`TargetRealmRelationBelow=20`、`TargetRealmAtWar` 取反、`TargetRealmHasTruce` 取反。
  - 选项：`issue_ultimatum`（军事属性单检，难度 24；失败威望 -2/关系 -3，部分成功关系 -4，成功效果 `kind:17 subject:3 detail:"边境最后通牒"` + 编年史）、`hold_back`（压力 +1、关系 +1）。

## 4. 测试与验证

- EditMode：`KnowledgeAndEventTests.DiplomacyWarEffect_AndTruceConditionValidate`（枚举值 17/25、停战条件真假、带宣战效果的事件校验）。
- 新增 `verifier/v59/WarUltimatumEventCheck`：基于 v58 验证器，覆盖枚举值、停战/非战争条件事实、邻国和平无停战 vs 停战期事件权重（4 vs 0）、带宣战效果的事件校验、内容 JSON 与源码接线；Debug/Release `WAR_ULTIMATUM_EVENT_CHECK_OK assertions=278 wiring=41`。
- v33–v59 Debug/Release 全量与 A2 结果见 `verifier/runs/v59-runs.log`。

## 5. 已知边界（未做）

- `DiplomacyWar` 直接调用 `DeclareWar`（无战争正当性/战争目标 `DeclareWarWithJustification` 流程），也未与计划系统、军队动员联动；事件条件仍需自行确保目标非停战、非交战，预检只是兜底禁用。
- 独立多国组织/议会模型、事件 UI、真实 Unity COMPILE_OK/EditMode/PlayMode/整世界存档/WebGL/独立复核仍未做；D215 兵种系统改进仍独立待办。
