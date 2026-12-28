# D219 事件链、记忆旗标与待决收件箱视图

> 状态：核心与无 Unity 验证通过；真实 Unity 编译/EditMode/PlayMode/UI 渲染未做（D213）。  
> 续接：`D217_KNOWLEDGE_AND_EVENTS_DESIGN.md`（知识四层与事件/选项框架）、D216b `TabletopChoice` 选项层。

## 1. 为什么加这两件事

D218 已解决“事件从哪里来、怎么选、怎么结算、怎么入档”，但事件链与 UI 消费仍有两个缺口：

1. **没有事件记忆与延迟后续**：一次事件的结果无法影响后续事件，也无法安排“若干天后才发生”的余波；只能靠冷却和随机候选，无法表达真正的因果链。
2. **没有给 UI/编年史的待决收件箱视图**：`EventDirector` 只暴露运行态对象，UI 需要自己拼标题、正文、选项评估与历史，容易和结算规则分叉。

本批不把事件变成脚本引擎，也不做“必须走事件才能操作”的系统：只补**可审计、可持久化、数据驱动**的两层能力。

## 2. 事件记忆旗标（Memory Flags）

### 2.1 作用域与语义

- 记忆旗标是**事件层的事实标记**，不是人物属性，不写进 `CharacterData`，避免人物存档膨胀与“每个事件一个 bool 字段”。
- 键：`(realmId, characterId, flag)`；`characterId < 0` 表示政权级旗标。
- 角色级旗标回答“此人经历过什么”（如 `petition_settled`）；政权级旗标回答“此政权发生过什么”（如某次全国性灾荒后进入赈济链）。
- 旗标本身无好感/属性效果；它只供 `EventConditionKind.MemoryFlagPresent / MemoryFlagAbsent` 读取，实际世界后果仍由事件选项效果显式声明。

### 2.2 写入方式

- 只通过事件效果 `EventEffectKind.SetMemoryFlag = 10` 写入：
  - `detail` = 旗标名（`EventDefinition.Validate` 强制非空）；
  - `subject` = `Actor` / `Target` / `Realm`，决定写入角色还是政权作用域；目标为 null 时安全忽略。
- 不提供任意脚本或按事件 id 写死的分支；所有旗标来自内容 JSON。
- 世界层在构造 `EventActorFacts` / `EventRealmFacts` 时调用 `EventDirector.GetMemoryFlags(realmId, characterId)` 填充 `memoryFlags`；条件评估器按 `subject` 判断 `Actor` / `Target` / `Realm` 的旗标。
- `Clear()` 会清空全部旗标；`Capture/Restore` 将旗标写入 `EventSystemSaveData.memoryFlags`，旧档无此段按空表处理。

### 2.3 边界

- 不实现旗标自动过期；需要“一次性”时使用 `oncePerRealm` / `oncePerCharacter` 或事件链定义上的 `scheduledOnly`。
- 旗标数量随内容增长；当前 HashSet 足够，未做旧旗标回收（若后续内容达到数百旗标，再增加按事件命名空间清理，不改变 API）。

## 3. 延迟后续事件（Event Chains）

### 3.1 数据与规则

- `EventDefinition.scheduledOnly`：为 true 时**不进入每日随机候选池**，只能由其它事件的 `ScheduleEvent` 效果安排入队，避免后续事件在主循环中“凭空 spontaneous 触发”。
- `EventEffectKind.ScheduleEvent = 11`：
  - `detail` = 后续事件 id（校验非空，且 `EventCatalog` 加载完 Base+Mods 后跨定义校验 id 存在，缺失只告警）；
  - `amount` = 延迟天数（`>= 0`，校验强制）。
- `EventDirector.Scheduled` / `ScheduledCount` / `Schedule` / `CollectDueScheduled` / `Reschedule`：
  - `Schedule` 按 `(eventId, realmId, actorCharacterId)` 去重，上限 `MaxScheduled = 64`；
  - `CollectDueScheduled(day)` 取出 `dueDay <= day` 的安排并移出；
  - 世界层用**到期当日**重新构造的事实调用 `TryEnqueue`，仍要满足事件条件、冷却、一次标记与目标存活；
  - 若待决队列满，世界层调用 `Reschedule(item, day + 1)` 顺延，**不因容量静默丢失**；若因条件不满足（如目标已死、记忆旗标缺失）则按规则丢弃，不做无限重试。
- 存档：`EventSystemSaveData.scheduled` 保存 `eventId/realmId/actorCharacterId/targetCharacterId/dueDay/priority`；恢复时过滤非法项；实例号继续递增。

### 3.2 当前种子链

`StreamingAssets/Base/Events/Events.json` 在原有 4 个种子事件上增加两条 `scheduledOnly` 后续事件，演示“成功余波”与“失败余波”两条分支：

| 触发源结果 | 记忆旗标 | 延迟后续事件 | 后续选项取舍 |
|---|---|---|---|
| `court.petition` 亲自听讼 `success` / `triumph` | `petition_settled` | 45 日后 `court.petition_aftermath`（陈情余波） | 嘉许受命者（威望/好感+、压力+）、复核文书（压力+、好感+、稳定+）、不再过问（压力-、好感/威望-） |
| `court.petition` 亲自听讼 `failure` | `petition_failed` | 20 日后 `court.petition_rupture`（旧讼再起） | 重新审理（社会单检：挽回信誉/再失手）、压制议论（省压力但恶名+/稳定-）、归咎经办（省压力但好感-/恶名+） |

两条后续均 `oncePerRealm = true`，避免同一政权反复弹同一余波。所有选项仍走 D216b 选项层；后续事件不新增核心操作类型。

## 4. 待决收件箱视图与查询 API

`ChoiceEventInboxItem`（`Simulation.Events`）是只读 UI 视图模型：

- 实例元数据：`instanceId/eventId/category/title/body/realmId/actorCharacterId/targetCharacterId/createdDay/expiresDay/priority`；
- `options`：`List<TabletopChoiceEvaluation>`，直接来自 `EvaluatePendingChoiceEventOptions`，与玩家实际结算共用 `TabletopChoiceEngine`，保证 UI 看到的可用性/禁用原因/概率预览与结算一致。

`GameWorld.ChoiceEvents` 暴露：

- `GetPendingChoiceEventInbox(realmId = -1)`：按政权过滤（`<0` 为全部），按优先级降序、创建日升序、实例号稳定排序；
- `GetRecentChoiceEventHistory(realmId = -1, max = 20)`：历史倒序读取，用于编年史/复盘；
- `GetScheduledChoiceEvents(realmId = -1)`：未到期后续事件只读查询，用于 UI 展示“正在酝酿”的事件链。

收件箱仍是“等待玩家处理”的队列：不自动推进时间、不强制暂停；玩家未处理时事件过期只移除待决项，不产生默认结算。

## 5. 代码落点与验证

- 修改：`EventDefinition.cs`（枚举/`scheduledOnly`/效果校验）、`EventDirector.cs`（`EventActorFacts.memoryFlags`、`EventRealmFacts.memoryFlags`、`ScheduledChoiceEvent`、记忆与安排 API、存档段、`ChoiceEventInboxItem`）、`EventCatalog.cs`（跨定义后续事件引用校验）、`GameWorld.ChoiceEvents.cs`（到期后续入队、队列满顺延、记忆效果、收件箱/历史/安排查询）、`Events.json`（两条后续事件与陈情效果）、`KnowledgeAndEventTests.cs`（记忆/安排/恢复用例）。
- 验证：`verifier/v47`（`EventChainInboxCheck`）Debug/Release；全量 v33–v47 与 A2 回归；见 `verifier/v47/ACCEPTANCE.md` 与 `verifier/runs/v47-runs.log`。

## 6. 仍未做

- 事件 UI 面板的实际控件绘制与本地化文本；当前仅提供视图模型和世界 API。
- 跨政权/外交目标事件（`EventTargetPolicy` 仍限定同政权目标）；多目标事件、事件链并行分支合并、事件触发计划/战争/改革等深度联动。
- 记忆旗标的过期/清理；事件链失败重试人工干预；Unity 真实编译/EditMode/PlayMode/整世界存档/WebGL/独立复核（D213）。
- D215 兵种系统仍为独立待办，不与事件批次混做。