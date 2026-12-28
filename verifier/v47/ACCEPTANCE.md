# v47 事件链、记忆旗标与待决收件箱验收（D219）

## 范围

- **记忆旗标**：`EventConditionKind.MemoryFlagPresent / MemoryFlagAbsent`；`EventEffectKind.SetMemoryFlag`（`detail` 必填）；`EventActorFacts.memoryFlags` 与 `EventRealmFacts.memoryFlags`；`EventDirector.SetMemoryFlag / HasMemoryFlag / GetMemoryFlags`，键按 `realmId|characterId|flag` 隔离（`characterId < 0` 为政权级）；`EventSystemSaveData.memoryFlags` 捕获/恢复。
- **延迟后续事件**：`EventDefinition.scheduledOnly`（不进入每日随机候选池）；`EventEffectKind.ScheduleEvent`（`detail` = 后续事件 id，`amount` = 延迟天数 ≥0，校验强制）；`ScheduledChoiceEvent` 与 `EventDirector.Schedule / CollectDueScheduled / Reschedule / Scheduled / ScheduledCount / MaxScheduled=64`；`EventCatalog.ValidateReferences` 校验后续事件引用存在（缺失只告警）。
- **世界接线**：`GameWorld.ChoiceEvents` 每日先取出到期后续事件，按到期日事实重建并 `TryEnqueue`；队列满时 `Reschedule(day+1)` 顺延不丢失；条件不满足（目标死亡/旗标缺失）按规则丢弃；候选事件跳过 `scheduledOnly`；`ApplyChoiceEventEffects` 支持 `SetMemoryFlag`（Actor/Target/Realm）与 `ScheduleEvent`（按后续定义目标策略继承目标）。
- **收件箱视图**：`ChoiceEventInboxItem`（实例元数据 + `List<TabletopChoiceEvaluation>`）；`GameWorld.GetPendingChoiceEventInbox(realmId=-1)`（优先级降序/创建日/实例号稳定排序）、`GetRecentChoiceEventHistory(realmId,max)`、`GetScheduledChoiceEvents(realmId)`。
- **内容**：`court.petition` 亲自听讼成功/全胜写入 `petition_settled` 并 45 日后安排 `court.petition_aftermath`；失败写入 `petition_failed` 并 20 日后安排 `court.petition_rupture`；两条后续事件 `scheduledOnly=true`、`oncePerRealm=true`，共 6 个种子事件。
- **测试**：`KnowledgeAndEventTests` 增 `EventMemoryAndScheduledChain_AreScopedAndPersisted`；无新增脚本 `.meta`。
- **边界**：真实 UI 控件绘制、跨政权/外交目标事件、多目标/并行链合并、旗标过期清理、Unity 真实编译/EditMode/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## 必须满足

1. 记忆旗标按政权和角色隔离，非法写入（负政权/空旗标）被拒绝；角色级与政权级旗标均可通过条件 `MemoryFlagPresent/Absent` 按 `Actor/Target/Realm` 作用域判断。
2. `SetMemoryFlag` 缺 detail、`ScheduleEvent` 缺 detail 或负延迟时 `EventDefinition.Validate` 失败；`scheduledOnly` 序列化默认 false。
3. `Schedule` 按 `(eventId, realmId, actorCharacterId)` 去重，受 `MaxScheduled` 约束；`CollectDueScheduled(day)` 只取出 `dueDay <= day` 且只取一次；`Reschedule` 可顺延且不重复。
4. `EventDirector` 存档捕获/恢复包含 `scheduled` 与 `memoryFlags`，恢复后待决/历史不受影响；旧档缺少段时安全为空。
5. 世界层候选循环跳过 `scheduledOnly`；到期后续事件经 `TryEnqueue` 仍受条件/冷却/一次标记约束；队列满时顺延不丢失；内容中的两条后续事件均存在且引用有效。
6. 收件箱视图的选项评估来自同一 `EvaluatePendingChoiceEventOptions`，排序稳定；历史倒序过滤；安排查询只读。
7. 内容 JSON 合法、6 个事件、两条后续事件 `scheduledOnly=true`、无皇帝/可汗硬编码；`SetMemoryFlag/ScheduleEvent` 数字枚举与效果码匹配。
8. v47 Debug/Release `EVENT_CHAIN_INBOX_CHECK_OK assertions=104 wiring=11`；v33–v46 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v47-runs.log`。