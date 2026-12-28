# D221 外交关系联动、邻国/敌国目标与邻接缓存

> 状态：核心与无 Unity 验证通过；真实 Unity/PlayMode/UI 未做（D213）。  
> 续接：`D220_FOREIGN_REALM_EVENTS.md`、`D219_EVENT_CHAINS_AND_INBOX.md`。

## 1. 问题

D220 只做到「泛化的他国执政者」：事件无法以**邻国**或**敌国**为目标，条件/效果也不能读取或调整**外交关系**（`DiplomaticRelation`），导致事件框架与既有 `DiplomacyManager` 完全是两套不相干的系统。D220 文档也把「外交关系/邻接筛选」列为未做项。

## 2. 设计

### 2.1 目标策略扩展

- `EventTargetPolicy.NeighborRuler = 8`：与发起者政权**地块四邻接**的政权君主；无邻国权重 0。
- `EventTargetPolicy.HostileRuler = 9`：与发起者政权**处于战争状态**的政权君主（查询 `DiplomacyManager.AreAtWar`）；无敌国权重 0。
- 两种策略与 `ForeignRuler` 共用 `PickForeignRuler`：候选政权 id 排序 → 过滤不存在/君主死亡/与 actor 同一人 → 当日确定性 RNG 抽取。

### 2.2 邻接缓存

- `GameWorld.ChoiceEvents` 增加 `_choiceEventNeighborCache` 与 `_choiceEventNeighborCacheDay`，每日 `TickChoiceEvents` 开始处调用 `EnsureChoiceEventNeighbors(absoluteDay)`，同一日只扫描一次全图。
- 仅扫描 `exists && isLand && ownerRealmId >= 0` 的地块，只比较右邻与下邻（`AddNeighborPair` 双向写入邻接表），复杂度 O(宽×高)；`ResetChoiceEventRuntime` 清空缓存。
- 不使用外交关系或地图知识缓存替代地形邻接：邻国是地理事实，是否友好由关系值/外交状态单独判断。

### 2.3 目标政权关系事实

`EventRealmFacts` 新增字段（TargetRealm 相对 Actor 视角）：

| 字段 | 含义 |
|---|---|
| `relationToActor` | `DiplomaticRelation.relation`（-100..100），无关系对象时为 0 |
| `hasDiplomaticRelations` | `DiplomaticRelation.hasDiplomaticRelations` |
| `isAtWar` | `DiplomacyManager.AreAtWar(actor, target)` |
| `isNeighbor` | 当日邻接缓存中的陆地邻国 |

`BuildEventRealmFacts(realm, actorRealm = null)`：actor 政权自身仍用旧单参数调用（字段为默认 0/false）；目标政权调用 `BuildEventRealmFacts(targetRealm, realm)` 填入上述事实。

### 2.4 条件与效果

- 条件 `EventConditionKind`：
  - `TargetRealmRelationAtLeast = 18`：所选政权事实 `relationToActor >= threshold`；
  - `TargetRealmRelationBelow = 19`：`relationToActor < threshold`；
  - `TargetRealmAtWar = 20`：`isAtWar`；
  - `TargetRealmHasDiplomacy = 21`：`hasDiplomaticRelations`；
  - `TargetRealmIsNeighbor = 22`：`isNeighbor`。
  - 这些条件通过 `EventConditionSubject.TargetRealm` 读取目标政权事实；缺失目标政权事实时一律为 false（`negate` 仍由外层统一处理）。
- 效果 `EventEffectKind`：
  - `DiplomacyRelation = 12`：`DiplomacyManager.ModifyRelation(outcome.realmId, outcome.targetRealmId, amount, detail)`；
  - `DiplomacyTrust = 13`：`DiplomacyManager.ModifyTrust(outcome.realmId, outcome.targetRealmId, amount)`；
  - 仅当存在不同的 `targetRealmId` 且 `_diplomacyManager != null` 时执行，避免同政权或空管理器空转。

## 3. 内容

### 3.1 `diplomacy.envoy_visit` 补齐外交联动

原有四个选项在既有威望/压力/好感/国库效果之外补上 `DiplomacyRelation` / `DiplomacyTrust`：盛情款待成功关系 +6、信任 +4，失败关系 -3；以礼相赠关系 +5、信任 +3；谈判成功关系 +4、信任 +2，失败关系 -3；拒见关系 -5、信任 -3。

### 3.2 新事件 `diplomacy.border_incident`（边境摩擦）

- `scope=Realm`、`targetPolicy=NeighborRuler`、`weight=5`、`cooldownDays=300`、`expiresInDays=45`、`priority=6`。
- 条件：`IsRuler(Actor)`、`TargetExists(Target)`、`TargetRealmIsNeighbor(TargetRealm)`、`TargetRealmRelationBelow(TargetRealm, 25)`。
- 选项：
  - `joint_patrol` 联合巡查：社会环境单检难度 27；成功威望+2、好感+4、关系+8、信任+5、编年史；部分成功关系+2、好感+2；失败压力+2、关系-3；
  - `protest` 遣使抗议：确定性；威望+1、压力-1、关系-5、信任-3；
  - `concede` 退让安抚：确定性；威望-1、压力-1、关系+6、信任+4；
  - `contest_claim` 当廷对质：社会拼点先胜 2 局；成功威望+3、关系+2、信任+3、编年史；失败威望-2、压力+2、关系-6。
- `Events.json` 共 8 个事件。

## 4. 验证与边界

- `verifier/v49`（`DiplomaticRealmEventCheck`）覆盖：五类外交关系条件（有/无目标政权事实、开战/未开战、有/无外交关系、邻接）、`NeighborRuler/HostileRuler` 与 `DiplomacyRelation/DiplomacyTrust` 枚举值、内容与源码接线（邻接缓存、目标策略、关系事实、外交效果）。
- 边界：未实现多目标同时结算、多国组织事件、关系阈值分级/NPC 主动结盟、UI 控件绘制；`MapKnowledge` 与邻接缓存仍各自独立；真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种系统仍独立待办。
