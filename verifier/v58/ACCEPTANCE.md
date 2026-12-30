# v58 外交动作选项预检验收（D230）

## 范围

- `AllianceTypeKeys`（`ToKey/TryParse/ParseOrDefault`，五种类型键，`All="all"` 非类型键）；`DiplomacyManager.GetAllianceRelationRequirement` 提取共用；`EventRealmFacts.activeAllianceTypes` 与 `BuildEventRealmFacts` 填充。
- 世界层 `EvaluatePendingChoiceEventOptions` 调用 `ApplyDiplomaticActionOptionAvailability`，针对使馆/同盟/解除同盟效果按目标政权事实预检，原因码 `invalid_target_realm / already_has_diplomacy / at_war / relation_too_low / alliance_exists / no_such_alliance`；逐目标选项任一目标不满足即禁用整项并标注对应 `targetPreviews[t]`；既有角色要求原因不被覆盖。
- 测试：`KnowledgeAndEventTests.AllianceTypeKeys_ParseFormatAndRealmFactsDefaults`。
- 边界：未按 `resultCode` 区分成功分支外交效果；非逐目标多目标只查主目标；未做宣战/计划联动、多国组织/议会模型、事件 UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核；D215 兵种仍独立待办。

## 必须满足

1. 五种同盟类型键与反向解析稳定，`" FACTION "`、`"non-aggression"`、未知值、空串解析符合约定，`"all"` 不作为同盟类型解析。
2. `EventRealmFacts.activeAllianceTypes` 默认空集合，可添加并查询类型键。
3. 世界层预检接线断言覆盖全部原因码、`AllianceTypeKeys`、`GetAllianceRelationRequirement`、`activeAllianceTypes`、逐目标预览标注；EditMode 覆盖断言齐全。
4. v58 Debug/Release `ALLIANCE_PRECHECK_EVENT_CHECK_OK assertions=265 wiring=39`；v46–v57 仍通过；v33–v58 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v58-runs.log`。
