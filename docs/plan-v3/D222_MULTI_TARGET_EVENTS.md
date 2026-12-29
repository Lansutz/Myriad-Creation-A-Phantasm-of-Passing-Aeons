# D222 事件多目标参与者与 AllTargets 逐目标结算

> 状态：核心与无 Unity 验证通过；真实 Unity/PlayMode/UI 未做（D213）。  
> 续接：`D221_DIPLOMATIC_EVENT_LINKAGE.md`。

## 1. 问题

D220/D221 的事件只有单一目标（一个人物/一个政权），「多目标同时结算」一直列为未做项。多国磋商、向多名邻国执政者同时致意、同时影响多位朝臣的事件无法表达，效果里的 `Target`/`TargetRealm` 也只能作用于单个目标。

## 2. 设计

### 2.1 事件定义 `maxTargets`

- `EventDefinition.maxTargets`（默认 1；允许 0..8，0 视作旧内容缺省按 1 处理；`Validate` 拒绝负数与 >8）。
- 目标策略沿用既有 `EventTargetPolicy`：`AnyAdult/Courtier/OfficeHolder/AdminDivisionHolder/Acquainted` 以及 `ForeignRuler/NeighborRuler/HostileRuler` 都可按候选池选取多个目标；`Spouse` 最多 1 个；`None` 0 个。
- 事件权重与条件仍针对**主目标**（首个目标）评估；目标不足 `maxTargets` 时按实际可用数量入队（至少 1 个，`targetPolicy != None` 时）。

### 2.2 多目标候选枚举与抽样

- `GameWorld.ChoiceEvents.CollectChoiceEventTargets`：按策略枚举全部合法候选，确定性排序并按人物 id 去重；外邦/邻国/敌国通过 `CollectForeignRulers` 收集存活他国君主。
- `PickChoiceEventTargets(realm, ruler, policy, maxTargets, rng)`：复制候选列表，必要时用当日确定性 RNG 做 Fisher-Yates 无放回打乱，取前 `min(maxTargets, 候选数)` 个；无 RNG 时保持排序取前 N。
- 单目标旧入口 `PickChoiceEventTarget` 保留，内部调用 `PickChoiceEventTargets(..., 1, rng)`；`PickForeignRuler` 兼容保留。

### 2.3 运行态与持久化

- `PendingChoiceEvent` 增 `List<int> targetCharacterIds`、`List<int> targetRealmIds`；首项与旧的 `targetCharacterId`/`targetRealmId` 主目标字段一致，旧字段继续兼容。
- `EventDirector.TryEnqueue` 保留原签名（内部包装 `TryEnqueueMulti`），新增 `TryEnqueueMulti(definition, realmId, actor, IList<EventActorFacts> targets, realm, day, IList<EventRealmFacts> targetRealms)`：
  - 按 `min(maxTargets, 8)` 截断、跳过空/死亡（`targetPolicy != None`）、按人物 id 去重；
  - 目标政权 id 优先取对应下标 `targetRealms[i].realmId`，缺失时回退人物 `realmId`/发起者政权；
  - 条件/权重仍只读主目标与首个目标政权事实；`targetPolicy == None` 且未传目标政权事实时回退发起者政权事实；
  - `Clear/Capture/Restore` 通过 `ClonePending` 复制两个清单，旧档缺清单字段时为空列表、主字段仍可用。
- `EventResolutionOutcome` 增同名两个清单，`Resolve` 从待决实例透传；`ChoiceEventInboxItem` 同步暴露清单供只读收件箱展示。
- 延迟安排 `ScheduledChoiceEvent` 仍只携带主目标（边界：多目标事件的后续链先继承主目标，多目标链式传播留后续）。

### 2.4 效果主体 `AllTargets`

- `EventEffectSubject.AllTargets = 4`：对本次事件全部目标逐一生效。
- 世界层 `ApplyChoiceEventEffects` 按效果种类分流：
  - 人物类效果（`Notoriety/Stress/Prestige/Gold/OpinionActorToTarget/Acquaintance/SetMemoryFlag`）遍历去重后的目标人物逐个执行；
  - 政权类效果（`RealmKnowledge/RealmTreasury/RealmStability/DiplomacyRelation/DiplomacyTrust`）遍历去重后的目标政权逐个执行（`DiplomacyRelation/Trust` 作用于发起者政权到每个目标政权）；
  - `Chronicle`、`ScheduleEvent` 只执行一次，避免多目标重复记账/重复安排。
- 原有 `Actor/Target/Realm/TargetRealm` 语义不变；旧事件无需修改。

## 3. 内容

新增 `diplomacy.regional_consultation`（区域磋商）：

- `targetPolicy=8`（`NeighborRuler`）、`maxTargets=3`、`weight=4`、`cooldownDays=400`、`expiresInDays=50`、`priority=5`；
- 条件：`IsRuler(Actor)`、`TargetExists(Target)`、`TargetRealmIsNeighbor(TargetRealm)`；
- 选项：
  - `draft_pact` 共同立约：社会环境单检难度 28；成功威望+2、`AllTargets` 关系+5/信任+4、编年史；部分成功 `AllTargets` 关系+2/信任+1；失败压力+2、`AllTargets` 关系-2；
  - `individual_messages` 逐一遣使：确定性；压力+1、`AllTargets` 关系+2/信任+1；
  - `offer_concessions` 以利相诱：确定性；发起者国库-30、`AllTargets` 关系+4/信任+2。
- `Events.json` 共 9 个事件（原有 8 个事件未写 `maxTargets`，按 `maxTargets=1` 兼容）。

## 4. 验证与边界

- `verifier/v50`（`MultiTargetEventCheck`）覆盖：`maxTargets` 校验（负数/>8/缺省/0 兼容）、`AllTargets` 枚举值、`TryEnqueueMulti` 截断/去重/跳过死亡/目标政权下标对应/主目标镜像、捕获恢复保留清单、结算结果透传、单目标入口与无目标入口清单、内容与 20 条源码接线断言。
- 边界：条件/权重仍只读主目标（多目标条件/多人分别检定未做）；多目标延迟事件只继承主目标；UI 仍只读视图，未绘制多目标控件；多国组织事件、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种系统仍独立待办。
