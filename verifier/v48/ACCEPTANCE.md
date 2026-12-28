# v48 跨政权/外交事件验收（D220）

## 范围

- `EventTargetPolicy.ForeignRuler=7`：世界层从非本国、君主存活的他国政权中按 id 排序后用当日确定性 RNG 选择一名他国执政者；无他国时权重为 0。
- `EventConditionSubject.TargetRealm=3`：`RealmTreasuryAtLeast` 与 `MemoryFlagPresent/Absent` 按目标政权事实判断；`Actor/Target/Realm` 旧语义不变；缺目标政权事实时 TargetRealm 条件为假。
- `EventEffectSubject.TargetRealm=3`：`RealmTreasury/RealmStability` 作用于目标政权；`SetMemoryFlag` 写入目标政权级旗标；`RealmKnowledge` 将发起者记入目标政权（viaTitle 空）；默认 `Realm` 仍作用于发起者政权。
- `PendingChoiceEvent.targetRealmId`、`ScheduledChoiceEvent.targetRealmId`、`EventResolutionOutcome.targetRealmId`：入队推导、结算透传、延迟安排/顺延保留、捕获/恢复往返；旧档缺省 -1 由世界层回退解析。
- `GameWorld.ChoiceEvents`：`ForeignRuler` 目标选取、目标政权事实构建、`EvaluateWeight/TryEnqueue` 传入目标政权事实、`ApplyChoiceEventEffects` 按 `TargetRealm` 选择目标政权、`ScheduleEvent` 透传目标政权 id、到期后续按 `targetRealmId` 重建目标政权。
- 内容：新增 `diplomacy.envoy_visit`（外邦使者来访），`targetPolicy=7`，含单检/拼点/确定性/目标政权国库效果/跨政权知识效果；`Events.json` 共 7 个事件。
- 测试：`KnowledgeAndEventTests` 增 `ForeignRealmTargets_UseTargetRealmFacts`；无新增脚本 `.meta`。
- 边界：未做外交关系/邻接筛选、多目标同时结算、多国组织事件、UI 控件绘制；真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## 必须满足

1. `TargetRealm` 条件读取目标政权国库/记忆旗标；`Realm` 条件仍读发起者政权；缺目标政权事实时 `TargetRealm` 条件为假。
2. `ForeignRuler` 目标事件配目标政权事实可评估、可入队；`PendingChoiceEvent.targetRealmId` 等于目标人物所属政权 id；结算 `EventResolutionOutcome.targetRealmId` 保留。
3. 延迟安排、顺延、捕获/恢复均保留 `targetRealmId`。
4. 效果主体枚举包含 `TargetRealm`；`EventDefinition` 校验通过并可由世界层处理。
5. 内容 JSON 合法、包含 `diplomacy.envoy_visit`、`targetPolicy:7`、`subject:3`；无皇帝/可汗硬编码。
6. 接线断言：世界层含 `EventTargetPolicy.ForeignRuler`、`ResolveTargetRealm`、`BuildEventRealmFacts(targetRealm)`、`outcome.targetRealmId`、`EventEffectSubject.TargetRealm`、`targetRealmFacts`；事件定义/运行态含 `ForeignRuler/TargetRealm/targetRealmId`。
7. v48 Debug/Release `FOREIGN_REALM_EVENT_CHECK_OK assertions=123 wiring=13`；v33–v47 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v48-runs.log`。