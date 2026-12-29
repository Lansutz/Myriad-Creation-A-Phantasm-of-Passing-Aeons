# v54 逐目标选项预览验收（D226）

## 范围

- `TabletopChoiceTargetEvaluation`（目标人物/目标政权/可见性/禁用原因/AI 权重/预览）与 `TabletopChoiceEvaluation.perTargetResolution/targetPreviews`。
- `PlanCheckSystem.EvaluateChoiceForTargets(actorId, targetIds, targetRealmIds, options, optionId)`：逐目标调用 `EvaluateChoices` 并复制同一选项评估；目标政权同下标配对；空列表返回空；未知选项标记 `option_not_found`。
- `GameWorld.EvaluatePendingChoiceEventOptions`：逐目标选项按 `optionId` 对齐写入 `perTargetResolution` 与 `targetPreviews`，目标清单取待决实例（空回退主目标），非逐目标选项保持新增字段默认值；收件箱 `ChoiceEventInboxItem.options` 自动携带逐目标预览。
- 测试：`KnowledgeAndEventTests.PerTargetPreview_EvaluatesEachTargetIndependently`。
- 边界：逐目标 AI 选择仍按主目标预览选选项；未做多国组织事件、事件 UI 控件、真实 Unity/PlayMode/整世界存档/WebGL/独立复核；D215 兵种仍独立待办。

## 必须满足

1. `EvaluateChoiceForTargets` 为每个目标生成一项，保留目标人物 id 与同下标目标政权 id。
2. 同一发起者对弱目标与强目标的同一拼点选项预览胜率不同，且目标检定画像修正值不同；各目标均保留 AI 权重。
3. 未知选项返回 `isVisible=false/isEnabled=false/disabledReason="option_not_found"`；空目标列表返回空列表。
4. `TabletopChoiceEvaluation` 新建时 `perTargetResolution=false` 且 `targetPreviews` 为空。
5. 世界层逐目标预览接线、收件箱携带、EditMode 覆盖均有源码断言；v54 Debug/Release `PER_TARGET_PREVIEW_CHECK_OK assertions=57 wiring=8`；v45 仍 `47/4`；v33–v54 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v54-runs.log`。
