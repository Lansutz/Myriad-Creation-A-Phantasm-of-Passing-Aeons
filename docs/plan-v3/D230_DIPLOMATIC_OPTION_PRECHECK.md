# D230 外交动作选项的运行时门槛预检

日期：2026-12-30（核心验证通过／未验收）

## 0. 目标

D228–D229 让事件选项可以通过 `DiplomacyManager` 建立使馆、缔结/解除同盟，但选项可用性只检查发起者的人物条件；若目标政权已建交、关系不足、处于战争或已有同类型同盟，玩家仍能选中选项，随后效果静默失败并浪费一次选择。本批在选项评估阶段复用外交管理器的真实前置条件，把不可执行的外交动作选项直接禁用并给出稳定原因码（AI 的 `ChooseWeighted` 也会跳过被禁用选项）。

## 1. 共用规则与数据

- 新增 `AllianceTypeKeys`（`Simulation.State/Alliance.cs`）：`ToKey(AllianceType)` 与 `TryParse/ParseOrDefault(string)`，统一 `non_aggression / defensive / offensive / total / faction` 五种键，兼容大小写、`nonaggression`、`non-aggression`，空/未知回落防御同盟；`All = "all"` 仅作解除全部盟约专用键，不是同盟类型。世界层 `ResolveAllianceEventType` 改为委托该工具，事件效果与预检共用同一套映射。
- `DiplomacyManager.GetAllianceRelationRequirement(AllianceType)`：把原先 `ProposeAlliance` 内的私有门槛表提为公开静态方法（互不侵犯 -20、防御 30、进攻 50、全面 70、阵营 80），`ProposeAlliance` 与事件预检共用。
- `EventRealmFacts.activeAllianceTypes`（`HashSet<string>`，默认空）：Actor 与 TargetRealm 之间有效（`isActive && !IsExpired(CurrentDay)`）同盟的类型键集合；`BuildEventRealmFacts` 在既有同盟事实循环中同步填充。

## 2. 世界层预检

- `EvaluatePendingChoiceEventOptions` 在逐目标预览之后对每个选项调用 `ApplyDiplomaticActionOptionAvailability`：
  - 仅当选项效果包含 `DiplomacyEmbassy / DiplomacyAlliance / DiplomacyBreakAlliance` 时执行；按待决实例目标清单（空回退主目标）构造各自目标政权事实。
  - `EvaluateDiplomaticActionEffect` 返回首个不满足原因码：
    - 通用：`invalid_target_realm`（目标缺失/同政权）；
    - `DiplomacyEmbassy`：`already_has_diplomacy`（目标已有外交关系）；
    - `DiplomacyAlliance`：`at_war`、`relation_too_low`（低于该类型门槛）、`alliance_exists`（已有同类型有效同盟）；
    - `DiplomacyBreakAlliance`：`no_such_alliance`（指定类型无有效同盟；`detail="all"` 时任意有效同盟皆可）。
  - 非逐目标选项按主目标原因禁用；逐目标选项任一目标不满足即禁用整个选项，并在对应 `targetPreviews[t]` 上写入各自的 `isEnabled=false/disabledReason`。已被既有角色要求禁用的选项不覆盖原原因码。
- 实际结算分支 `ApplySingleChoiceEventEffect` 的行为不变（仍会静默 no-op），预检只影响选项评估/预览/AI 权重过滤。

## 3. 测试与验证

- EditMode：`KnowledgeAndEventTests.AllianceTypeKeys_ParseFormatAndRealmFactsDefaults`（五种键映射、大小写/连字符/未知回落、`all` 非类型键、`EventRealmFacts.activeAllianceTypes` 默认值与集合）。
- 新增 `verifier/v58/AlliancePrecheckEventCheck`：基于 v57 验证器并编译 `Alliance.cs`/`AllianceType.cs`，覆盖 `AllianceTypeKeys` 与 `EventRealmFacts.activeAllianceTypes` 运行时行为，以及 `AllianceTypeKeys` 工具/关系门槛共用/世界层预检原因码/政权事实集合/EditMode 源码接线；Debug/Release `ALLIANCE_PRECHECK_EVENT_CHECK_OK assertions=265 wiring=39`。
- v33–v58 Debug/Release 全量与 A2 结果见 `verifier/runs/v58-runs.log`。

## 4. 已知边界（未做）

- 预检按选项内全部外交动作效果统一判断，未按 `resultCode` 区分「仅成功分支才执行的外交效果」；当前内容中每个选项至多一个外交动作效果，不受影响。
- 非逐目标多目标任务的外交动作选项只检查主目标；`diplomacy.faction_summit` 等仍按单目标事件设计。
- 宣战/计划联动、独立多国组织/议会模型、事件 UI、真实 Unity COMPILE_OK/EditMode/PlayMode/整世界存档/WebGL/独立复核仍未做；D215 兵种系统改进仍独立待办。
