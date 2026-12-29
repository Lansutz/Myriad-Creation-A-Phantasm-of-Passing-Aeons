# D225 选项逐目标独立检定（per-target resolution）

日期：2026-12-28（核心验证通过／未验收）

## 0. 目标

D222–D224 让多目标事件能一次选多名目标、`AllTargets` 逐目标执行效果、延迟链保留目标清单并支持限时旗标，但一次选项结算仍只有一个总结果：所有目标共用同一次检定，成功则全体生效。本批把「每个目标各自面对同一选项、各自掷点、各自进入结果分支」补成事件选项层的原生能力，供区域磋商、外交照会、多国条约等场景使用。

## 1. 定义与校验

- `EventOptionDefinition.perTargetResolution`（默认 false）。
- `EventDefinition.Validate` 增约束：`perTargetResolution=true` 且 `targetPolicy == EventTargetPolicy.None` 时报错「perTargetResolution requires a target policy」。

## 2. 事件导演层：`ResolvePerTarget`

- 新增 `[Serializable] EventTargetResolutionOutcome`：`targetCharacterId/targetRealmId/resultCode/outcome/effects`。
- `EventResolutionOutcome` 增 `perTargetResolution` 与 `List<EventTargetResolutionOutcome> targetOutcomes`。
- `EventDirector.ResolvePerTarget(instanceId, choices, day)`：
  - 目标清单取待决实例的 `targetCharacterIds/targetRealmIds`（空则回退主目标单元素）。
  - 依次校验：实例存在、事件定义存在、`choices.Count == 目标数`、每项 `isResolved`、选项存在、选项 `perTargetResolution=true`、所有目标选项 id 一致，对应错误码 `instance_not_found / event_definition_missing / target_choice_count_mismatch / choice_not_resolved / option_not_found / option_not_per_target / option_mismatch`；任一失败不移出待决队列、不写冷却/历史。
  - 成功时移出待决实例、按既有规则写冷却、一次标记与历史；顶层 `resultCode/outcome` 镜像首个目标；顶层 `effects` 只收集与首目标 `resultCode` 匹配的全局效果（`Chronicle`、`ScheduleEvent`、主体为 `Actor/Realm` 的效果），每目标 `effects` 收集该目标结果码匹配的目标类效果（`Target/TargetRealm/AllTargets`）；结果码匹配规则为空/`*`/完全相等（`MatchesResultCode`）。
- 既有单结果 `Resolve` 路径不变。

## 3. 世界层

- `GameWorld.ResolvePendingChoiceEvent`：若所选选项 `perTargetResolution=true`，按 `pending.targetCharacterIds`（空则主目标）逐目标调用 `PlanCheckSystem.ResolveChoice(actorId, targetCharacters[t], options, optionId, "event." + instanceId + ".t" + t, choiceIndex)` 生成独立确定性掷点，再走 `FinalizePerTargetChoiceEvent`；否则走旧 `FinalizeChoiceEvent`。
- `ResolvePendingChoiceEventByAi`：`ResolveChoiceByAi` 选中逐目标选项时递归复用玩家逐目标确定性路径（同一 day/choiceIndex 可复现），否则旧单结果路径。
- `ApplyPerTargetChoiceEventEffects`：先按主目标执行一次顶层全局效果；再逐目标执行各自 `targetOutcomes[t].effects`，`AllTargets` 按 `IsRealmScopedChoiceEffect` 映射为 `TargetRealm` 或 `Target`，统一走 `ApplySingleChoiceEventEffect`（沿用既有 `appliedCharacters/appliedRealms` 去重与各效果分支）。

## 4. 内容

- `Events.json`：`diplomacy.regional_consultation` 的 `draft_pact`（共同立约）选项增 `"perTargetResolution": true`，让每个邻国各自掷点、各自按成功/部分成功/失败分支改关系与信任；`individual_messages`、`offer_concessions` 保持普通选项。

## 5. 验证与测试

- EditMode：`KnowledgeAndEventTests.PerTargetResolution_AllocatesGlobalAndTargetEffectsByResult`（选项校验、数量不匹配保留待决、全局/目标效果按目标结果分配、通配结果码、首目标镜像）。
- 新增 `verifier/v53/PerTargetEventCheck`：覆盖定义校验、`ResolvePerTarget` 各类拒绝码与待决保留、双目标一成一败的全局/目标效果分流、单目标退化、内容 JSON 与源码接线；Debug/Release `PER_TARGET_EVENT_CHECK_OK assertions=232 wiring=29`。
- v46–v52 事件链验证器仍通过；v33–v53 Debug/Release 回归与 A2 结果记录在 `verifier/runs/v53-runs.log`。

## 6. 已知边界（未做）

- `EvaluatePendingChoiceEventOptions` 的预览仍只按主目标展示一组概率，未逐目标列出独立概率。
- AI 的逐目标选项以主目标预览先选选项，再逐目标结算；`PlanChecks.LastChoice` 记录最后一个目标的结果。
- 顶层 `effects` 仅按首目标结果收集全局效果（若首目标失败，全局成功类效果不会触发；这是当前取舍，未提供独立全局分支）。
- 多国组织事件、事件 UI 控件绘制、真实 Unity COMPILE_OK/EditMode/PlayMode/整世界存档/WebGL/独立复核仍未做；D215 兵种系统改进仍独立待办。
