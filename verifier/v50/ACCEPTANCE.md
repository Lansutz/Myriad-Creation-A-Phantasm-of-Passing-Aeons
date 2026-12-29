# v50 多目标事件验收（D222）

## 范围

- `EventDefinition.maxTargets`（默认 1；允许 0..8，0 兼容旧内容单目标；`Validate` 拒绝负数与 >8）。
- `GameWorld.ChoiceEvents.CollectChoiceEventTargets`：按既有目标策略枚举合法候选，确定性排序、按人物 id 去重；外邦/邻国/敌国共用 `CollectForeignRulers`，`PickForeignRuler` 兼容保留。
- `PickChoiceEventTargets`：按 `min(maxTargets,8)` 用当日确定性 RNG 无放回 Fisher-Yates 抽样；`PickChoiceEventTarget` 单目标包装保留。
- `PendingChoiceEvent/EventResolutionOutcome/ChoiceEventInboxItem` 增 `targetCharacterIds/targetRealmIds`（首项镜像主目标）；`EventDirector.TryEnqueueMulti` 截断/去重/跳过死亡/目标政权 id 取对应下标或回退人物政权/主目标镜像；`TryEnqueue` 原签名包装；`Capture/Restore` 经 `ClonePending` 保留清单。
- `EventEffectSubject.AllTargets=4`：`GameWorld.ChoiceEvents.ApplyChoiceEventEffects` 人物类效果按去重目标人物逐个执行、政权类效果按去重目标政权逐个执行，`Chronicle/ScheduleEvent` 只执行一次；旧主体语义不变。
- 内容：新增 `diplomacy.regional_consultation`（`NeighborRuler`、`maxTargets=3`；共同立约单检/逐一遣使/以利相诱；`AllTargets` 关系/信任效果），`Events.json` 共 9 个事件；旧事件缺省 `maxTargets` 按 1 兼容。
- 测试：`KnowledgeAndEventTests` 增 `MultiTargetEvent_ClampsDeduplicatesAndPersistsTargets`；无新增脚本/资产，A2 GUID 数不变。
- 边界：条件/权重仍只读主目标（多目标条件/多人分别检定未做）；多目标延迟事件只继承主目标；多国组织事件、UI 控件绘制未做；真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## 必须满足

1. `maxTargets` 为 9 或 -1 时校验失败，0 时校验通过且按单目标生效。
2. `TryEnqueueMulti` 按上限截断、去重、跳过死亡目标（`targetPolicy != None`），目标政权清单与目标人物下标对应，首项镜像主字段。
3. 多目标清单随 `Capture/Restore` 与 `Resolve` 结果保留；单目标入口填 1 项、无目标事件为空清单。
4. `EventEffectSubject.AllTargets` 枚举值为 4；世界层逐目标执行且 `Chronicle/ScheduleEvent` 去重一次执行。
5. 内容 JSON 合法、含 `diplomacy.regional_consultation`、`maxTargets:3`、`subject:4`；无皇帝/可汗硬编码。
6. 接线断言覆盖 v50 验证器全部 20 条 wiring。
7. v50 Debug/Release `MULTI_TARGET_EVENT_CHECK_OK assertions=157 wiring=20`；v46–v49 仍通过；v33–v50 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v50-runs.log`。
