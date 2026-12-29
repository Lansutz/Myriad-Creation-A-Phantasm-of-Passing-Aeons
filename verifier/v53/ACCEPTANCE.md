# v53 逐目标独立检定验收（D225）

## 范围

- `EventOptionDefinition.perTargetResolution` 字段；`EventDefinition.Validate` 要求逐目标选项必须声明目标策略。
- `EventDirector` 新增 `EventTargetResolutionOutcome` DTO、`EventResolutionOutcome.perTargetResolution/targetOutcomes`、`ResolvePerTarget(instanceId, choices, day)`（目标清单取待决实例 `targetCharacterIds/targetRealmIds`，空回退主目标；错误码 `instance_not_found / event_definition_missing / target_choice_count_mismatch / choice_not_resolved / option_not_found / option_not_per_target / option_mismatch`；任何校验失败保留待决实例）；顶层 `resultCode/outcome` 镜像首目标，顶层 `effects` 只收按首目标结果码匹配的全局效果（`Chronicle/ScheduleEvent/Actor/Realm`），每目标 `effects` 收对应结果码匹配的目标类效果（`Target/TargetRealm/AllTargets`）；`MatchesResultCode` 支持空/`*`/相等。
- 世界层：玩家路径对逐目标选项按 `"event."+instanceId+".t"+t` 生成每目标独立确定性检定再 `FinalizePerTargetChoiceEvent`；AI 选中逐目标选项后复用玩家逐目标路径；`ApplyPerTargetChoiceEventEffects` 先执行一次全局效果，再逐目标执行目标效果（`AllTargets` 按 `IsRealmScopedChoiceEffect` 映射为 `TargetRealm` 或 `Target`）。
- 内容：`diplomacy.regional_consultation` 的 `draft_pact` 增 `perTargetResolution: true`。
- 测试：`KnowledgeAndEventTests.PerTargetResolution_AllocatesGlobalAndTargetEffectsByResult`。
- 边界：选项概率预览仍只按主目标一组；未做多国组织事件、事件 UI 控件、真实 Unity/PlayMode/整世界存档/WebGL/独立复核；D215 兵种仍独立待办。

## 必须满足

1. 无目标策略的逐目标选项在校验阶段被拒绝；有目标策略的逐目标选项校验通过。
2. `ResolvePerTarget` 对选项错误、目标结果数量不符、未结算、目标选项不一致分别返回对应错误码，且待决队列保持不变。
3. 双目标一成一败时：两目标各自收到对应结果码的目标类效果（加通配效果），顶层只收一次全局效果（`Prestige`、`Chronicle`），顶层结果镜像首目标，历史记录一条。
4. 单目标逐目标事件正常退化结算。
5. `Events.json` 合法，含 `perTargetResolution: true` 与 `diplomacy.regional_consultation`，无皇帝/可汗硬编码。
6. 世界层与 EditMode 接线断言齐全；v53 Debug/Release `PER_TARGET_EVENT_CHECK_OK assertions=232 wiring=29`；v46–v52 仍通过；v33–v53 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v53-runs.log`。
