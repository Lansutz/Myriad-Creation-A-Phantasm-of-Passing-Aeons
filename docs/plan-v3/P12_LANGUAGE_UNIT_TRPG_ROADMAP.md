# 语言学引擎 / 兵种系统 / TRPG 掷点三轨路线图（D214 起）

> 2026-12-27。依据用户手写三项要求与 `DESIGN_CHARTER.md`（原则 5 不预造无消费者抽象、原则 6 数据驱动且无文明硬编码 switch）。本文件是施工计划，不是完成声明；每批仍按「读码 → 验收设计 → 实现 → 全量回归 → DECISIONS/PROJECT → 提交到 architecture-2-0-refactor」推进。D213（真实 Unity/EditMode/PlayMode/整世界存档/WebGL/独立复核）仍是未关闭的收口项。

## 用户手写原文（2026-12-27）

1. 语言学系统需要进一步优化，最好改造成一个自动化、可模组化的内部引擎。
2. 兵种系统需要改进。
3. 文化、规划、事件系统需要掷点机制（TRPG），人物属性和技能提供点数抽取区间和区间概率。

## 三轨排序与依赖

- **D214 语言学引擎（已完成）**：先统一语言选择/回退/校验入口，后续兵种名、文化事件文本都能复用它。
- **D216 / D216b TRPG 掷点与 CK3 风格选项（核心与规划接线已完成）**：按用户最新澄清优先于 D215，先落独立骰点/区间概率/角色拼点核心，再接科研突破、学习与密谋；D216b 补 CK3 式选项层（条件、AI 权重、选择前区间概率预览、结果分支、AI/玩家选择）；密谋/谋划谋略归属规划大系统而非战争系统，所有相对方能力鉴定后续复用同一入口；文化/事件后续复用。
- **D215 兵种系统（顺延，下一批）**：在 D214 语言命名入口与 D216 受控检定的基础上补兵种名本地化，并优先处理「内容字段未消费、战斗仍靠散装随机」等硬缺口。
- 每批只做读码能证实、且存在真实消费者的改动；不为了「看起来完整」硬造数值表或专名库。

## D214 语言学系统自动化/可模组化内部引擎【核心验证通过，未验收】

- **现状缺口（D212 后）**：`ContentDefinitionIndex` 遇到同 `languageId` 的后加载语言目录会整包 `Set` 覆盖；语言选择、不可用判断与回退分散在 `CharacterManager` / `RealmTitleEvolution` / `GameWorld.Generation` / `ContentResolvers`；生成期只能扫最小语言 id；没有统一加载期画像与问题汇总。
- **实现**：
  - 新增 `LanguageMergeUtility.MergeInto`：Mod 语言目录只带差异数据也能合并——`lexicon` 按 `conceptId`、`nameFormats` 按 `formatId`、`titleForms` 按 `titleId`、`placeSuffixes`/`terrainWords` 按 `semantic` 覆盖/追加；名称词池与 `sampleWords` 去重追加；空标量不覆盖。
  - `ContentDefinitionIndex.LoadLanguage` 对同 `languageId` 调合并，不再整包替换；仍是 Base 先、Mods 后，无删除语法。
  - 新增 `LanguageEngine`：`Initialize` 自动编译每个语言的 `LanguageProfile`（可用性、支持命名域、校验问题），确定稳定的默认语言；提供 `ResolveLanguageOrFallback`、`ResolveLanguageForCulture(cultureId, lookup)`、`Generate`、`TryGeneratePerson`、`GenerateSettlement`、`GenerateGoods`、`ComposeTitle`；不硬编码任何文化/语言/头衔分支。
  - `ContentRegistry` 加载后自动 `LanguageEngine.Initialize`，重置时 `Reset`；问题逐条告警。`CharacterManager` 普通/家庭命名缺失语言、`RealmTitleEvolution` 语言缺失、`GameWorld.Generation` 生成期默认语言均接入引擎回退；旧精确查找与旧兜底保留。
- **验收**：`verifier/v43/LanguageEngineCoreCheck`（69 assertions / 18 wiring，Debug/Release）：真实 Laethis 84 词位/4 格式/15 头衔/5 后缀零问题；文化语言绑定与缺失回退；人物/聚落/物产/头衔确定性生成；损坏语言诊断与自动回退；Mod 覆盖/追加逐项计数；EditMode 新用例与旧 v33–v42 全过；A2 1573 GUID（新增两个脚本及 meta）。
- **边界**：`DynamicGoodsRegistry` 仍走旧可选 `GoodsNaming` 调用；`ConvertCandidatesToForagerCamps` 仍有旧中文「采集营地」拼接（属于锚点/营地命名缺口，可并入 D215 或单独清）；未新增内置现实语言包；未做真实 Unity 验收。
- **文档**：`docs/plan-v3/P12_LANGUAGE_UNIT_TRPG_ROADMAP.md`、`DECISIONS.md` D214、`verifier/v43/ACCEPTANCE.md`。

## D215 兵种系统改进【D258 已落数据/战斗核心，命名与海战编制顺延】

> 2027-01-02 **D258（已完成核心验证）**：`GameEnums.UnitTacticalRole` 9 角色 + `UnitDef/UnitContentDef` 扩 `tacticalRole/countersRole/counterStrength/armor/armorPenetration/shock/brace/cargoCapacity/terrainModifiers` 清洗加载；纯核心 `UnitCombatRules`（克制覆盖率≤45%、混编协同≥8%权重/+3%封顶+12%、地形乘区、破甲/装甲60%减免封顶、冲击/结阵、差异化伤亡守恒）；`Army`/`CombatManager` 接入 `CalculateCombatPowerAgainst`、加权伤亡、`DeterministicRandom.Value01`；`RecruitmentSystem` 陆海军部署域门禁/不混编；`Units.json` 14 条补数据并修复 `cargoCapacity`/`terrainModifiers` 丢失（303=800）；`verifier/v86` Debug/Release `UNIT_COMBAT_CHECK_OK assertions=193 data=14`；文档 `docs/plan-v3/D258_UNIT_SYSTEM_REDESIGN.md`、研究笔记 §22。**仍顺延**：兵种名走 `LanguageEngine` 本地化与 Mod 按 unitId 合并专项、`Navy` 编制/海战专用规则、战斗宽度/前后排/多阶段、UI/AI 构筑、真实 Unity 验收。
>
> 2027-01-02 **D259（已完成核心验证）**：兵种数据与文化传统/族群气质/革新联动——纯核心 `UnitCultureProfile` 消费既有 `effects` 7 键（warfare/levy/cavalry/navy/defense/combat_loss/mobility），战力≤+35%、伤亡 0.5–1.5、速度≤+25%；`UnitCombatRules`/`Army`/`CombatManager`/`ArmySchedule` 可选注入 profile，`GameWorld.ResolveUnitCultureProfile` 合并文化与同文化族群传统/气质；`TraditionConversionSystem` 固化前查 `CanCultureHold`/`upgradesFrom`/含族群互斥；`Innovations.json` 补 10 条兵种 `unlockRefs`（14/14 覆盖），`Traditions.json` `trad_war_bands` 300→995；`verifier/v87` Debug/Release `CULTURE_UNIT_LINKAGE_CHECK_OK assertions=290`，v86 回归通过；文档 `docs/plan-v3/D259_UNIT_CULTURE_DATA_LINKAGE.md`、研究笔记 §23。**仍顺延**：传统 `factors`/`linkedInnovationIds`、建筑对兵种加成、`innovationAffinities` 研究联动、兵种面板展示加成来源、D215 命名/海战编制/战斗宽度与真实 Unity 验收。
>
> 2027-01-02 **D260（已完成核心验证）**：兵种分类学重设计——`UnitTacticalRole` 8 项纯职能（删 `EliteInfantry`，重排 0..7；Line/Heavy/Missile/LightCav/ShockCav/Chariot/Warship/Transport）；新增 `UnitQualityGrade` 5 档与纯核心 `UnitQualityRules`，`Army.QualityGrade` 由 `training` 派生，`Army/CombatManager` 训练公式统一收口；102 精锐步兵改名“钢甲步兵”并改属 HeavyInfantry（对应 203 渗碳炼钢），101+102 同职能合并混编/克制权重；`Units.json` 14 条角色/克制编号迁移、`GameWorld` 兜底同步；v88 Debug/Release `UNIT_CLASSIFICATION_CHECK_OK assertions=194`，v86/v87 回归通过；文档 `docs/plan-v3/D260_UNIT_CLASSIFICATION_REDESIGN.md`、研究笔记 §24。**仍顺延**：每团质量下沉、战功/荣誉质量来源、AI/UI 利用、传统 factors/建筑加成、D215 命名/海战编制/战斗宽度与真实 Unity 验收。

### 已观察到的候选缺口（读码确认后取舍）

- `Units.json` 每行已有 `cargoCapacity`，但 `UnitContentDef` 未声明、`UnitCatalog.LoadFromContent` 的 `terrainModifiers` 恒为空字典；`MapUnit` 有 `category/subcategory`，内容表暂无对应字段。
- `CombatManager.ResolveBattle` 仍用 `Random.Range(-0.1f, 0.2f)` 给双方战力散装扰动，且战斗与 `UnitCatalog` 的字段消费关系尚未逐项核对。
- 总纲 `S8` 军队实体与 `P1.5 军队+战争终局` 仍列未完成大项；需先确认 `Army`/`MapUnit`/`UnitTypeRules`/`UnitSubcategoryRules`/`MapUnitRegistry`/`UnitProvisioning`/`MilitaryBuildUpCommand` 的真实边界再定批次，避免重复造实体。

### D215 施工前置（下一批第一件事）

1. 读 `UnitDef`、`Army`、`MapUnit`、`UnitTypeRules`、`UnitSubcategoryRules`、`MapUnitRegistry`、`UnitProvisioning`、`MilitaryBuildUpCommand` 与现有 Units.json 全部 14 行字段，列出「内容字段→消费者→存档」缺口表。
2. 决定是否拆成两片：**D215a 数据与命名**（字段补齐/Mod 按 unitId 合并、兵种名走 `LanguageEngine`、`terrainModifiers`/`cargoCapacity` 等有真实消费者的字段落地）与 **D215b 战斗/编制**（用 D216 前的受控随机或读取真实单位状态，避免先引入无源属性）。
3. 验收思路：Units.json 全字段往返与 Mod 合并、所有兵种名可命名且确定性、地形/载重/补给至少有单一真实消费者；旧单位与存档字段兼容；不改 SaveVersion 除非确需且给出迁移。

## D216 / D216b 文化 / 规划 / 事件 TRPG 掷点、角色拼点与 CK3 风格选项【规划/科研/学习/密谋已接线，核心验证通过，未验收】

### 用户澄清后的范围（2026-12-27）

优先完成 TRPG 拼点核心，主要是**角色之间的拼点**，并在规划大系统内贯通（科研、研究、学习、计谋等，只要事件可能涉及）；有的场景是单项检定，有的是多局/多人拼点；人物属性与技能要提供点数抽取区间和区间概率。文化演化与事件队列保留为同一引擎的后续消费者，不在本批硬接线。

### 已实现

- **纯检定核心（`Simulation.Planning`，无场景依赖）**：
  - `TabletopDiceExpression`：解析 `NdM±K`（`d20` 等价 `1d20`，限制 1–100 枚、2–1000 面），`BuildDistribution` 逐点精确卷积；`TabletopDistribution` 提供单点/区间/累计概率。
  - `TabletopCheckRules`：默认 1d20；属性以 50 为基准每 10 点 ±1；技能 0–100 每 10 点 +1；总修正夹取 [-10,10]；差值 ≥10 大成功，-5..-1 部分成功；默认拼点先胜 2 局。规则集中可配置，不在消费者里散落魔数。
  - `TabletopCheckProfile` / `TabletopCheckEngine`：单人画像保留属性/技能/情境修正分解、点数范围与均值；单项检定输出 `critical_success/success/partial_success/failure` 四段**可达区间与精确概率**；`isSuccess` 只认成功与大成功。
  - `TabletopContestEngine`：2 人到多方单轮、先胜 N 局系列赛；平局整轮重掷；精确计算每方严格胜率、平局率、归一胜率与系列赛胜率（状态 DP 使用 radix=winsNeeded+1 避免终局编码碰撞）；实战与概率使用同一分布。
  - `CharacterCheckProfiles`：从 `CharacterData.GetEffectiveStats`（七维 + 特质/心疾修正）与 `skills[skillId]` 生成画像，支持 `Overall/Rule/Command`。
- **统一入口与存档快照**：
  - `PlanCheckSystem`（`GameWorld.PlanChecks` 懒加载）：RNG 由 `(world.randomSeed, world.currentDay, stable FNV-1a checkId, checkIndex)` 派生，不依赖共享随机状态；提供单项检定、角色拼点、概率查询与 `LastSingleCheck/LastContest`。
  - `Plan/PlanSaveData/PlanSystem` 新增并持久化：`lastCheckId/lastCheckBand/lastCheckTotal/lastCheckTarget/lastCheckSuccessProbability/lastContestWinnerId/lastContestRounds/lastContestWinProbability`；旧档缺字段按默认值。
- **真实消费者接线**：
  - `ResearchPlanSystem.TryDailyBreakthrough`：原先 `Random.value > CalculateBreakthroughChance` 改为 1d1000 单项检定。`targetBucket = clamp(round(chance*1000), 1, 1000)` 保持旧每日突破概率；难度 `1001 - targetBucket + profile.modifier` 抵消画像修正，使成功区间精确落在 `[1001-targetBucket, 1000]`；属性/技能进入画像，研究技能 100 时旧公式 ×1.5；成功创建的计划记录检定快照。
  - `ResearchPlanSystem.Learn`：单项 `Scholarship + study` 检定，难度 `7 + 2*(targetLevel-1) + costTier`（`researchCost` 按 100/500/2000 分四档 0–3）；失败不掌握。
  - `IntriguePlanSystem.Execute`（D216b 起）：军队戒备仍先判 `guarded`；无戒备时构造 `plot.resolve`（「收网」）`TabletopChoiceOption`，经 `PlanCheckSystem.ResolveChoiceByAi` 走选项层；选项内为发起人 `Conspiracy + intrigue` 对目标 `Conspiracy + counter_intrigue` 三局两胜拼点。发起人胜 `intrigue_success` 完成；败 `intrigue_exposed` 失败、发起人恶名 +15，并写编年史；`RecordChoice` 同时记录选项与拼点快照。密谋归属 `PlanSystem` 的规划大系统，不是战争/兵种系统专属。
- **D216b CK3 风格选项层（2026-12-28，用户澄清后补）**：
  - 范围：密谋/谋划谋略属于规划大系统；所有事件涉及相对方能力鉴定都可能需要 TRPG 检定/拼点；并非全是纯拼点，还包含 CK3 式选项（条件可见/禁用、AI 权重、选择前预览、成功/失败/部分成功分支），所以补独立选项层而不把密谋写死在拼点 API 上。D215 兵种系统是另一条独立事项。
  - 纯核心 `TabletopChoice.cs`：`TabletopChoiceResolution`（`Deterministic/SingleCheck/Contest`）、`TabletopChoiceRequirementKind`（属性/技能高低阈值，`hideWhenFailed` 隐藏或禁用并带 `failureText`）、`TabletopChoiceActorSnapshot`（属性/技能纯数据快照）、`TabletopChoiceBranch`（结果档→结果码/摘要/效果载荷）、`TabletopChoiceOption`（标签/描述/语气/AI 权重/条件/单检或拼点参数/骰式覆盖/结果分支/确定性码）、`TabletopChoicePreview`（双方画像+四段区间概率或系列赛概率）、`TabletopChoiceEvaluation`（可见/可用/禁用原因/有效 AI 权重/预览）、`TabletopChoiceResolutionResult`、`TabletopChoiceEngine`（`BuildPreview/EvaluateOption(s)/ChooseWeighted/Resolve`）。大成功/部分成功无独立分支时按“精确→成功→失败”回落；不可用/隐藏分别返回 `option_disabled/option_hidden`；AI 权重全 0 退化均匀。
  - 统一入口 `PlanCheckSystem`：`BuildActorSnapshot`、`EvaluateChoices`、`ResolveChoice(..., optionId, choiceId, checkIndex)`、`ResolveChoiceByAi(..., forcedOptionId)`、`RecordChoice`、`LastChoice`；RNG 仍由 world seed+day+稳定 choice/option id+index 派生，选项结算同步更新既有单检/拼点快照。`Plan/PlanSaveData/PlanSystem` 增并持久化 `lastChoiceId/lastChoiceOptionId/lastChoiceResultCode`。
  - 密谋改为 `plot.resolve` 选项（`ResolveChoiceByAi` + `RecordChoice`），仍走 `Conspiracy+intrigue` vs `Conspiracy+counter_intrigue` 三局两胜，保持 `intrigue_exposed` + 恶名 +15。
- **验收**：`verifier/v44/TabletopPlanCheck`（100 assertions / 9 wiring，Debug/Release）覆盖骰式解析、精确分布、四段区间概率、属性/技能修正夹取、对称/不等/三方概率、系列赛 DP、确定性、计划快照与接线断言；`verifier/v45/OptionChoiceCoreCheck`（47 assertions / 4 wiring，Debug/Release）覆盖选项条件/隐藏/禁用、AI 权重、单检与拼点预览、分支回落、确定性码、强制/AI 选择、无可用项/未知项错误、选项快照与接线；EditMode `TabletopPlanCheckTests` 增 2 个选项用例，`IntriguePlanTests` 按拼点终局更新；v33–v45 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1581`；轨迹见 `verifier/runs/v45-runs.log` 与 `verifier/v45/ACCEPTANCE.md`。
- **边界**：文化演化与事件队列尚未接具体选项表（可直接复用同一引擎，不造事件库）；默认规则是通用基线尚未接入内容 JSON；D215 兵种系统顺延且另属一条线；真实 Unity COMPILE_OK/EditMode/PlayMode、整世界存档往返、WebGL、独立复核仍属 D213，EditMode 新测试尚未在 Unity 内实跑。

## D217/D218 知识分层与事件选项框架（2026-12-28）

- 用户要求：事件与事件选项按游戏设计规划，可借鉴 CK3 但不照搬其缺陷；“地图知识”拆清，人物有正式关系/纽带之外的“认识的人”（类比《鬼谷八荒》），政权人物知识归政权所有且只与特定头衔/官职挂接；事件/选项复用统一 TRPG 与选项层；D215 兵种是另一条独立事项。
- 知识四层：正式关系/纽带（既有 `CharacterRelation/CharacterBond`）→ 个人认识（`CharacterAcquaintance`：双向、首末见日、次数、来源、入档；`MeetCourt` 仅君主认识配偶/官职/区划；关系写入自动补认识；与好感解耦）→ 政权人物知识（`RealmCharacterKnowledge` 按 `title:monarch/consort/office/admin` 挂接并写 `viaTitle`；显贵/初始侍从不自动入表；读档 `SyncAll`）→ 地理地图知识（`MapKnowledge` 四层位图 `Reach/Route/Settlement/Political`；旧 API 固定 Reach，旧档只恢复 Reach）。
- 事件框架：`Simulation.Events` 的 `EventDefinition/EventDirector/EventCatalog` + `GameWorld.ChoiceEvents`（每日 `choice_events.daily` priority 31、每政权 ≥30 日、待决上限 12/政权 3、高优先级替换、过期不自动结算、冷却/一次标记/历史 64、确定性 RNG、玩家/AI 共用 `TabletopChoiceEngine`、效果按 resultCode/`*` 白名单收集）；Base `Events/Events.json` 4 个种子事件；`SaveData.choiceEvents` 入档；设计文档 `docs/plan-v3/D217_KNOWLEDGE_AND_EVENTS_DESIGN.md`。
- 验收：v46 Debug/Release `KNOWLEDGE_EVENT_CORE_CHECK_OK assertions=79 wiring=9`；v33–v45 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode `KnowledgeAndEventTests`。边界：事件 UI/完整事件库/事件链/外交目标未做；D215 兵种顺延；真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做（D213）。

## D219 事件链、记忆旗标与待决收件箱（2026-12-28）

- `EventConditionKind.MemoryFlagPresent/Absent` 与 `EventEffectKind.SetMemoryFlag`：记忆旗标按 `realmId|characterId|flag` 隔离（`<0` 为政权级），不写 `CharacterData`，入 `EventSystemSaveData.memoryFlags`；世界层构造事实时注入。
- `EventDefinition.scheduledOnly` 与 `EventEffectKind.ScheduleEvent`：延迟后续事件按 `dueDay` 安排（去重、上限 64、入档），每日先处理到期后续；待决队列满用 `Reschedule(day+1)` 顺延；`EventCatalog` 校验后续 id 引用。
- 收件箱只读视图：`ChoiceEventInboxItem`、`GameWorld.GetPendingChoiceEventInbox/GetRecentChoiceEventHistory/GetScheduledChoiceEvents`；选项评估与结算共用 `TabletopChoiceEngine`。
- 内容：`court.petition` 成功/全胜 → `court.petition_aftermath`（45 日后），失败 → `court.petition_rupture`（20 日后），均 `scheduledOnly+oncePerRealm`。
- 验收：v47 Debug/Release `EVENT_CHAIN_INBOX_CHECK_OK assertions=104 wiring=11`；v33–v46 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。跨政权外交目标/多目标事件链/真实 UI/Unity 验收未做；D215 兵种顺延。

## D220 跨政权/外交事件目标与目标政权事实（2026-12-28）

- `EventTargetPolicy.ForeignRuler`（他国存活君主，确定性 RNG）；`EventConditionSubject.TargetRealm` / `EventEffectSubject.TargetRealm` 支持目标政权国库、稳定、记忆旗标、知识效果（`RealmKnowledge` 将发起者记入目标政权，viaTitle 空）。
- `PendingChoiceEvent/ScheduledChoiceEvent/EventResolutionOutcome` 增 `targetRealmId`，入队推导、结算透传、延迟安排与顺延保留、捕获恢复往返；世界层 `ResolveTargetRealm` 构建目标政权事实并按到期 `targetRealmId` 重建延迟事件。
- 内容：`diplomacy.envoy_visit` 外邦使者来访（targetPolicy=7；盛情款待单检/以礼相赠/谈判拼点/拒见）；`Events.json` 共 7 个事件。
- 验收：v48 Debug/Release `FOREIGN_REALM_EVENT_CHECK_OK assertions=123 wiring=13`；v33–v47 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。外交邻接/多目标/UI/真实 Unity 未做；D215 兵种顺延。

## D221 外交关系联动与邻国/敌国目标（2026-12-28）

- `EventTargetPolicy.NeighborRuler=8`（地块四邻接政权君主）与 `HostileRuler=9`（交战政权君主），共用排序+过滤+当日 RNG 的 `PickForeignRuler`。
- `GameWorld.ChoiceEvents` 每日一次的邻接缓存 `EnsureChoiceEventNeighbors`（只扫陆地地块右/下邻双向写入，reset 清空），`BuildEventRealmFacts(targetRealm, realm)` 注入 `relationToActor/hasDiplomaticRelations/isAtWar/isNeighbor`。
- 条件 `TargetRealmRelationAtLeast/Below`、`TargetRealmAtWar`、`TargetRealmHasDiplomacy`、`TargetRealmIsNeighbor`；效果 `DiplomacyRelation/DiplomacyTrust` 调 `DiplomacyManager.ModifyRelation/ModifyTrust`。
- 内容：`diplomacy.envoy_visit` 补关系/信任效果；新增 `diplomacy.border_incident`（targetPolicy=8，邻接+关系<25 条件，联合巡查单检/遣使抗议/退让安抚/当廷对质拼点），共 8 事件。
- 验收：v49 Debug/Release `DIPLOMATIC_REALM_EVENT_CHECK_OK assertions=138 wiring=17`；v33–v48 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。多目标/多国组织/UI/真实 Unity 未做；D215 兵种顺延。

## D222 事件多目标参与者与 AllTargets 逐目标结算（2026-12-28）

- `EventDefinition.maxTargets`（默认 1，允许 0..8，0 兼容旧内容单目标）；多目标策略沿用既有候选池。
- `CollectChoiceEventTargets` 枚举并排序去重，`PickChoiceEventTargets` 用当日确定性 RNG 无放回打乱取前 N；单目标入口与 `PickForeignRuler` 兼容保留。
- `PendingChoiceEvent/EventResolutionOutcome/ChoiceEventInboxItem` 增 `targetCharacterIds/targetRealmIds`；`EventDirector.TryEnqueueMulti` 截断/去重/跳过死亡/主目标镜像，`TryEnqueue` 原签名包装，`Capture/Restore` 经 `ClonePending` 保留清单。
- `EventEffectSubject.AllTargets=4`：人物/政权类效果按去重后的目标清单逐个执行，`Chronicle/ScheduleEvent` 只执行一次；旧主体语义不变。
- 内容：新增 `diplomacy.regional_consultation`（`NeighborRuler`、`maxTargets=3`、共同立约单检/逐一遣使/以利相诱），`Events.json` 共 9 事件。
- 验收：v50 Debug/Release `MULTI_TARGET_EVENT_CHECK_OK assertions=157 wiring=20`；v46–v49 仍通过；v33–v50 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。多目标条件/多人分别检定、多目标延迟链、多国组织/UI/真实 Unity 未做；D215 兵种顺延。

## D223 多目标条件与多目标延迟链（2026-12-28）

- `EventConditionKind.TargetCountAtLeast=23`；`EventConditionEvaluator.EvaluateAll/Evaluate/EvaluateRaw` 与 `EventDirector.EvaluateWeight` 增可选 `IList<EventActorFacts> allTargets`（缺省按主目标 0/1 计），`TryEnqueueMulti` 与世界候选评估传入实际选中目标清单。
- `ScheduledChoiceEvent` 增 `targetCharacterIds/targetRealmIds`；`Schedule` 原签名保留并包装 `ScheduleMulti`（去重/最多 8 个/主目标镜像）；`Reschedule`、`Capture/Restore` 经 `CloneScheduled` 保留清单。
- 世界层 `ScheduleEvent` 效果向后续事件传播全部目标（无目标策略则清空），到期 `TryEnqueueScheduledChoiceEvent` 逐目标重建事实后 `TryEnqueueMulti`。
- 内容：`diplomacy.regional_consultation` 增 `{ kind: 23, threshold: 2 }`。
- 验收：v51 Debug/Release `MULTI_TARGET_CHAIN_CHECK_OK assertions=182 wiring=23`；v46–v50 仍通过；v33–v51 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。每目标分别检定、多国组织、UI/真实 Unity 未做；D215 兵种顺延。

## D224 限时记忆旗标与过期清理（2026-12-28）

- `EventDirector._memoryFlags` 改 `Dictionary<string,int>`（0 永久，>0 到期日）；`SetMemoryFlag(..., expiresDay=0)`、`HasMemoryFlag/GetMemoryFlags(..., currentDay=-1)` 按日过滤、`GetMemoryFlagExpiry`、`ExpireMemoryFlags(day)` 清理过期旗标。
- 世界层 `TickChoiceEvents` 每日 `ExpireMemoryFlags(absoluteDay)`；`SetMemoryFlag` 效果 `amount>0` 解释为持续天数并写入 `absoluteDay+duration`。
- `EventSystemSaveData` 保留 `memoryFlags` 键列表（兼容）并新增 `memoryFlagExpiries` 记录到期日；旧档按永久恢复。
- 内容：`diplomacy.border_incident` 增 `MemoryFlagAbsent(border_incident_settled)` 与 `joint_patrol` 成功写入 420 日限时旗标。
- 验收：v52 Debug/Release `TIMED_FLAG_EVENT_CHECK_OK assertions=210 wiring=26`；v46–v51 仍通过；v33–v52 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。每目标分别检定、多国组织、UI/真实 Unity 未做；D215 兵种顺延。

## D225 选项逐目标独立检定（2026-12-28）

- `EventOptionDefinition.perTargetResolution`（默认 false，校验要求 `targetPolicy != None`）；新增 `EventTargetResolutionOutcome`，`EventResolutionOutcome` 增 `perTargetResolution/targetOutcomes`。
- `EventDirector.ResolvePerTarget(instanceId, choices, day)`：目标取待决清单（空回退主目标）；校验数量一致、全部已结算、同一逐目标选项（`target_choice_count_mismatch/choice_not_resolved/option_not_found/option_not_per_target/option_mismatch`），失败保留待决；成功顶层镜像首目标，顶层 `effects` 仅收按首目标结果匹配的全局效果（`Chronicle/ScheduleEvent/Actor/Realm`），每目标 `effects` 收自身结果匹配的目标类效果；`MatchesResultCode` 支持空/`*`/相等。
- 世界层：玩家路径逐目标调用 `ResolveChoice(..., "event."+instanceId+".t"+t, choiceIndex)` 生成独立确定性检定后 `FinalizePerTargetChoiceEvent`；AI 选中逐目标选项后复用玩家路径；`ApplyPerTargetChoiceEventEffects` 先执行一次全局效果，再逐目标执行目标效果（`AllTargets` 按 `IsRealmScopedChoiceEffect` 映射 `TargetRealm/Target`）。
- 内容：`diplomacy.regional_consultation` 的 `draft_pact` 启用 `perTargetResolution`。
- 验收：v53 Debug/Release `PER_TARGET_EVENT_CHECK_OK assertions=232 wiring=29`；v46–v52 仍通过；v33–v53 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。选项预览仍只按主目标一组概率；多国组织事件、UI/真实 Unity 未做；D215 兵种顺延。

## D226 逐目标选项预览（2026-12-28）

- 新增 `TabletopChoiceTargetEvaluation`（目标人物/目标政权/isVisible/isEnabled/disabledReason/effectiveAiWeight/preview）；`TabletopChoiceEvaluation` 增 `perTargetResolution` 与 `targetPreviews`（默认 false/空）。
- `PlanCheckSystem.EvaluateChoiceForTargets(actorId, targetIds, targetRealmIds, options, optionId)`：逐目标调用 `EvaluateChoices` 取同一选项评估，目标政权同下标配对，空列表返回空，未知选项标 `option_not_found`。
- `GameWorld.EvaluatePendingChoiceEventOptions` 对逐目标选项按 `optionId` 对齐填充 `targetPreviews`（目标清单取待决实例 `targetCharacterIds/targetRealmIds`，空回退主目标）；`GetPendingChoiceEventInbox` 的选项自动携带逐目标预览。
- 验收：v54 Debug/Release `PER_TARGET_PREVIEW_CHECK_OK assertions=57 wiring=8`；v45 仍 `47/4`；v33–v54 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。逐目标 AI 选择仍按主目标预览；UI 控件、多国组织事件、真实 Unity 未做；D215 兵种顺延。

## D227 盟友目标策略与同盟事件（2026-12-28）

- `EventTargetPolicy.AllyRuler=10`、`EventConditionKind.TargetRealmAllied=24`、`EventRealmFacts.isAlliedWithActor`；条件评估读取目标政权同盟事实（缺失不成立、支持 negate）。
- 世界层 `BuildEventRealmFacts` 从 `DiplomacyManager.GetAlliancesOfRealm` 检查 `isActive && !IsExpired(CurrentDay)` 判定有效同盟；`CollectChoiceEventTargets` 新增 `AllyRuler` 分支枚举有效同盟对方政权并交 `CollectForeignRulers`。
- 内容：`diplomacy.alliance_council`（`targetPolicy=10`、`maxTargets=3`、条件 `kind=24/18/11/15`，选项 `renew_oath/exchange_gifts/decline_council`，多目标 `AllTargets` 效果，共 10 事件）。
- 验收：v55 Debug/Release `ALLIED_REALM_EVENT_CHECK_OK assertions=244 wiring=32`；v46–v54 仍通过；v33–v55 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。独立多国组织/议会模型、UI/真实 Unity 未做；D215 兵种顺延。

## D228 事件外交动作效果（2026-12-28）

- 新增 `EventEffectKind.DiplomacyEmbassy=14`（`DiplomacyManager.EstablishEmbassy`）与 `EventEffectKind.DiplomacyAlliance=15`（`ProposeAlliance(..., AllianceType.DefensiveAlliance)`）；两者纳入 `IsRealmScopedChoiceEffect`，按目标政权归属并在外交管理器存在、双方政权合法不同时执行。
- 内容：`diplomacy.embassy_mission`（遣使通好：未建交且非战争；互设使馆/设馆赠礼/婉言送客）与 `diplomacy.pact_negotiation`（同盟谈判：已建交、非战争、关系≥30；缔结防御同盟/以礼固交/暂且观望），共 12 事件。
- 验收：v56 Debug/Release `DIPLOMATIC_ACTION_EVENT_CHECK_OK assertions=252 wiring=34`；v46–v55 仍通过；v33–v56 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。`DiplomacyAlliance` 固定防御同盟、未做宣战/计划联动、多国组织/议会、UI/真实 Unity 未做；D215 兵种顺延。

## D229 同盟类型参数化与解除同盟效果（2026-12-30）

- `DiplomacyAlliance(15)` 按 `detail` 支持 `non_aggression/defensive/offensive/total/faction`（空/未知回落 defensive）；新增 `DiplomacyBreakAlliance=16`（同类型键，`detail="all"` 依次解除五类）；两者纳入 `IsRealmScopedChoiceEffect`。
- 世界层 `ResolveAllianceEventType`；`ApplySingleChoiceEventEffect` 调 `ProposeAlliance`/`BreakAlliance`，限定外交管理器存在且双方政权合法不同。
- 内容：`diplomacy.pact_negotiation.sign_pact` 显式 `detail:"defensive"`；新增 `diplomacy.faction_summit`（关系≥80、`detail:"faction"`）与 `diplomacy.alliance_crisis`（同盟且关系<50、`detail:"all"`），共 14 事件。
- 验收：v57 Debug/Release `ALLIANCE_TYPE_ACTION_EVENT_CHECK_OK assertions=259 wiring=36`；v46–v56 仍通过；v33–v57 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。选项可见性未预检运行时同盟门槛；宣战/计划联动、多国组织/议会、UI/真实 Unity 未做；D215 兵种顺延。

## D230 外交动作选项运行时门槛预检（2026-12-30）

- 新增 `AllianceTypeKeys`（五种类型键与反向解析，`All="all"` 仅解除专用）；`DiplomacyManager.GetAllianceRelationRequirement` 提取公开并与 `ProposeAlliance` 共用；`EventRealmFacts.activeAllianceTypes` 由 `BuildEventRealmFacts` 按有效未过期同盟填充；`ResolveAllianceEventType` 委托 `AllianceTypeKeys`。
- 世界层 `EvaluatePendingChoiceEventOptions` 增 `ApplyDiplomaticActionOptionAvailability`：对含使馆/同盟/解除同盟效果的选项逐目标构造政权事实并预检，原因码 `invalid_target_realm/already_has_diplomacy/at_war/relation_too_low/alliance_exists/no_such_alliance`；非逐目标看主目标，逐目标任一目标不满足即禁用整项并标注 `targetPreviews[t]`；不覆盖既有角色要求原因。
- 验收：v58 Debug/Release `ALLIANCE_PRECHECK_EVENT_CHECK_OK assertions=265 wiring=39`；v46–v57 仍通过；v33–v58 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。未按 resultCode 区分成功分支效果；宣战/计划联动、多国组织/议会、UI/真实 Unity 未做；D215 兵种顺延。

## D231 宣战事件效果与边境最后通牒（2026-12-30）

- 新增 `EventEffectKind.DiplomacyWar=17`（`DeclareWar`，detail 为宣战理由）、`EventConditionKind.TargetRealmHasTruce=25`、`EventRealmFacts.isTruceActive`；`BuildEventRealmFacts` 按 `truceUntilDay/CurrentDay` 填充停战事实；条件缺失不成立、支持 negate。
- `DiplomacyWar` 纳入 `IsRealmScopedChoiceEffect` 与外交动作预检（`already_at_war/truce_active`）；`ApplySingleChoiceEventEffect` 调 `DeclareWar`，限定外交管理器存在且双方政权合法不同。
- 内容：`diplomacy.border_ultimatum`（`NeighborRuler`、关系<20、非战争、无停战；`issue_ultimatum` 军事单检成功宣战、`hold_back`），共 15 事件。
- 验收：v59 Debug/Release `WAR_ULTIMATUM_EVENT_CHECK_OK assertions=278 wiring=41`；v46–v58 仍通过；v33–v59 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。未走战争正当性/战争目标/计划联动；多国组织/议会、UI/真实 Unity 未做；D215 兵种顺延。

## D232 多国组织模型与组织议事事件（2026-12-30）

- 新增 `DiplomaticOrganization/Member` 与 `DiplomaticOrganizationManager`（创建/加入/退出/解散/查询/`HasSharedOrganization`/`Capture Restore Clear`）；`GameWorld.Organizations` 与存档 `diplomaticOrganizations` 接入。
- 事件：`EventRealmFacts.organizationIds`（`BuildEventRealmFacts` 按管理器填充）、`EventConditionKind.TargetRealmSharesOrganization=26`（共享活跃组织，缺失/空不成立，支持 negate）、`EventTargetPolicy.OrganizationMemberRuler=11`（同组织其它政权执政者）。
- 内容：`diplomacy.organization_council`（`targetPolicy=11`、共享组织条件、`propose_motion` 社交单检、`listen` 确定性），共 16 事件，无现实专名。
- 验收：v60 Debug/Release `ORGANIZATION_EVENT_CHECK_OK assertions=319 wiring=43`；v46–v59 仍通过；v33–v60 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。基础玩法/AI 建组织、投票/等级规则、UI/真实 Unity 未做；D215 兵种顺延。

## D233 组织创设事件效果与共议组建事件（2026-12-31）

- 新增 `EventEffectKind.OrganizationFound=18`（detail `"kind|name"`，`ParseOrganizationEffectDetail` 解析），世界层创建组织并 `AddMember(targetRealm)`；纳入 `IsRealmScopedChoiceEffect`；外交动作预检新增 `organization_exists` 并传入行动方组织 id 集合。
- 内容：`diplomacy.organization_proposal`（`ForeignRuler`、关系≥20、`TargetRealmSharesOrganization` 取反；`found_organization` 成功 `kind:18 detail:"council|共议组织"`、`not_now`），共 17 事件，与 `diplomacy.organization_council` 成链。
- 验收：v61 Debug/Release `ORGANIZATION_FOUND_EVENT_CHECK_OK assertions=329 wiring=44`；v46–v60 仍通过；v33–v61 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。AI 独立组织决策、组织退出/解散玩法、议事规则、UI/真实 Unity 未做；D215 兵种顺延。

## D234 组织退出/解散效果与组织生命周期事件（2026-12-31）

- `DiplomaticOrganizationManager.GetSharedOrganizationIds`；新增 `OrganizationLeave=19`、`OrganizationDissolve=20`（detail 按 kindKey 过滤），世界层 `FindSharedOrganizations` + `RemoveMember`/`DissolveOrganization`；预检新增 `no_shared_organization`/`not_organization_leader`。
- 内容：`diplomacy.organization_withdrawal`、`diplomacy.organization_crisis`（共 19 事件），与 D232/D233 构成「组建→议事→退出/解散」闭环。
- 验收：v62 Debug/Release `ORGANIZATION_LIFECYCLE_EVENT_CHECK_OK assertions=345 wiring=45`；v46–v61 仍通过；v33–v62 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。组织投票/等级/领导权规则、AI 独立决策、组织-同盟/战争联动、UI/真实 Unity 未做；D215 兵种顺延。

## D235 组织领导权移交与推举领袖事件（2026-12-31）

- `DiplomaticOrganizationManager.SetLeaderRealm`（活跃组织 + 活跃成员）；新增 `OrganizationTransferLeadership=21`（detail 按 kindKey 过滤，世界层仅移交行动方领导的组织，预检沿用 `not_organization_leader`）。
- 内容：`diplomacy.organization_leadership`（`nominate_successor/remain_leader`，共 20 事件）。
- 验收：v63 Debug/Release `ORGANIZATION_LEADERSHIP_EVENT_CHECK_OK assertions=360 wiring=46`；v46–v62 仍通过；v33–v63 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。组织投票/弹劾/等级席位、AI 独立领导决策、组织-同盟/战争联动、UI/真实 Unity 未做；D215 兵种顺延。

## D236 组织领导权争夺与组织内领导权之争事件（2026-12-31）

- 新增 `OrganizationSeizeLeadership=22`（detail 按 kindKey 过滤，世界层仅对目标政权领导的共享组织调用 `SetLeaderRealm(id, actorRealm)`）；预检新增 `target_not_organization_leader`。
- 内容：`diplomacy.organization_challenge`（`challenge_leadership` Contest 社交 vs 社交 `winsNeeded=2`，胜 `kind:22` + 关系 -6 + 威望 +2；败关系 -4/威望 -2/压力 +2；`bide_time`），共 21 事件。
- 验收：v64 Debug/Release `ORGANIZATION_CHALLENGE_EVENT_CHECK_OK assertions=370 wiring=47`；v46–v63 仍通过；v33–v64 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。组织投票/表决/竞选/席位等级/弹劾、AI 独立夺权决策、组织-同盟/战争联动、UI/真实 Unity 未做；D215 兵种顺延。

## D237 组织成员角色与组织内授职事件（2026-12-31）

- 管理器新增 `SetMemberRole/GetMemberRole/GetMemberRealmIdsByRole`（活跃组织+活跃成员；按角色忽略大小写去重排序）。
- 新增 `OrganizationAppointRole=23`（detail `"kindKey|roleKey"`，空 kindKey 不限；世界层仅行动方领导时 `SetMemberRole`）；预检 `missing_role_key`/`not_organization_leader`/`invalid_target_realm`。
- 内容：`diplomacy.organization_appointment`（`appoint_chair/appoint_observer/decline_appointment`，共 22 事件）。
- 验收：v65 Debug/Release `ORGANIZATION_ROLE_EVENT_CHECK_OK assertions=388 wiring=48`；v46–v64 仍通过；v33–v65 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。角色权限语义/表决/弹劾/席位等级、AI 独立授职、组织-同盟/战争联动、UI/真实 Unity 未做；D215 兵种顺延。

## D238 组织角色事件条件与与主席议事事件（2026-12-31）

- `EventRealmFacts.organizationRoles`（orgId→角色集合）由 `BuildEventRealmFacts` 填充；新增 `TargetRealmHasOrganizationRole=27`（共享活跃组织内指定角色，去空白忽略大小写，空/非共有/缺映射不成立，支持 negate）。
- 内容：`diplomacy.organization_chair_consultation`（`kind:27 id:"chair"`；`consult_chair/bypass_chair`，共 23 事件），衔接 D237 授职角色键。
- 验收：v66 Debug/Release `ORGANIZATION_ROLE_CONDITION_EVENT_CHECK_OK assertions=403 wiring=49`；v46–v65 仍通过；v33–v66 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。角色权限语义/投票/弹劾/竞选/席位等级、AI 独立决策、组织-同盟/战争联动、UI/真实 Unity 未做；D215 兵种顺延。

## D239 组织表决权重、动议核算与权重调整事件（2026-12-31）

- 模型：`DiplomaticOrganizationMember.votingWeight`（默认 1，快照保留）、`OrganizationVoteResult`；管理器 `SetMemberVotingWeight/GetMemberVotingWeight/GetTotalVotingWeight/TallyMotion`（简单多数；弃权计总权重不计胜负；平票不通过；重叠票按赞成）。
- 效果：`OrganizationSetVotingWeight=24`（detail `"kindKey|weight"`，世界层仅行动方领导时设置）；预检新增 `invalid_voting_weight`。
- 内容：`diplomacy.organization_weighting`（`increase_weight` `|2`、`reduce_weight` `|0.5`、`keep_weights`，共 24 事件）。
- 验收：v67 Debug/Release `ORGANIZATION_VOTING_EVENT_CHECK_OK assertions=428 wiring=50`；v46–v66 仍通过；v33–v67 全过；A2 `files=15 asmdefs=19 guids=1591`；EditMode 增 1 例。投票/弹劾/竞选流程、法定人数/超级多数/席位等级、AI 独立决策、组织-同盟/战争联动、UI/真实 Unity 未做；D215 兵种顺延。

## D240 持续事态与进度钟核心（2026-12-31）

- 依大宪章原则5（反抽象数值驱动）与原则11（过程优先），事件系统从“一次性弹窗+数值”转向“持续事态（进度钟）”载体：`SituationDefinition` 定义 min/max/start/dailyDrift/升序 stages；`EventSituationDirector` 提供按政权启动、Adjust 推进/反推、Tick 按日漂移、阶段阈值一次性触发、到 max 解决/到 min 失败、Capture/Restore 快照；全部确定性，Tick 仅遍历活跃事态。
- 设计对照：CK3 事件与行动脱节的批评、Blades in the Dark 双向 progress clock、Stellaris Situation 阶段与两端结算、EU4 Disaster 起止条件、Civ7 叙事标签。设计文档 `docs/plan-v3/D240_EVENT_SITUATION_DESIGN.md`。
- 验证：`verifier/v68` Debug/Release `EVENT_SITUATION_CHECK_OK assertions=34 wiring=3`；v33–v68 全过；A2 正常；EditMode 增 `EventSituation_ProgressClockStagesResolveAndFail`。
- 未做：Situations.json 目录与 Mod 覆盖、GameWorld 每日推进与阶段事件入队、SituationStart/Adjust 事件效果、Approach 应对方式、EventSystemSaveData.situations、UI；D215 兵种独立顺延。

## D241 持续事态目录、世界推进与存档接入（2026-12-31）

- 资料：`RESEARCH_NOTES_SYSTEM_DESIGN.md` 汇总 CK3/EU4/Stellaris/Victoria 3、历史模拟真实性研究、MDA/系统耦合/涌现叙事前沿，并明确运行时确定性、LLM 不入核心、可解释进度因素等约束。
- 实现：`SituationCatalog`（Base+Mods 覆盖、引用告警）；`Situations.json` 2 条（`court.faction_dispute`、`diplomacy.border_standoff`）；`GameWorld.EventSituations` 每日 Tick，`Stage` 经 `ChoiceEvents.Schedule` 入延迟队列；`EventSystemSaveData.situations` + `SaveSystem` Capture/Restore/Clear。
- 验证：`verifier/v69` Debug/Release `SITUATION_WORLD_CHECK_OK assertions=42 wiring=7`；v33–v69 全过；A2 正常。未做：`SituationStart/SituationAdjust` 选项效果、Approach、编年史/故事筛选、UI、真实 Unity 验收。

## D242 持续事态事件效果与预检（2026-12-31）

- `EventEffectKind.SituationStart=25`（detail=事态 id，启动行动方事态）、`SituationAdjust=26`（detail=事态 id，amount=进度变化）；均纳入行动方政权类效果，校验 detail 非空与 amount 有限。
- 选项预检：`missing_situation_id`、`unknown_situation`、`situation_already_active`、`situation_not_active`；AI 权重与玩家预览共用。
- 内容：`court.faction_tension`（开启派系争议）、`court.faction_compromise`（调停/施压/观望），共 26 事件。
- 验证：v70 Debug/Release `SITUATION_EFFECTS_CHECK_OK assertions=14 wiring=4`；v33–v70 全过；A2 正常；EditMode 增 `SituationEffects_ValidateAndDriveProgress`。
- 大宪章增 §0.6：以后所有系统须先查前沿学术资料与参考游戏、写证据笔记和设计文档、说明真实性与可玩性平衡及耦合/解耦、再实现验证。
- 未做：Approach 应对方式、事态解决/失败编年史与故事筛选、UI、真实 Unity 验收；D215 兵种独立顺延。

## D243 持续事态应对方式、漂移分解与编年史（2026-12-31）

- 资料：`RESEARCH_NOTES_SYSTEM_DESIGN.md` 第 6 节补 Stellaris Approach/tooltip、真实取舍与反馈三时刻、故事筛选意外性、透明盒模拟器、WhatIf 可检查分离。
- 核心：`SituationApproachDefinition`（漂移修正+逐日财政成本）、`SituationDriftContribution`、`SituationState.approachKey`；`SetApproach/GetActiveDrift/GetDriftBreakdown/GetActiveStates`；`Tick` 用有效漂移，快照保留应对方式。
- 世界：`SituationSetApproach=27`（`"situationId|approachKey"`，预检 `unknown_approach`）；`TickEventSituations` 逐日扣 `treasuryPerDay`，不足自动清空；Resolved/Failed 写编年史。
- 内容：两条事态各加 2 个 approach；`court.faction_compromise` 调停/施压选项追加 approach 效果。
- 验证：v71 Debug/Release `SITUATION_APPROACHES_CHECK_OK assertions=31 wiring=5`；v33–v71 全过；A2 正常。未做：Approach UI/取舍预览、结构化故事筛选器、真实 Unity 验收。

## D244 事件候选显著性评分与可审计抽取（2026-12-31）

- 资料：`RESEARCH_NOTES_SYSTEM_DESIGN.md` 第 9 节补 storylet 内容选择架构、Yarn Spinner Saliency、CK3 Dev Diary #147 事件频率/冷却/角色随机屏蔽/消息分级讨论与内容量权衡。
- 核心：新增 `EventSaliencePolicy`（窗口 180 天、每条同类历史/待决衰减 20%、上限 60%、正权重下限 1）与 `EventCandidateSelector.Score/TotalWeight/Pick/Select`，无分类不衰减、越界 roll 不选中、逐候选输出可解释评分明细。
- 世界：`GameWorld.ChoiceEvents` 增 `EventSalience` 策略与 `BuildEventCategoryRecency`，每日候选改为 `EventCandidateSelector.Score → rng.Next(totalEffectiveWeight) → Pick`；条件/冷却/一次标记/历史与效果不变。
- 验证：v72 Debug/Release `EVENT_SALIENCE_CHECK_OK assertions=31 wiring=6`；v33–v72 全过；A2 正常；EditMode 增 `EventSalience_DampensRepeatedCategoryAndExplainsSelection`。
- 未做：显著性策略写入 JSON/Mod 配置、UI 评分明细展示、特质/关系/事态加权 salience、真实 Unity 验收。

## D245 事件显著性策略配置化与分组键（2026-12-31）

- 资料：`RESEARCH_NOTES_SYSTEM_DESIGN.md` §9.3 补 CK3 Event modding 的 cooldown/weight_multiplier/random_events/同名文件覆盖。
- 核心/目录：`EventSaliencePolicy` 加 `[Serializable]/Clone/CopyFrom/Validate`；`EventDefinition.salienceGroup`；`EventCatalog.SaliencePolicy` 解析 `Events.json` 根 `saliencePolicy`（Mod 同名文件覆盖、坏配置告警保留旧值、Reset 重置默认）。
- 内容/世界：`Events.json` 默认策略 180/20/60/1，派系事件链 `court.faction` 分组；世界层首次注册同步目录策略，候选/近期/待决统计经 `GetEventSalienceKey`（salienceGroup 优先，否则 category）。
- 验证：v73 Debug/Release `EVENT_SALIENCE_CONFIG_CHECK_OK assertions=29 wiring=7`；v33–v73 全过；A2 正常；EditMode 增 `EventSaliencePolicy_ConfigCloneAndValidation`。
- 未做：Mod 只覆盖部分策略字段语义、UI 明细、特质/关系/事态加权 salience、真实 Unity 验收。

## D246 选项后果预览与检定透明化（2026-12-31）

- 资料：沿用研究笔记 §7.1–7.2（BG3 检定展示/red check 批评、D&D 有意义检定/DC/被动与团体检定、bounded accuracy 争议），增 §10 落点。
- 核心：新增 `TabletopChoiceOutcomePreview` 与 `TabletopChoicePreview.outcomePreviews`；BuildPreview 为确定选项生成 1 条、单检按 bands 生成 4 条（复用 FindBranch，无分支走 ApplyFallbackResult 保底码）、拼点生成 contest_win/contest_loss 2 条（概率 successProbability 与 1-successProbability）；结算与 RNG 不变。
- 验证：v74 Debug/Release `OUTCOME_PREVIEW_CHECK_OK assertions=39 wiring=6`；v33–v74 全过；A2 正常；EditMode 增 `TabletopChoiceOutcomePreviews_ReflectBranchesAndProbabilities`。
- 未做：UI 控件绘制、被动/团体检定、优势/劣势骰、真实 Unity 验收。

## D247 优势/劣势骰与选项/事件接线（2026-12-31）

- 资料：`RESEARCH_NOTES_SYSTEM_DESIGN.md` §11（D&D 5e/2024 优势/劣势取高/取低、不叠加与抵消规则）。
- 核心：`TabletopRollMode` + `TabletopDiceExpression.rollMode`，一次检定掷两次取高/低后只加一次 bonus（泛化 NdM），`BuildDistribution` 精确合并分布，`EffectiveDice` 保留模式。
- 接线：`TabletopChoiceOption.rollMode/targetRollMode` 与 `TabletopChoicePreview` 同名字段；单检/拼点双方各自应用并沿用现有概率/后果预览；`EventOptionDefinition` 增字段并在 `ToChoiceOption` 复制。
- 验证：v75 Debug/Release `ROLL_MODE_CHECK_OK assertions=34 wiring=5`；v33–v75 全过；A2 正常；EditMode 增 `RollMode_AdvantageDisadvantageDistributionAndRolls`。
- 未做：多来源自动抵消、事件 JSON 实际使用、被动/团体检定、真实 Unity 验收。

## D248 持续事态应对方式取舍预览（2027-01-01）

- 资料：`RESEARCH_NOTES_SYSTEM_DESIGN.md` §12 沿用 Stellaris Situation Approach 持续成本/tooltip 贡献/双向进度条证据，并拒绝虚假精确预测。
- 核心：`SituationApproachOptionPreview`/`SituationApproachPreview`；`GetApproachPreview(definitionId, realmId, realmTreasury)` 返回活跃/结束原因、effectiveDrift=base+delta、isAffordable、isCurrent、canClearApproach、daysToResolve/daysToFail（ceil 估算，方向不符 -1、已到边界 0）。
- 世界：`GameWorld.GetSituationApproachPreview(situationId, realmId)` 读 `realms[realmId].treasury` 委托核心。
- 验证：v76 Debug/Release `SITUATION_APPROACH_PREVIEW_CHECK_OK assertions=35 wiring=7`；v33–v76 全过；A2 正常；EditMode 增 `SituationApproachPreview_ReportsTradeoffsAffordabilityAndEndStates`。
- 未做：真实 UI 面板/按钮、多来源贡献与未来阶段事件估算、真实 Unity 验收。

## D249 事件通知分级（2027-01-01）

- 资料：`RESEARCH_NOTES_SYSTEM_DESIGN.md` §13（CK3 Dev Diary #147 消息分级/事件频率取舍）。
- 核心：`EventMessageTier`/`EventNotificationPresentation`/`EventNotificationRules`；`EventDefinition.messageTier` 默认 standard、非法校验失败；ambient 距过期 ≤2 天升级 standard（无过期日不升级），urgent 永不降级。
- 世界：`ChoiceEventInboxItem` 增 `messageTier/notificationEscalated/notificationReason`，收件箱按当天与 `expiresDay` 填充。
- 验证：v77 Debug/Release `NOTIFICATION_TIER_CHECK_OK assertions=17 wiring=4`；v33–v77 全过；A2 正常；EditMode 增 `EventNotificationTier_DefaultsToStandardAndEscalatesExpiringAmbient`。
- 未做：UI 呈现与玩家自定义分级、真实 Unity 验收。

## D250 被动检定与团体检定（2027-01-01）

- 资料：`RESEARCH_NOTES_SYSTEM_DESIGN.md` §14（D&amp;D 被动=10+修正、优劣势±5；团体=每人各掷、至少半数；BG3 领袖代过的取舍）。
- 核心：`TabletopCheckRules.passiveBase/passiveAdvantageBonus`；`TabletopPassiveCheck.Evaluate`；`TabletopGroupCheck.NeededSuccesses/ComputeSuccessProbability/Resolve`（`TabletopGroupCheckResult`、逐人结果公开）。
- 验证：v78 Debug/Release `GROUP_PASSIVE_CHECK_OK assertions=20 wiring=3`；v33–v78 全过；A2 正常；EditMode 增 `PassiveAndGroupChecks_FollowHalfMajorityAndPassiveAdjustments`。
- 未做：接入事件/规划门槛、协助规则、真实 Unity 验收。

## D251 多来源优势/劣势抵消（2027-01-01）

- 资料：`RESEARCH_NOTES_SYSTEM_DESIGN.md` §15（D&amp;D 5.2.1 SRD 优势/劣势规则）。
- 核心：`TabletopRollModeSource`/`TabletopRollModeResolution`/`TabletopRollModeRules.Resolve`；任意优+任意劣=普通并 cancelled，按类别计数而非逐条折叠，保留来源 id。
- 接线：`CharacterCheckProfiles.Build/BuildFromValues` 增 `additionalRollModes` 并统一合并。
- 验证：v79 Debug/Release `ROLL_MODE_SOURCES_CHECK_OK assertions=14 wiring=2`；v33–v79 全过；A2 正常；EditMode 增 `RollModeSources_AnyAdvantageAndAnyDisadvantageCancelRegardlessOfCount`。
- 未做：特质/关系/事件来源生成器、UI 抵消说明、真实 Unity 验收。

## D252 选项层优劣势来源接线（2027-01-01）

- 资料：`RESEARCH_NOTES_SYSTEM_DESIGN.md` §16（沿用 D&amp;D 优势/劣势规则）。
- 核心：`TabletopChoiceOption.additionalRollModes`；`TabletopChoicePreview.rollModeResolution`；`BuildPreview` 统一合并并在 diceOverride 残留旧模式时重建分布；`EventOptionDefinition.additionalRollModes`（List<int> 0/1/2，校验拒绝越界，ToChoiceOption 复制）。
- 修复：D249 `[Serializable]` 特性从 `EventMessageTier` 归还给 `EventOptionDefinition`。
- 验证：v80 Debug/Release `CHOICE_ROLL_MODE_WIRING_CHECK_OK assertions=11 wiring=2`；v33–v80 全过；A2 正常；EditMode 增 `ChoiceAdditionalRollModes_CancelExplicitAdvantageAndCopyFromEventOptions`。
- 未做：特质/关系/状态来源生成器、目标侧附加来源、UI 抵消说明、真实 Unity 验收。

## D253 角色状态优劣势来源（2027-01-01）

- 资料：`RESEARCH_NOTES_SYSTEM_DESIGN.md` §17（D&amp;D 5e 力竭检定劣势；按七维拆身体/心智，拒绝全班起罚与综合属性双重惩罚）。
- 核心：`CharacterConditionRollSourceInput/Policy`（阈值 30/60 可配）；`CharacterConditionRollSources.BuildSources/Resolve`：`condition_low_health`（Prowess/Command）、`condition_high_stress`（Social/Charm/Management/Conspiracy/Scholarship），Overall/Rule/Military 不自动追加，仅劣势。
- 验证：v81 Debug/Release `CONDITION_ROLL_SOURCES_CHECK_OK assertions=18 wiring=1`；v33–v81 全过；A2 正常；EditMode 增 `ConditionRollSources_LowHealthHitsPhysicalAndHighStressHitsMentalOnly`。
- 未做：自动送入事件评估/世界层、特质/关系来源、优势来源、UI 展示、真实 Unity 验收。

## D254 属性层校准：12 项基本能力（2027-01-01）

- 盘点：`BasicAbilities` 12 项基本能力 + 四组合成；`SpecialtyDerivation` 6 项专长派生；旧 `TabletopAttribute` 被 JSON 数字引用不可重排。
- 核心：`TabletopBasicAbility`（12）/`TabletopAbilityGroup`（4）/`TabletopBasicAbilityRules.GetValue/GetGroup/GetGroupValue`；`BasicAbilityCheckProfiles.Build`（基本能力修正 + 可选专长技能值 + D251 优劣势合并 + diceOverride 清理）。
- 状态来源重载：`CharacterConditionRollSources.BuildSources/Resolve(TabletopBasicAbility, ...)`，低健康→Physique 组，高压力→Mind+Diplomacy 组，Perception 不追加。
- 验证：v82 Debug/Release `BASIC_ABILITY_LAYER_CHECK_OK assertions=28 wiring=2`；v33–v82 全过；A2 正常；EditMode 增 `BasicAbilityCheckProfiles_UseRefinedTwelveAbilitiesAndGroupConditionSources`。
- 未做：事件/规划 JSON 迁移到基本能力字段、TabletopCheck 旧注释修正、真实 Unity 验收。

## D255 属性体系全面迁移（2027-01-02）

- 设计：主属性=12 项基本能力/四组均值/总体均值；技能=专长派生值+通用技能；旧 TabletopAttribute 仅兼容映射（Prowess→力量+武艺、Social→辩才+社交、Military→逻辑+军事、Management→逻辑+管理、Conspiracy→洞察+阴谋、Scholarship→记忆+学术、Charm→魅力、Overall→全均值、Rule→逻辑+管理、Command→逻辑+军事）。
- 核心：`TabletopAbilitySelection.cs`、`BasicAbilityCheckProfiles.BuildFromValues`、`TabletopChoice.cs` 富快照新路径与旧快照回退、`EventDefinition/EventDirector/GameWorld.ChoiceEvents/PlanCheckSystem` 新字段与填充。
- 内容：Events.json 22 选项+2 条件补 basicAttribute/specialtySkill（保留旧 attribute）。
- 验证：v83 Debug/Release `BASIC_ATTRIBUTE_MIGRATION_CHECK_OK assertions=19 wiring=2`；v33–v83 全过（修正回归脚本退出码捕获）；A2 正常；EditMode 增 `ChoiceEngine_MigratesLegacyAttributesToBasicAbilitiesAndSpecialties`。
- 未做：规划条件/ResearchPlan/IntriguePlan 硬编码旧属性入口、TabletopCheck 旧注释、真实 Unity 验收。

## D256 属性迁移收尾与专长细化接入（2027-01-02）

- 迁移收尾：`TabletopChoiceRequirement` 新增 `BasicAttributeAtLeast/Below`、`AbilityGroupAtLeast/Below`、`SpecialtyAtLeast/Below`、`SpecialtyPracticeAtLeast/Below`、`PerkUnlocked`（kind 4–12）；旧 `AttributeAtLeast/Below` 在新快照下按映射优先比较专长值，旧快照仍回退旧数组。
- 专长细化：快照/事件事实增 `specialtyPractice[6]` 与 `unlockedPerks`；事件条件增 28–36（含 `PerkUnlocked=36` 与 `SpecialtyPracticeAtLeast/Below`）；专精节点保持解锁动词/战术而非平铺加成。
- 规划：`PlanCheckSystem` 增基本能力重载（`BuildProfile/ResolveSingle/CharacterContestRequest`），研究突破/学习改 `Memory+Scholarship`，密谋收网选项与对手显式 `insight+conspiracy`；`TabletopChoicePreview` 记录 `actorAbilitySource/targetAbilitySource`。
- 验证：v84 Debug/Release `ATTRIBUTE_COMPLETION_CHECK_OK assertions=59 wiring=10`；EditMode `ChoiceRequirements_UseBasicAbilitySpecialtyPracticeAndUnlockedPerk`；全量 Debug/Release 与 A2。
- 未做：真实 Unity 验收（D213 收口）、D215 兵种改进、状态来源自动并入选项 `additionalRollModes`。

## D257 专长技能树层（19 棵子专长树）（2027-01-02）

- 技能树：六专精下 19 棵树（社交=外务/人际/家庭；阴谋=密谋/威吓/操纵/煽动；军事=统御/军略/后勤；管理=财政/建设/行政；学识=医学/技艺/义理/文学；勇武=战斗/生存），树名/职责按 2026-09-13 设计记录，不编造具体招式节点。
- 契约：`SpecialtySkillType`（token/父映射/显示名/职责）；`specialtySkill` 合法名=6 父专精+19 树；树检定/门槛/实践沿用父专长值；`TabletopChoicePreview.actorSpecialtySkill/targetSpecialtySkill` 记录命中树。
- 专精节点：`SpecialtyPerkDef.specialtySkill` 归属树，`SpecialtyPerkCatalog.ForSpecialtySkill` 过滤，`SpecialtyPerkSystem.TryUnlockTree` 按树扫描；初始化校验父专精匹配，不匹配退回父专精归类；`SpecialtyPerks.json` 8 节点补树归属。
- 验证：v85 Debug/Release `SPECIALTY_TREE_CHECK_OK assertions=32 wiring=4`；35 个旧验证器补 `SpecialtySkillType.cs` 依赖；EditMode 新增 2 例；全量 Debug/Release 与 A2 通过。
- 未做：树级独立实践/存档列、UI 展示、Events.json 旧内容改写、真实 Unity 验收、D215 兵种改进。

## D213 收口仍未完成

真实 Unity COMPILE_OK / EditMode / PlayMode、整世界存档往返、WebGL 构建冒烟、独立复核仍在 D214–D216 之后；不得用 core verifier 全绿替代上述验收。

> 2027-01-02 **D261（已完成核心验证）**：军队特质/修正（长期+短期）与专门兵种特化——保持人口块编制，`Army.traitIds`（长期槽 3、专门兵种特化槽 1）与 `Army.temporaryModifiers`（短期槽 8、`remainingDays` 逐日倒计时、同 id 刷新取 max）；`ArmyModifierRules` + `ArmyModifierCatalog` + `Base/Unit/ArmyModifiers.json` 5 条（山地战专精/协同战法/强行军/士气高涨/营中疫病），地形覆盖替换基础，战力/速度/补给 ±40% 封顶；接入 `Army` 战力/日结补给/行军、`ArmySaveData`、`ContentDefinitionIndex`；Laethis 文化 1.15 × 山地 1.25 = 1.4375、平原 1.035 证明文化全域小加成与军队特化分层相乘；v89 Debug/Release `ARMY_MODIFIER_CHECK_OK assertions=153`，v86/v87/v88 回归、全量 130 项 exit=0、A2 `guids=1600`；文档 `docs/plan-v3/D261_ARMY_MODIFIERS_AND_SPECIALIZATION.md`、研究笔记 §25。**仍顺延**：特质/修正获取与移除的事件/决议/训练/UI/AI/成本冷却/本地化，团营级下沉（保持人口块），维护费/补员/组织恢复影响，海战特质与真实 Unity 验收。
> 2027-01-02 **D262（已完成核心验证）**：军务修正体系全地形长短期——术语改为军务修正/常设教范（Doctrine）/临时军况（Condition），`Army.doctrineIds`/`conditions`、`ArmySaveData` 旧字段回退；`Base/Unit/ArmyModifiers.json` 23 条（Plain/Forest/Mountain/River/Wetland/Desert/Fortress/Amphibious 各 1 专精+1 适应，4 通用教范，3 通用军况）；地形专精偏好地形强加成/离地形基础代价、地形适应 14 天仅偏好地形生效；教范槽 3（地形专精 1）、军况槽 8（地形适应 1）、同 id 刷新取 max、逐日到期、三项 ±40% 封顶；成本 120/80/30、训练门槛 40/30、国库扣款 API；`ScoreModifier`/`RecommendDoctrine`/`RecommendCondition`/`Describe`；`GetTerrainTacticType` 补 River/Amphibious；v90 Debug/Release `ARMY_DOCTRINE_CHECK_OK assertions=654`、v89 迁移 235、v86/v87/v88 回归、全量 132 项 exit=0、A2 `guids=1600`；文档 `docs/plan-v3/D262_ARMY_MODIFIER_SYSTEM.md`、研究笔记 §26。**仍顺延**：UI/本地化/事件军队目标接线、AIController 军队行动循环、维护费/补员/组织恢复、海战/海军、战斗荣誉获取、真实 Unity EditMode/PlayMode/整世界存档验收；团/营编制按用户要求不做。
> 2027-01-02 **D263（已完成核心验证）**：地形类别映射 + 冰冻圈 + 地质变迁第一步——删除旧 `TerrainTacticType`，`GameEnums.TerrainCategory` 9 类（Plain/Forest/Mountain/River/Wetland/Desert/Hill/Cold/Coast）全映射 92 条 `Biomes.json`（21/10/5/0/9/11/6/7/23，River 为水文覆盖），`Classify` 优先级 不存在→Plain / 非陆地→Coast / isRiver→River / 覆盖→群系；`ArmyModifierContext { Field, Fortified }`，`IsFortified` = buildingLevels[3]>0；要塞不再当地形：`ArmyModifiers.json` 27 条（9 专精+9 适应+4 通用教范+3 通用军况+2 攻坚情境），`fortress_*→siege_*`、删 `amphibious_*`、补 hill/cold/coast；`CryosphereRules` 河/湖/海冰点（−2.5/−0.5/−1.8℃）、0–1 冰盖与陆地积雪，`PlanetClimateSimulator` 逐季接入、`SeaLandGenerator` 区分内陆湖、`RiverAvulsion` 重置季节状态、`TerrainConditions/TransportUnit/BarrierSystem` 接冰面/冻河；`GeologicalChangeRules`+`GeologicalDynamics.ApplyEpoch` 完成 P7.5 百年陆地高程演化第一步与 `geology.epoch.century` 气候脏块调度；v91 Debug/Release `TERRAIN_DYNAMICS_CHECK_OK assertions=2493`，v90 815、v89 263、v88 194、v87 290、v86 193，全量 134 项 exit=0、A2 `guids=1604`；文档 `docs/plan-v3/D263_TERRAIN_CATEGORY_BIOME_MAPPING_CRYO_GEOLOGY.md`、研究笔记 §27。**仍顺延**：P7.5 海平面/板块漂移/造山带/气候带迁移/解冻滞留损失、`PathfindingSystem` 冰面接线、真实 Unity EditMode/PlayMode/整世界存档验收。
> 2027-01-02 **D264/D265（规划 + 季节气候第一步）**：D264 `D264_VERTICAL_LAYERS_HEIGHT_PARAMETER_PLAN.md` 纯规划——修 `elevation01` 双口径（真值 `surfaceElevationMeters` + `SurfaceHeightModel` + 6.5℃/km），地下/天空各最多 3 层（默认 0、稀疏分块、显式连接器），生成/侵蚀（m=0.5、隐式 stream power）/板块（欧拉极）/气候/海平面参数基线与性能预算；D265 `SeasonalClimateRules` + `KoppenClimate` 31 + `AridityZone` 5 + `TileData` 6 字段 + `PlanetClimateSimulator` 接入，v92 2623 断言、全量 68 验证器×2=136 项、A2 `guids=1606`（`verifier/runs/v92-runs.log`）；仍顺延：高度真值落地、垂直层数据/渲染、板块运动、月度能量平衡、海平面变化、农业/UI/RPG 消费端、真实 Unity 验收。
>
> 2027-01-02 **D266/D264 补充**：控制台核心框架落地（`Core.Contracts/Console`，v93 310 断言）；D264 按用户拍板更新——地下改为通道+大型空洞（`CavernNode`+`TunnelEdge`），天空以浮空岛为主、飞行物为高级选项（默认关闭），垂直尺度由世界参数推导（`VerticalScaleProfile`），地质演化默认 `Epoch` + 开局可选 `Static/Dynamic`，开局设置字段规划（`NewGameRequestDto`/`WorldSetupOptions`/`MainMenuUI`），控制台独立接入；实现仍待 P1/P4。
