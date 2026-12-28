# D217 知识分层与事件/事件选项设计

> 状态：核心设计 + 框架实现 + 无 Unity 验证通过；真实 Unity 编译/EditMode/PlayMode/UI 接入未执行（仍属 D213 范围）。  
> 关联：D216/D216b 规划大系统 TRPG 检定、角色拼点与 CK3 风格选项层（`TabletopChoice` / `PlanCheckSystem`）。

## 1. 目标与资料结论

### 1.1 借鉴《十字军之王3》事件系统，但不照搬

CK3 事件系统值得借鉴的是：**世界事实触发、角色/政权范围、选项分支、AI 人格权重、事件作为策略启动台**。但玩家社区与设计中反复暴露的缺陷同样明确：

| CK3 式缺陷 | 本项目的处理 |
|---|---|
| 事件刷屏、与当前局势无关 | 显式条件 + 冷却（`cooldownDays`）+ 每政权每日最多评估一次且至少间隔 30 日 + 待决队列上限（每政权 3、全局 12） |
| 强制弹窗打断时间流 | 采用**待决收件箱**：事件入队等待处理，不暂停世界；过期只移除待决项，不凭空结算 |
| 选项是假选择：总有一个明显最优 | 每个选项必须给收益与代价（精力/压力、威望/恶名、国库/稳定、对方面子等），检定选项用区间概率而非二元必成/必败 |
| 选项没有前置条件，人人可点 | 复用 D216b `TabletopChoiceRequirement`：可隐藏或显示禁用原因；选择前给出四段区间/系列赛概率预览 |
| AI 看隐藏信息或必选最优 | AI 与玩家调用同一 `EvaluateOptions`，只在可见且可用项中按 `aiWeight` 选；隐藏项对 AI 同样不可见 |
| 事件对象/特征错配（小孩、死者、陌生人被拉入事件） | 目标策略显式化（`Spouse/Acquainted/Courtier/OfficeHolder/AdminDivisionHolder/AnyAdult`），条件系统校验存活、属性、技能、特性、官职、国库、是否认识目标 |
| 大量一次性事件池污染触发 | 冷却与 `oncePerRealm` / `oncePerCharacter` 持久化；未满足条件权重为 0 不进入候选池 |
| 事件成为核心操作唯一入口 | 事件只处理**外部境遇/启动台**；科研、密谋、学习、任命等核心策略仍走各自计划系统，事件不能替代 |
| 硬编码文化/头衔/神名 | 全部事件定义 JSON 数据化，无“皇帝/可汗”等专名；Mods 同名文件按 `eventId` 覆盖；效果使用通用效果类型，不写文明 switch |
| 结果不透明、不可审计 | 每次入队/冷却/一次标记/结果码/历史快照可持久化；结果效果按 `resultCode` 显式匹配 |

### 1.2 借鉴《鬼谷八荒》的人脉结构

《鬼谷八荒》一类人物关系设计的核心不是“好感表”，而是：**人物在行动中遇到人，先形成“认识的人”列表，再由交往逐步形成好感与正式关系（师徒、亲属、道侣、好友、仇敌等），长期不联系会变淡**。

本项目取其骨架但保持通用世界模拟口径：

- **正式关系/纽带**（既有 `CharacterRelation` / `CharacterBond`）：有类型、好感、信任、恐惧、吸引力或具体纽带效果，是“绑定结构”。
- **个人认识**（新增 `CharacterAcquaintance`）：只记录“此人见过彼人”的双向事实 + 第一次/最后一次见面日、见面次数、认识来源；不带好感/信任/恐惧，不与关系绑定。
- 关系可以破裂、纽带可以解除，但“曾见过”作为记忆仍在；死亡角色仍可保留在生者的认识表中（由查询层按 `isAlive` 过滤活人）。

## 2. 知识分层模型（四层，互不混用）

| 层 | 归属 | 回答的问题 | 写入方式 | 主要读取者 |
|---|---|---|---|---|
| 正式关系与纽带 | 角色私有的人际绑定 | 我和他是什么关系、好感/信任如何 | 婚姻、亲属、师徒、纽带、关系变化 | 事件目标选择、继承/家庭/计划 |
| 个人认识 `CharacterAcquaintance` | 角色个人 | 我见过谁、何时何地认识 | 同宫廷、配偶、任命、事件互动、正式关系自动补录 | 个人视角“认识的人”列表、事件目标、社交判定 |
| 政权人物知识 `CharacterKnowledgeRegistry` | 政权（按 `observerRealmId` 隔离） | 本政权知道哪些人物、位置与是否在世 | **仅由具体头衔/官职/行政区划挂接**，或传闻/事件/外交渠道 | 政权人物面板、密谋/AI 目标筛选、外交 |
| 地理地图知识 `MapKnowledge` | 政权（按 `observerRealmId` 隔离） | 本政权对地块知道什么 | 所有权播种、军队斥候、后续探险/商队 | 行军、远征、AI 地理决策 |

### 2.1 个人认识层规则

- 数据结构：`Dictionary<int, CharacterAcquaintance>`，键为对方角色 id；字段 `firstMetDay / lastMetDay / meetCount / source`。
- 写入入口：`CharacterAcquaintanceSystem.Meet(a, b, day, source)`，双向写入；拒绝自己、死者。
- 自动补录：
  - 既有 `CharacterData.ModifyRelation` 建立任何关系往来时补录认识（来源=关系原因），保证旧关系/婚姻数据不会漏；
  - `CharacterManager.CreateBond` 补录纽带两端；
  - 初始君主与配偶、初始宫廷侍从与君主、官职/行政区划任命时补录；
  - 当前不强制“同聚落自动全员认识”：必须通过具体接触/互动/事件产生，避免全图人物互相认识导致社交网络爆炸。
- 与关系分离：`KnowsCharacter(otherId)` = 认识表命中 **或** 正式关系表命中（兼容旧档关系即认识）；但好感、信任、恐惧只存于 `CharacterRelation`，不会因“认识”自动产生。
- 查询：
  - 个人视角：`CharacterLocationService.GetAcquaintedAtSettlement(world, anchorId, observerCharacterId)`；
  - UI 适配器：`SettlementPeopleQueryAdapter.GetAcquaintedCharactersAtAnchor`（`WorldReadModel` / `GameWorld` 暴露同名方法），与政权知识查询 `GetKnownCharactersAtAnchor` 并列而独立；
  - 政权知识查询语义不变。
- 存档：`CharacterSaveData` 新增五段并行数组（对方 id、首见日、末见日、次数、来源），旧档缺段按空表处理；不改变既有 `CharacterRelation` 存档格式。

### 2.2 政权人物知识规则

- 仍由 `CharacterKnowledgeRegistry` 维护，键 `(observerRealmId, characterId)`；它是**政权所有**的，不属于某个具体角色；同一人物对 A 国可见不代表对 B 国可见。
- `KnownCharacterInfo` 新增 `viaTitle`：
  - `title:monarch` → 政权主头衔键（`primaryTitleKey`，空则 `realm_{id}_primary`）
  - `title:consort` → `realm_{id}_consort`
  - `title:office` → `realm_{id}_office_{slot}`
  - `title:admin` → 行政区划 `titleId`（空则 `realm_{id}_division_{divisionId}`）
  - 空字符串 = 非头衔渠道（传闻、事件、外交等）
- 自动挂接（`RealmCharacterKnowledge`）：
  - 新局/建国：初始统治者与配偶仅通过君主/配偶头衔进入；**地方显贵与初始宫廷侍从不再自动写入政权人物知识**；
  - 官职补缺：`OfficeSystem.FillVacancies` 任命后按官职头衔挂接，同时君主个人认识该官员；
  - 行政区划授职：`AssignAdminHolders` 按区划头衔挂接，同时君主个人认识该持有者；
  - 读档：`SaveSystem` 恢复人物知识后调用 `SyncAll` 补齐当前头衔挂接项，不删除旧档已有的传闻/事件/外交条目（历史记忆保留）。
- 非头衔获取：事件效果 `RealmKnowledge` 以 `source="event:{eventId}"`、`viaTitle=""` 写入，明确区分“政权因事件/传闻听说此人”和“此人因头衔在政权名册上”。

### 2.3 地理地图知识分层

旧 `MapKnowledge` 只有一张“已知/未知”位图，把“走过这片地方”“知道这里有什么聚落”“知道道路”“知道归属”混为一谈。D217 保持旧 API 不破坏消费者，同时拆成四层：

```csharp
[Flags] MapKnowledgeLayer {
    None = 0,
    Reach = 1,       // 到过/大致可达（旧 MarkKnown/IsKnown/KnownCount 固定语义）
    Route = 2,       // 道路、航线、山口通行
    Settlement = 4,  // 聚落、资源、物产
    Political = 8    // 主权、归属
}
```

- 新 API：`MarkKnown(realmId, tile, layer)`、`IsKnown(realmId, tile, layer)`、`GetKnownLayers`、`KnownCount(realmId, layer)`、`RevealRadius(..., layer)`。
- `SeedOwnership`：所有权地块写 `Reach | Settlement | Political`，邻地只揭示 `Reach`；不自动知道 `Route`。
- 存档：`RealmKnowledgeSaveData.bitsBase64` 仍存 `Reach`（旧读法兼容）；`layers` 存 Route/Settlement/Political 位图。旧档只有 `bitsBase64` 时恢复为 `Reach`，不凭空恢复其它层。

## 3. 事件与事件选项框架

### 3.1 生命周期

```
世界事实（人物/政权/关系/知识）
   ↓ 每日候选评估（EventConditionEvaluator + 冷却/一次标记/待决去重/队列上限）
待决收件箱 PendingChoiceEvent（每政权间隔 ≥30 日，全局 ≤12，单政权 ≤3）
   ↓ UI/玩家读取选项预览（TabletopChoiceEngine.EvaluateOptions）
玩家点击 / AI 按 aiWeight 选择
   ↓ PlanCheckSystem.ResolveChoice / ResolveChoiceByAi（复用 D216b，确定性 RNG）
EventDirector.Resolve（按 resultCode 收集效果、移出待决、写冷却/一次标记/历史）
   ↓ World 层 ApplyChoiceEventEffects（通用效果白名单）
资源/威望/恶名/压力/关系/认识/政权知识/国库/稳定/编年史
```

### 3.2 事件定义（数据驱动）

`EventDefinition` 关键字段：

- 标识与文本：`id/category/title/body`；
- 作用域：`scope`（Realm/Character）、`targetPolicy`；
- 调度：`weight`、`cooldownDays`、`expiresInDays`、`oncePerRealm`、`oncePerCharacter`、`priority`；
- 条件：`conditions`（Actor/Target/Realm 主体的 Trait/属性/技能/压力/恶名/威望/金/官职/君主/存活/是否认识目标/国库阈值/目标存在，支持 `negate`）；
- 选项：`EventOptionDefinition` = D216b 选项字段（`optionId/label/description/tone/aiWeight/resolution/attribute/skillId/difficulty/situationalModifier/targetAttribute/targetSkillId/targetSituationalModifier/winsNeeded/deterministicResultCode/deterministicResultSummary/requirements/outcomes`）+ `effects`。

`EventDefinition.Validate` 在目录加载与注册时强制：id 非空、weight>0、冷却/过期非负、至少一个选项、optionId 唯一、`winsNeeded >= 1`。坏定义只告警跳过，不阻断启动。

### 3.3 选项层：完全复用 D216b

事件不另造一套选项规则：

- 选项可见/禁用/隐藏、禁用原因、有效 AI 权重、选择前概率预览都来自 `TabletopChoiceEngine`；
- 选项可以是 `Deterministic`、`SingleCheck`、`Contest` 三种结算，事件里都可混用；
- 结算走 `GameWorld.PlanChecks.ResolveChoice` / `ResolveChoiceByAi`，RNG 由世界 seed + 当前日 + `event.{instanceId}` 稳定派生，同输入可复现；
- 分支缺失时按 D216b 既有回落规则（精确分支 → 成功 → 失败；大成功/部分成功无独立分支回落成功）。

### 3.4 效果白名单与结果匹配

`EventEffectKind`：`Notoriety / Stress / Prestige / Gold / OpinionActorToTarget / Acquaintance / RealmKnowledge / Chronicle / RealmTreasury / RealmStability`；`EventEffectSubject`：`Actor / Target / Realm`。

- 效果只在 `effect.resultCode == choice.resultCode` 或 `effect.resultCode == "*"`（通配）时执行；
- 效果数值为数据字段，不在代码中按事件 id 写分支；
- 涉及目标为 null/死亡时效果安全跳过；
- 不执行任意脚本/函数名，避免数据内容越权。

### 3.5 种子事件内容（非完整内容库）

`StreamingAssets/Base/Events/Events.json` 提供 4 个跨文明通用的种子事件，用于验证闭环与内容格式，不构成完整事件 DLC：

| 事件 | 触发 | 目标 | 选项与真实取舍 |
|---|---|---|---|
| `court.petition` 宫廷陈情 | 君主；存在宫廷侍从 | Courtier | 亲自听讼（社会环境单检：威望/好感 vs 压力/恶名）、转交主管（管理≥60 门槛；省压力但失一点面子）、当廷对质（魅力≥50 隐藏门槛；两胜拼点，赢则威望/好感、输则压力/恶名）、搁置不议（省压力但恶名/恶感） |
| `realm.treasury_crisis` 府库告急 | 君主；国库<150 | 无 | 加征赋税（管理单检：国库+稳定/恶名冲突）、向官署借贷（社会单检：国库+威望/稳定折损）、削减宫廷用度（确定性：国库+但威望/压力代价） |
| `court.scholar_offer` 学者献书 | 君主；目标学识技能≥35 | AnyAdult | 亲自校阅（学识单检：威望/好感/认识 vs 压力）、出资刊行（需学识技能≥20；金-40→威望/好感/认识/政权知识）、婉拒（省精力但失好感） |
| `court.rumor` 流言四起 | 君主；压力≥35；目标为君主认识的人 | Acquainted | 当面澄清（社会单检：降压力/恶名+好感 vs 越描越黑）、追查源头（阴谋单检：止谤 vs 压力/恶名）、置之不理（省精力但恶名与恶感） |

内容 JSON 使用数字枚举（Unity `JsonUtility` 不支持字符串枚举）；Mods 的 `Events/Events.json` 按 `eventId` 覆盖 Base 同名事件。

### 3.6 世界接线与存档

- `GameWorld.ChoiceEvents`（懒初始化 `EventDirector`）；`EnsureChoiceEventDefinitions` 从 `EventCatalog` 注册定义；`ResetChoiceEventRuntime` 清理队列/上次评估日。
- 调度：`choice_events.daily`（Daily，priority 31）调用 `TickChoiceEvents(absoluteDay)`：先清理过期事件；每政权若距上次成功入队不足 30 绝对日则跳过；按确定性 RNG 在满足条件的候选事件中按权重抽取；成功入队后记录该政权评估日。**不自动替玩家或 AI 结算事件**，留给玩家/AI 处理。
- 对外 API：
  - `GetPendingChoiceOptions(instanceId)`：取当前事件选项（转换为 D216b 选项）；
  - `EvaluatePendingChoiceEventOptions(instanceId)`：给 UI 的可见性/禁用原因/概率预览；
  - `ResolvePendingChoiceEvent(instanceId, optionId, choiceIndex)`：玩家点击；
  - `ResolvePendingChoiceEventByAi(instanceId, choiceIndex)`：AI 处理（同一选项规则）；
  - `ChoiceEventPendingCount` / `ChoiceEvents.Pending` / `History`：诊断/UI 读取。
- 持久化：`SaveData.choiceEvents` 保存 `EventSystemSaveData`（待决实例、冷却记录、oncePerRealm/oncePerCharacter 键、最多 64 条历史、下一个实例号）。定义来自内容目录不随档存；读档后旧档无字段则清空队列。

## 4. 代码落点

| 文件 | 职责 |
|---|---|
| `Simulation.State/CharacterAcquaintance.cs` | 个人认识结构体 |
| `Simulation.State/CharacterData.cs` | 认识表、`EnsureAcquaintance`、`KnowsCharacter`、关系自动补录认识 |
| `Simulation.State/MapKnowledge.cs` | 四层地理知识位图与兼容存档 |
| `Simulation.Systems/CharacterAcquaintanceSystem.cs` | 双向见面写入、`MeetCourt` |
| `Simulation.Systems/RealmCharacterKnowledge.cs` | 君主/配偶/官职/行政区划头衔挂接策略 |
| `Simulation.Systems/CharacterKnowledgeRegistry.cs` / `KnownCharacterInfo.cs` | 政权知识 `viaTitle` 来源 |
| `Simulation.Events/EventDefinition.cs` | 事件/条件/选项/效果数据定义与校验 |
| `Simulation.Events/EventDirector.cs` | 纯规则运行态：条件评估、待决队列、冷却/一次标记、选项评估委托、结果收集、捕获/恢复 |
| `Simulation.Events/EventCatalog.cs` | Base+Mods JSON 加载、校验与覆盖 |
| `Simulation.WorldState/GameWorld.ChoiceEvents.cs` | 世界事实适配、目标选取、每日评估、玩家/AI 结算、效果执行 |
| `StreamingAssets/Base/Events/Events.json` | 四个种子事件 |

## 5. 边界与后续

- 未做：事件 UI 收件箱面板、世界事件完整内容库、事件链/记忆/前置事件关系、跨政权外交事件目标（当前目标策略限定同政权；效果可写 `RealmKnowledge` 但无外交对端目标选取）、事件触发的计划/宣战等深度联动、真实 Unity 编译/EditMode/PlayMode/整世界存档/WebGL/独立复核（D213）。
- 设计约束：不把事件做成唯一操作入口；不硬编码文明/宗教/皇帝/可汗；不把“认识”当好感或用好感替代认识；政权人物知识须保留头衔来源；地图知识继续由各消费方按具体层读取，不退回单一位图。
- D215 兵种系统仍为独立待办事项，不与本知识/事件批次混做。