# D220 跨政权/外交事件目标与目标政权事实

> 状态：核心与无 Unity 验证通过；真实 Unity/PlayMode/UI 未做（D213）。  
> 续接：`D217_KNOWLEDGE_AND_EVENTS_DESIGN.md`、`D219_EVENT_CHAINS_AND_INBOX.md`。

## 1. 问题

D218/D219 的事件目标策略只覆盖同政权人物（配偶、认识的人、宫廷侍从、官职持有者、行政区划持有者、任意成年），且条件/效果只有一套 `EventRealmFacts`（发起者政权）。这使外交类事件无法：

- 以**他国执政者**为目标（例如外邦使者来访）；
- 读取**目标所属政权**的国库、稳定度、记忆旗标；
- 让效果只作用于目标政权（赠送礼物增加对方国库、对对方政权写入记忆旗标），而不误改发起者政权。

## 2. 设计

### 2.1 目标策略 `ForeignRuler = 7`

- 世界层 `PickChoiceEventTarget` 从 `realms` 中筛选「非本国 + 君主存活」的政权 id，按 id 排序后用该政权当日确定性 RNG 抽取一位他国执政者。
- 不依赖地理相邻（当前地图知识/外交关系尚未统一成邻接查询）；任何存活他国执政者都是合法目标，后续可替换成邻国/已知国家筛选，不改变事件定义。
- 目标人物事实按**目标自己的政权**构造（`isRuler`、官职/区划键、个人认识、记忆旗标都读取目标政权上下文）。
- 目标不存在（无他国）时该事件权重为 0，不会空转。

### 2.2 条件/效果主体扩展

- `EventConditionSubject.TargetRealm = 3`：`RealmTreasuryAtLeast` 与 `MemoryFlagPresent/Absent`（`subject=Realm` 或 `TargetRealm`）选择目标政权事实；`Actor/Target/Realm` 语义保持原样，不污染发起者政权判断。
- `EventEffectSubject.TargetRealm = 3`：
  - `RealmTreasury` / `RealmStability`：作用于 `outcome.targetRealmId`；
  - `SetMemoryFlag`：写入目标政权级旗标（`realmId=targetRealmId, characterId=-1`）；
  - `RealmKnowledge`：默认仍把目标人物记入发起者政权；`subject=TargetRealm` 时改为把发起者记入目标政权（`viaTitle` 仍为空，区别于头衔挂接）；
  - `Chronicle` 仍以发起者政权为记录归属。
- `Realm` / `Target` / `Actor` 旧值不变，旧事件与旧档无需修改。

### 2.3 目标政权归属的持久化

- `PendingChoiceEvent.targetRealmId`、`ScheduledChoiceEvent.targetRealmId`、`EventResolutionOutcome.targetRealmId`：
  - 入队时由目标人物事实的 `realmId` 推导（无目标/同政权为 -1 或同值）；
  - `Resolve` 透传到结果；`ScheduleEvent` 把目标政权 id 一并写入延迟安排；`Reschedule` 保留；
  - 捕获/恢复随事件存档往返；旧档缺字段默认 -1，世界层回退按目标人物当前 `realmId` 解析。
- 到期延迟事件重建事实时，按 `targetRealmId` 找目标政权；找不到则回退目标人物所在政权/发起者政权，避免旧档断链。

### 2.4 世界层调用链

- `EvaluateWeight(definition, actor, target, realmFacts, day, targetRealmFacts)`；
- `TryEnqueue(..., realmFacts, day, targetRealmFacts)`；
- `ApplyChoiceEventEffects` 根据 `effect.subject == TargetRealm` 选择目标政权 id；
- `ApplyChoiceEventEffects.ScheduleEvent` 把 `targetRealmId` 传给 `ChoiceEvents.Schedule`。

## 3. 新种子事件：`diplomacy.envoy_visit`（外邦使者来访）

- `scope=Realm`、`targetPolicy=ForeignRuler`、条件：`IsRuler(Actor)`、`TargetExists(Target)`、发起者国库≥80。
- 选项：
  - `receive_warmly` 盛情款待：社会环境单检（难度 26），成功威望+2、对目标好感+6、把目标记入本国政权知识、编年史；失败压力+2、好感-3；
  - `send_gift` 以礼相赠：确定性，对目标好感+5、威望+1、**目标政权国库 +20**、**本国国库 -25**、把发起者记入目标政权知识（通过 `TargetRealm` 效果）；
  - `negotiate_terms` 谈判条件：社会拼点（双方社会属性、先胜 2 局），成功威望+2、好感+4、本国国库+25、把发起者记入目标政权知识、编年史；失败威望-1、好感-3、压力+2；
  - `refuse_audience` 拒见来使：省压力 1，但威望-1、对目标好感-4。
- 事件 `cooldownDays=360`、`expiresInDays=60`、`priority=5`；不涉及皇帝/可汗等专名。

## 4. 验证与边界

- `verifier/v48`（`ForeignRealmEventCheck`）覆盖：`TargetRealm` 条件只读目标政权、缺少目标政权事实为假、`ForeignRuler` 目标入队/结算/延迟安排/顺延/捕获恢复保留 `targetRealmId`、内容与接线断言。
- 边界：未实现外交关系/邻接筛选（当前任选存活他国执政者）；未实现多目标同时结算、国际组织/多国事件；UI 仍用只读收件箱视图，未绘制控件；真实 Unity/PlayMode/整世界存档/WebGL/独立复核仍未做。D215 兵种系统仍独立待办。