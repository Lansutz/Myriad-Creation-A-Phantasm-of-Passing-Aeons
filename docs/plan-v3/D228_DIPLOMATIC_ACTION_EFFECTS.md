# D228 事件外交动作效果：建立使馆与缔结同盟

日期：2026-12-28（核心验证通过／未验收）

## 0. 目标

D217 设计文档将「事件触发的计划/宣战等深度联动」列为未做；D220–D227 已经让事件能选外交目标、改关系/信任并按同盟触发，但事件效果仍只能数值调节，不能通过既有外交系统真正建立外交关系或缔结同盟。本批先补两个低风险、走既有 `DiplomacyManager` 入口的外交动作效果，并配两个事件示例。

## 1. 事件效果新增

- `EventEffectKind.DiplomacyEmbassy = 14`：调用 `DiplomacyManager.EstablishEmbassy(actorRealm, targetRealm)`，在对方尚未建交时建立外交关系（内部按既有实现 +5 关系）。
- `EventEffectKind.DiplomacyAlliance = 15`：调用 `DiplomacyManager.ProposeAlliance(actorRealm, targetRealm, AllianceType.DefensiveAlliance)`；`ProposeAlliance` 自带关系门槛（30）与重复同盟检查，条件不满足时返回 null，不产生额外副作用。
- 两者加入世界层 `IsRealmScopedChoiceEffect`，因此 `AllTargets` 按目标政权映射为 `TargetRealm`，逐目标预览与逐目标结算也按目标政权计。

## 2. 世界层效果执行

- `ApplySingleChoiceEventEffect` 新增两个分支：仅当 `_diplomacyManager != null`、`outcome.realmId >= 0`、`targetRealmId >= 0` 且 `targetRealmId != outcome.realmId` 时调用对应外交方法；不新建外交状态，不绕过既有外交规则。

## 3. 内容

- `Events.json` 新增两个事件（共 12 个）：
  - `diplomacy.embassy_mission`（遣使通好）：`ForeignRuler`，条件 `IsRuler`、`TargetExists`、`TargetRealmHasDiplomacy` 取反、`TargetRealmAtWar` 取反；选项 `open_embassy`（互设使馆 → `DiplomacyEmbassy` + 关系/编年史）、`open_embassy_with_gift`（设馆并赠礼 → 国库 -20 + `DiplomacyEmbassy` + 关系/信任）、`send_away`（婉言送客 → 关系 -1）。
  - `diplomacy.pact_negotiation`（同盟谈判）：`ForeignRuler`，条件 `IsRuler`、`TargetExists`、`TargetRealmHasDiplomacy`、`TargetRealmAtWar` 取反、`TargetRealmRelationAtLeast=30`；选项 `sign_pact`（社交单检，成功 → `DiplomacyAlliance` + 威望 + 编年史）、`send_gift`（国库 -25 + 关系/信任）、`observe`（关系 -1）。
- 事件文本保持通用，不写皇帝/可汗等专名。

## 4. 测试与验证

- EditMode：`KnowledgeAndEventTests.DiplomaticActionEffects_ValidateOnDiplomacyEvent`（枚举值 14/15 与带该效果的 `EventDefinition` 校验）。
- 新增 `verifier/v56/DiplomaticActionEventCheck`：基于 v55 验证器，覆盖效果枚举值、带建立使馆/缔结同盟效果的事件定义校验、已有/未建交/战争条件事实、内容 JSON 与源码接线；Debug/Release `DIPLOMATIC_ACTION_EVENT_CHECK_OK assertions=252 wiring=34`。
- v33–v56 Debug/Release 全量与 A2 结果见 `verifier/runs/v56-runs.log`。

## 5. 已知边界（未做）

- `DiplomacyAlliance` 固定缔结 `DefensiveAlliance`，未按 `detail`/参数选择同盟类型或阵营；未校验事件选项可见性中的关系门槛（由 `ProposeAlliance` 自行拒绝并静默失败，事件仍消耗一次结算）。
- 未实现宣战/密谋/计划创建等其他深度联动；独立多国组织/议会模型、事件 UI、真实 Unity COMPILE_OK/EditMode/PlayMode/整世界存档/WebGL/独立复核仍未做；D215 兵种系统改进仍独立待办。
