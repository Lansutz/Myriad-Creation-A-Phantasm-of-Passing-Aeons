# DECISIONS — 计划 v3（系统总纲）

> 记录本轮的方案取舍与被否方案，避免走回头路。每条：候选 → 取舍 → 依据。

## D1 方案级抉择（开工前，一次给 3 案）

| 案 | 做法 | 优点 | 缺点 | 裁决 |
|---|---|---|---|---|
| A 保守：增量补丁式 | 沿用 `docs/plan-v3` 思路，逐系统补"缺口清单"，总纲只做目录 | 改动小，几天可见效 | 继续养 47 份冲突文档；读者仍需自己裁决冲突 | ✗ 否 |
| B 折中：先代码摸底再写计划 | 只读审计八大域 → 用代码事实合成新总纲 → 旧文档处置表 | 事实扎实、可执行；不写代码，风险低 | 审计成本高（8 域并行） | ✓ **采纳** |
| C 激进：推倒重来 | 删掉 docs/design 全部计划，从零写新设计书 | 文档债一次性清零 | 现有内容/决策大量丢失；无法验证；用户未授权删档 | ✗ 否（但保留"归档"作为软化版） |

- 采纳 B，理由：项目已有 1025 个 .cs 与 21 个内容域，真正的信息在代码里；文档债的根因是"计划先于事实"，解法只能是"先事实后计划"。
- C 的合理内核（文档债清零）被吸收为 M3 的**处置表 + 已定案归档**，不物理删除。

## D2 判定口径（防"过度宣称"）

- 一个系统算"**在跑**"必须同时满足三件：① 在主循环有 tick（`GameWorld.Simulation.cs` 注册）或被真实调用链驱动；② 有玩家入口（UI 面板/命令/按钮）**或**有 AI/规则自动驱动；③ 状态入档（`SaveSystem` 往返）。
- 只满足 ① 而缺 ② ③ → 记"**半跑（缺入口/缺存档）**"；只有数据结构无调用者 → 记"**空转**"；连数据都没有 → 记"**不存在**"。
- 依据：法律/革新审计已证明"有数据结构 + 有测试"≠ 可用；测试甚至能全绿而功能恒被 `null` 短路。

## D3 交付物形态

- 主产物是**一份**总纲 `docs/plan-v3/SYSTEM_MASTER_PLAN.md`，不是"N 份系统计划"。系统细节按需再裂变，但入口只有一个。
- 依据：`docs/PLAN_INDEX.md` 的初衷就是"唯一入口"，此前失败原因是计划分散在 47 份文件中。

## D4 旧文档处置策略

- 只做**处置表**（现行 / 取代 / 部分有效 / 仅语料），只有在 `PLAN_INDEX §3` 已定案的才物理移入 archive。
- 理由：批量移动不可逆风险高，且用户未授权删除；处置表已能消除"以哪份为准"的歧义。

## D5 本轮不改代码

- 理由：用户诉求是"重新规划"，改码会把"规划"与"实现"混在一轮，既无法验证也无法审查。
- 代价：总纲中每条缺口都只到"施工指令"级，不落地。下一轮以里程碑为单位施工。

## D6 人口权威单源（因 B 域审计新增）

- 事实：现存两套人口——`TileData.populationBlocks`（每日复利增长，入档）与 `SettlementData.population`（只在生成/踩踏时变，**不入档的等级**决定控制半径）。两者永不收敛（`B-settlement-population.md` §2.1/§2.4）。
- 决策：**人口块为权威**，聚落人口 = 其覆盖地块人口块的聚合派生量（只读缓存，允许重算）。理由：① 与既有决策"疾病以人口级为权威"（`TITLE_INHERITANCE_PLAN.md` §9）一致；② 地块级才承载地理差异；③ 聚合可重算，不需要新增存档字段。
- 影响：M3 必须先做这一步，否则"聚落成长"接不上真实人口；`SettlementData.population` 降级为派生属性。

## D7 法律双源合一的方向（因 D 域审计新增）

- 事实：`RealmData.laws`（`LawComposition`，被 AI/区划/继承消费）与 `RealmData.lawState`（`RealmLawState`，被玩家面板写）是两套真源，**只有下行同步**（D 域 P0-2）。
- 候选：A 以 `LawState` 为唯一真源、`LawComposition` 改为派生；B 以 `LawComposition` 为唯一真源、面板改写它；C 保持双源但补上行同步。
- 决策：**A**。理由：玩家可操作的层必须是可以被"改"的那一层；`LawComposition` 的维度/选项是"政体形态"，应由法律条目推导而非平行维护；C 只会让两个真源继续漂移。
- 影响：M5 的第一件事是"写一个 `LawState → LawComposition` 的派生器 + 对拍测试"，然后再谈新增法律。

## D8 信仰模型：文档口径 vs 代码实现（**待用户裁决，本总纲不擅自定**）

- 文档口径（`docs/PLAN_INDEX.md` §4 + `FAITH_AS_CULTURE_MODEL.md`，被列为"现行权威"）：**传统（Tradition）为主运行单位**；宗教层固定不消失；中间层可选；只借文化机制的"分裂 + 挂靠"。
- 代码实现（`E-culture-faith.md`）：**CK3 式两级** Religion(44 节点)→Succession(22)，只给 Succession 建运行时对象；8 个 Tradition 节点无运行时对象；`MiddleLayerDef` 全仓 0 命中；`ReligionCatalog` 的分裂/挂靠 7 个 API 全 0 调用。
- 两个口径不可同时成立。可选：
  - **E1 以代码为准**：承认现行实现是"宗教两级"，把 `FAITH_AS_CULTURE_MODEL.md` 降级为"未实现的设计"，M9 只做补齐（工作量小，但放弃"传统为主"的设计意图）。
  - **E2 以文档为准**：按"传统为主 + 中间层可选"重做信仰层（工作量大，需重定义 44+22 条内容与全部落点）。
  - **E3 折中**：保留 Religion→Succession 两级作为"信仰"，新增 Tradition 作为**并行**的文化运行单位（不做挂靠树），先让传统有运行时对象与分裂，再谈中间层。
- **暂定**：本总纲按 E3 排期（M9），并把选择权交回用户；在裁决前 M9 不开工。
- 影响：`FAITH_*` 相关 6 份文档的处置、M9 的工作量与 44 条宗教内容的去留都挂在这条决策上。

## D9 制度性缺口优先于新增内容（排序原则）

- 事实：内容层最厚的是革新（186 条）与群系（92 条），最薄的是种族（0）/族群（1）/语言（1）；而 43 条配方、120 条 `unlockRefs`、29 条建筑、49 条法律中的多数下游消费者不存在。
- 决策：在 M3–M6 交付前**冻结内容新增**（只修不增），把预算投在"让已有内容产生效果"上。
- 理由：现在每加一条内容，就多一条"无消费者的数据"；先修管道比灌内容更省。

## D10 反辉格史观：否决两项"缺口"（因设计宪章新增）

- 背景：`reports/innovation-audit.md` §12.2 把"Era 不构成解锁门槛"列为缺口 #10；另有"阶层应随时代推进自动升级"的隐含期待。
- 事实：`InnovationEra` 仅用于 AI 排序偏好（`AIController.cs:141-156`）；阶层由**具体革新 id** 门槛决定（`SocialClassAvailability`），与时代无关。
- 决策：**两项均不采纳**。Era 不作硬门槛、阶层不随时代自动升级——这是设计（反辉格史观 + 渐进分层），不是缺陷。
- 影响：M6 不做"时代门槛"；M9 不做"时代推进阶层"。若将来有人加，必须先推翻本条。

## D11 设计宪章作为横向验收门禁（因设计宪章新增）

- 决策：每个里程碑除工程门禁（编译/测试/五道静态门禁）外，必须至少满足其所承载设计原则的**一条可断言信号**（`DESIGN_CHARTER.md` §2）。
- 理由：本轮已证明"706 个测试全绿"与"世界会演化"无关；只有行为断言能防止"半跑"再次被当成完成。
- 影响：新增 M0.5「历史行为验收台」；四条原则的信号必须先能跑起来（哪怕断言当前失败）。

## D12 建国路径的接线位置（**2026-11-09 已撤回，被 D16 取代**）

- 原写法：接线放 M7，且"玩家在候选路径内选"（E3 折中）。
- **撤回理由（用户口径）**：国家形成是**世界生成之后自然涌现**的结果，不是菜单；`StateFormationPath` 是**事后分类**，用于描述"这个国家怎么来的"，不是给玩家/UI 的选择。
- 保留部分：接线仍必要（`FormRealmFromActor` 零调用者 ⇒ 世界永远不会出现新的国家），但触发源必须是**条件**（人口/剩余/组织能力/地理），不是玩家选择。
- 依据：`DESIGN_CHARTER.md` §0.5 规则 4。

## D16 反抽象数值驱动（宪章原则 5，最高优先级）

- 用户定义："尽可能不通过抽象的数值加成什么东西的去推动历史。"
- 决策：**数值只能作度量，不能作原因**。任何驱动力必须能回答三问：①有物质载体？②经过既有环节传导？③删掉会断链？三问不过的加成一律不得入库。
- 影响：`SYSTEM_MASTER_PLAN.md` §4.3 列出 7 处已定位的典型（建国加成 / 稳定度 Lerp / 法律乘子 / 种族常数 / 聚落财富 / 承载力 / unlockRefs），每个里程碑交付前按同一判据复审。
- 与既有决策的关系：`TITLE_INHERITANCE_PLAN.md` §10 早已写过"机制优先，分数只作度量"——本条把它提升为**全项目门禁**，不再只是头衔域的口径。

## D17 视角不是模式（撤回"三支柱"框架）

- 决策：**一个模拟、一套存档**；个人/家族/政权/世界是**观察与干预的缩放层级**，不是玩法模式，也没有"进入上帝模式"这种状态切换。
- 撤回：此前把「大战略/上帝模拟/RPG」当作三个设计支柱的写法（它会导致三套 UI 与三套状态）。
- RPG 的正确定位：**让人可指认**（属性、亲属、寿命、野心），从而让模拟更真实；人物是所有系统的共同主体。

## D18 可模组化是硬约束，不是加分项

- 决策：**规则活在数据里**（现有底座：21 域 JSON、`ContentSource` 带 priority 分层、`Mods/` 同构覆盖）；新增文明/物产/革新/法律/建筑/聚落类型**不得要求改 `.cs`**。
- 影响：`ApplyPathBonuses` 的 5-case、聚落类型/等级/升级门槛/破坏损失表（B 域 §3）都要外提为数据；`StreamingAssets/Base` 缺 Settlement/Province/Population/Building 四个目录，属于结构性缺口。

## D19 性能是设计约束（已有底座，立为门禁）

- 事实：`SimulationBudgetGovernor`（4–12ms 自适应，`MinBudgetMs=4/MaxBudgetMs=12/TargetFrameMs=16.7`）、`TickBudgeted` 超预算延后、`SimulationDirtySet` 脏键、`PopulationTick` 的 `Parallel.For` —— 说明性能优化是既定工程方向。
- 决策：任何新系统必须声明成本阶（全量 O(N)/增量 O(dirty)/事件 O(1)）与降级策略；禁止每帧全表重算。
- 现存违反：影响力叠加每帧全图 Dijkstra 且**查询路径写模拟状态**（`MapRenderer.Texture.cs:309-318` → `influenceTier`）；每季全表重写气候/群系。

## D20 系统耦合、架构解耦（用户口径，立为门禁）

- 原话："系统要耦合，但是代码和文件架构上要解耦，方便维护和优化，不至于我改一个地方，其他的地方都要大幅地改。"
- 决策：**因果链必须耦合，代码依赖必须解耦**。五条可测信号：①单一真源 ②内容改动不改代码 ③新增系统不修改既有系统（除组合根与调度注册）④替换实现只改接口引用 ⑤不跨层直接写可变字段。
- 现状判读：**程序集层做完了，内容层与状态层没做完**（用户怀疑正确）。证据与处置见总纲 §4.4（7 类耦合点：13 个 GameWorld partial、5 张硬编码内容表、5 组双真源、跨层写字段、查询写状态、场景与代码双源、静态类穿透）。
- 影响：每个里程碑交付前过五条；不合并不算完成。

## D21 生物学基底分两层：DNA（已在跑）+ 种族（群体基线，空）

- **更正**：D21 初版写"种族为空 ⇒ 所有人差异恒等于零"，**错误**。个体差异由 DNA 产生且真在跑：6 基因座（`DnaSystem.cs:24-31`）、`Inherit` 取父母等位基因 + 重组/突变（0.0075/0.015，`:226-258`）、`ComputeExpression` 表达为寿命/智/武/抗性偏移（`:263-278`）、`GenomeInstance` 入档、`DnaDefs.json` 8 条（4 才能 + 4 缺陷）。
- **种族层的实际作用**：提供**群体基线**——每个基因座的显性频率（`RaceData.GetLocusAFrequency`，缺省 0.5）、基因组/物种 id（`genome_human`/`species_human`）、智/武/抗基准（50）、寿命 75±15、冷/热/旱/湿/海拔耐受（`CalculateEnvironmentFitness`）、军事与物产偏好、变革性。
- **RaceDefs 为空的真实代价**：不是"没有个体差异"，而是**没有群体分化**——所有族群共用同一基因组定义与同一组等位频率，于是"不同物种/亚种在不同地理上分化"无法发生。
- **决策**：① 种族内容补到 ≥3 条（差异体现在等位频率/基因组/基准/耐受）；② **优先修"差异进入决策"**（`GetEffectiveStats` 只有 4 个下游，选将/立法/继承零调用）；③ 表型 `RefreshAppearance` 接线并入库；④ 修读档漂移（`DnaData` 置 null、`genome` 重随机）；⑤ `productionModifiers/consumptionModifiers` 去 `[NonSerialized]`。
- 主线仍是 M3（群体，影响人口与扩张）与 M8（个体，影响决策）。

## D22 撤回"能动性上限"提问

- 撤回理由：这不是设计参数。能否逆地理由**具体个体的构成**（种族生理 + 基因表达 + 特质 + 健康 + 处境）在具体地理下的实际结果决定。
- 影响：宪章原则 2 改为"只验因果、不设阈值"（换人换结果 / 换地理换结果 / 极端个体使分布尾部变厚）。

## D23 内容外提清单（解耦的具体施工）

| # | 现在在 C# 里的内容 | 证据 | 应外提为 |
|---|---|---|---|
| 1 | **29 个建筑定义** | `BuildingSystem.AddBuildingDef(...)` 30 处调用（id/名/类别/tier/成本/材料） | `Base/Building/Buildings.json` |
| 2 | **单位定义** | `GameWorld.Core.cs:775-786` `AddUnitDef(302, ...)` + `SetUnitRecruitCosts` | `Base/Units/Units.json` |
| 3 | **政体组件的革新门槛** | `PolityComponentInnovations`：`A1Hereditary={500}`、`B1Elected={980,500}`、`B2MilitaryCouncil={302}`、`C1Hereditary={501,952}`、`DFederal={501}`… | `Base/Laws/PolityComponents.json`（或并入 Laws.json） |
| 4 | **阶层/子类的革新门槛** | `SocialClassAvailability`：Freeholder{100,916,917,918}、Serf{952}、Merchant{701,700}、Scholar{600}+{503,504}… | `Base/Society/SocialClasses.json` |
| 5 | **革新→阶层涌现映射** | `ClassEmergenceEvents`：952→Serf、501→Tenant、701→Merchant、600→Scholar、505→DebtSlave… | 同上（与 4 同表） |
| 6 | **商品 57 条** | `GameWorld.Core.cs:601-659`（另有 `GoodsProperties.json` 29 条 → 两套来源） | `Base/Goods/Goods.json`（与现有属性表合并） |
| 7 | **灾害 12 条** | `DisasterSystem.cs:34-144` | `Base/Disaster/Disasters.json` |
| 8 | **建筑选址规则 30 条** | `BuildingAvailabilitySystem.cs:22-70` | 并入 1（建筑表） |
| 9 | **法律→革新映射** | `LawEffects.cs:390-435`（**string 键**，与 `InnovationTree` 的 int id 两套体系） | 法律条目内的 `requiredInnovationIds`（int），删 string 键 |
| 10 | **绰号 81 条** | `EpithetCatalog`（内建） | `Base/Epithet/Epithets.json` |
| 11 | **经济原型 11 条** | 代码内建 | `Base/Economy/Archetypes.json` |
| 12 | **资源-群系排除** | `GameWorld.Core.cs:733-742` | 资源定义内的 `excludeBiomes` |
| 13 | **加载体注入革新/能力缺省** | `ContentDefinitionIndex.cs:440-509`（1/1025 条革新由代码注入） | 移入内容 |

**模组可行性实测**（I 域）：新革新=纯 JSON 零代码；新种族=数据可入但须改 4 处 `raceId=0`；新建筑=必改 `BuildingSystem.cs` + `BuildingAvailabilitySystem.cs` + 枚举；新法律=**无 Mods 通路**（包白名单不含 Laws）且效果硬编码。**"加内容不改代码"目前只对革新成立。**

> 另有两个通路硬伤：① `Mods/Dna/DnaDefs.json` 被判定为包目录、实际找 `Mods/Dna/Dna/DnaDefs.json` ⇒ **现有 mod 样例永不加载**；② 包校验器 `ContentPackageValidator` 零运行时调用，14 个包域无 schema/引用校验 ⇒ 内容写错只会在运行时静默缺失。




## D13 玩家身份：`PlayerRealmId` 必须真实存在（因类型定位新增）

- 事实：`GameWorld.PlayerRealmId` 默认 −1，**全仓无赋值点**；活存档 `SaveData` 无该字段（只有 Obsolete 的 `GameSaveSystem` 存/读）；`GovernmentPanel` 用 `targetRealmId=0` 兜底到 `realms[0]`（`GovernmentPanel.cs:246-256`）；`FaithContracts.cs:103` 用 `PlayerRealmId>=0` 判国教，故该分支恒假。
- 决策：① 开局确定玩家政权（新档选项：指定/随机/上帝模式=−1）并写入 `PlayerRealmId`；② 进 M1 的存档字段；③ **移除** UI 侧"回退第一个政权"的兜底——它把"我是谁"变成了"列表第一项"；④ 上帝模式显式 `PlayerRealmId=-1`，所有"我的政权"栏位置灰。
- 理由：没有玩家身份，"大战略"只是"看着一个国家"；而且 `PlayerRealmId` 已被其它系统（国教判定、地图着色）依赖，恒 −1 会让它们静默走错分支。

## D14 世界尺度干预的边界：只改条件，不设代价层（已按原则 10 修订）

- 白名单 = 地形/高程、河道与海岸、气候带（低频）、灾害触发、人群播种与迁徙、事件注入。**禁止**：直接给金库、直接改稳定/好感、直接改战争胜负、指定某国存亡。
- **撤回**"必须带冷却或世界反噬"：反噬是凭空发明的机制，模拟里没有对应物质环节（违反原则 5），且会把干预做成"游戏技能"。
- 保留两条边界（不是代价）：① 只改条件；② 改动必须匹配时间尺度（地形/气候属长时段，天然稀少；灾害属短时段）；③ 每次干预记入编年史，改动可追溯。
- 理由：后果由已有因果链承担（抬山→降水→肥力→产出→人口→税基），改坏了世界，历史自己会惩罚。

## D34 四概念与挂载条件：信仰是定义主体，宗教/宗派/传承**按需挂**

- 用户口径（2026-11-11）："我们有信仰、宗教、宗派、传承 4 个概念。甚至**信仰本身也不一定是必挂宗教**——那些泛灵信仰总不能算是宗教吧，有些东西它没有一个统一性的组织。但是我们基本上**所有的定义都是在信仰这个层面**的，然后它其中还包括**教理部分、治理部分**等等层级。具体挂什么、要不要挂，**都取决于这个部分**。"
- 更正：此前 D29/G1 写的"faith 必挂 religion"**作废**。正确模型：
  - **`faith` 是定义主体**：教理（doctrine）、治理（polity）、礼仪（liturgy）、戒律（precept）、处分（penalty）这些**作为 faith 内部的组成部分**存在，不是挂在 religion 上；
  - **`religion` 是可选的上一层**：只有当这个信仰**形成了统一组织/制度**时才挂（基督教、佛教、道教有；泛灵、家神、地方崇拜没有）；
  - **`denomination` 是 religion 之下的宗派**：有 religion 才谈宗派；没有组织的 faith 不存在宗派；
  - **`lineage`（传承）是 faith→faith 的谱系**：独立于组织层，泛灵信仰之间也可以有传承关系；
  - **`family` 可选且最松**：只在需要"更大的宗教文明圈"时用。
- 与 CK3 的对应与超越：CK3 里 `faith` 是玩法单位、`religion` 必挂、`family` 再上一层；**它假设"信仰=有组织的宗教"**，所以泛灵只能被塞进某个 religion 里当一个 faith。我们的做法是把**组织性做成可选项**：`faith` 可以没有任何上层，照样拥有完整教理与治理（小型共同体/家户/部落层）。
- 挂载规则（替代"必挂"）：
  | 条件 | 挂什么 |
  |---|---|
  | faith 有统一组织、有跨地域的教阶/经典/礼仪体系 | 挂 `religion`（+ 可选的 `denomination`） |
  | faith 只在地方/家户/族群内部流传，无跨地域组织 | **不挂 religion**，`denomination` 也不存在；教理与治理仍在 faith 内部 |
  | 任何 faith | 可以有 `lineageFaithId`（它从哪个信仰传下来） |
- 影响：G1 的验收从"faith 必挂 religion"改为**"挂载合法"**——声明了父就必须能解析到（否则报错），未声明是合法状态（无组织信仰）；G3 的"必挂宗派"改为**"有 religion 的 faith 必须能落到一个宗派（含默认宗派），无 religion 的 faith 合法地没有宗派"**。


## D33 玩家侧入口走"授权制"（A 案）：不做微操面板，M10 口径随之改

- 冲突（总纲 V2 §5 第 3 条）：`CHARACTER_COUPLING`「保持无入口、税率不可调」 vs 旧 M10「11 项全部有入口」——方向性互相否决。用户裁决：**A 案**。
- 决策：**玩家不直接微操建造/税率/征税**，而是通过**授权**（官职/头衔/特许权）把事交给人物，再由人物按自己的 AI 执行；玩家看到的是"谁在办、办成没办成"，需要细节时**问人**（信息层）。
- 依据：项目定位是"多视角历史模拟"，不是欧陆/维多利亚式的国家意志；`CHARACTER_COUPLING` 已给出机制链（授权→代理→执行→结果→追责）与三处缺环：
  1. `RealmAuthorityResolver.cs:20-46` 只解析 HeadOfState/Regent，`AuthoritySource` 的 Office/CharterHolder/Council 未接；
  2. `ActionIds` 4 条常量只有 `DeclareWar` 被门禁使用，`AppointTitle` 零使用者 ⇒ 授予/撤职入口不存在；
  3. 人物缺 `Think/Act` 接口（只有 `IMapActorAI`），委托无法按人推进。
- 连带修改：**M10 由"11 项全部有入口"改为"授权 + 查询"**（每个可授权事项：谁能授权、谁执行、玩家看到什么、失败如何反馈）；税率保持不可直接编辑，由税吏代征 + L1 问数。
- 不做：新建 6 个操作面板。已有 22/29 个调度项无入口是**资产**（留给 NPC 执行），不是债务。


## D32 PlanType 从 10 缩到 3–4，并改成「结构语义 + 内容定义」

- 用户质疑：有些 PlanType 不该存在，别的系统就能干；要判断哪个合理。
- 判据（三问）：① 是不是**过程**（有起止/可中断/要时间）？② 有没有**自己的状态机**？③ 去掉它，别的系统能否完整承担？
- 判决：
  - **保留**：`Research`、`Construction`、`Intrigue`（须补"保密/暴露"维度）。
  - **合并**：`Engineering` → `Construction` + `scale`（同形，只是规模与中断规则不同）。
  - **暂留**：`Exploration`（依赖地图知识 S19，现在做等于空转）。
  - **删除枚举**：`Trade`（商队 + 路线在跑）、`Diplomacy`（`DiplomacyManager` 已管关系/条约/停战）、`Migration`（人口/行为体系统）、`Military`（`Warfare` 有 War/army/combat）——**这四个都不是"项目"**。
  - **仅模组**：`Custom`（本体禁用，避免把"没想清楚"塞进枚举）。
- 更彻底（推荐）：`PlanType` 改为 `Plan.kind ∈ { Process, Works, Expedition, Scheme }` + `planDefId : string`（内容决定具体活动）。**新增活动 = 加 JSON，不改枚举**（符合 D18 可模组化硬约束）。
- 影响：`PlanType` 的删除要连同创建/查询点一起清；`Engineering` 的内容迁成 `Construction` 的 `scale=large` 条目。


## D31 区块/城墙命名接**人物系统**，不接文化命名表

- 用户校正："为什么要接命名表啊，不应该是接人物系统吗"。
- 判断：对。文化命名表（`CultureRegistry.GetRandomName` + `CityNames.csv` 等）产出的是**人名/地名**的词；而"狄奥多西城墙"的语义是**"某人的墙"**——归属来自人物，不来自词表。接命名表只会得到一个"随机好听的名字"，与建造者无关，反而更假。
- 决策：`SettlementBlock.displayName` 由**建造者或当时统治者**的**本名（个人名）**生成（`SettlementBlockNaming.For(kind, ordinal, builderName)`）：
  - `builderCharacterId` 是锚点（存 id 不存名字，人物改名/身故后可重建）；
  - `builderName` = 该人物的**本名**（不是尊号、不是王朝名、不是头衔）；
  - 无建造者（自然形成/旧档）时退化为"第 N 道城墙/第 N 区"。
- **现状（重要）**：`AddBlock(...)` 的调用点目前**全在 World 内部与测试里**，Simulation 侧**没有任何生产调用**——也就是说"城墙/区块由谁建造"这条链**尚未存在**。命名规则已就绪，等建造系统落地时在调用点传 `builderName = 本名` 即可。
- 优先级（未实现，登记）：建造者本人 → 在建时的统治者 → 庇护者/机构（行会、教会）→ 序号兜底。
- 边界：`World` 层不能引用 `Simulation`，所以**解析人物名发生在调用点（Simulation）**，World 只接收字符串与 id。


## D30 存档架构对齐 CK3：扁平表 + 字符串定义键 + 加载期迁移（取代"DTO 镜像 + 枚举编码"）

- 用户口径："我们的架构是学的 CK3"。
- 对照 CK3（Jomini）四条：① 定义与实例分离（存档只存实例）；② 定义引用用**字符串 key**，不用数组下标；③ **扁平实体表 + 父指针**（层级靠 `parent=`，不是嵌套子数组）；④ 加载期迁移 + 版本号，不维护旧形状。
- 我们现状与后果：用 `int` id（宗教 100 起、群系 0 起，已踩坑）；用嵌套 `children[]`（撞 Unity 序列化深度 10，深层静默截断）；维护 `[FormerlySerializedAs]` + 双套 DTO（`SaveData` vs `GameSaveData`）。
- 决策：`Save.Contracts` **不是运行时对象的影子，而是存档文件自身的 schema**——扁平表、字符串键、父指针、显式字段清单。
- 影响：① §7 的 B 方案（枚举编码 int）**撤销**；② 区块树改扁平（`parentBlockId`），一次解决深度 10 与递归映射；③ 定义引用逐步串化（`biomeId`/`buildingDefId`/`unitTypeId` → string，老 int 只读兼容）；④ 枚举可继续留在 Simulation——DTO 用原语承载即可，`Save.Contracts` 不需要枚举。


## D29 信仰大系统：faith 为可玩单位、religion 必挂、denomination 必挂、tradition≈rite

- 用户术语体系已落 `docs/plan-v3/BELIEF_SYSTEM_MODEL.md`（三总概念 / 教理 8 词 / 制度四支 / 学派类型学 / 四问判据）。
- **关键裁决（用户口径，2026-11-09）**：
  1. **最小可玩单位是 `faith`**——玩家创立/改宗/分裂的对象是信仰共同体，不是"宗教"这个抽象体。
  2. **`religion` 必挂、不可空**（借族群"挂靠"逻辑，但宗教层**不能**可有可无）。
  3. **`denomination`（宗派）可选**——它有"管理/追认"意味，可以不存在。
  4. **`tradition` 用来替代 CK3 的 `rite`（礼仪）**，是**礼仪—传承基底**，不是"文化传统"，也不是层级容器。
- **两种装配模式（`religion.assemblyMode`，本轮最重要的新字段）**：
  - `liturgical`（自下而上，基督教型）：**地方礼仪传统先在**（罗马/高卢/莫扎拉比）→ 宗派在其上**追认/管理**；分裂多表现为"礼不改、治理分"。
  - `lineage`（自上而下，佛教型）：**传承链先定**（法脉/统绪）→ 宗派/学派从中分出；分裂多表现为"治理不改、法脉分"。
  - 若不建模这个方向，基督教与佛教会长成一模一样。
- **代码对位的重大发现**：代码里的 `Religions.json` 44 条 + 每 id 一个 `FaithSystem`，**正是 `faith` 层**（`religionId` 被直接当 `faithId` 用，`GameWorld.Core.cs:966`）。所以不是重造，而是**在 faith 上下各补一层**：上补 `religion`/`family`，下补 `denomination`/`tradition`。
- **命名冲突**：代码的 `TraditionDef` 是**文化传统**（Production/Political 类目、factors、solidification），正是用户排除的 cultural tradition；本模型的 `tradition`（≈rite）与之不同 ⇒ 代码侧改名 `CulturalTradition`，否则两套"传统"互撞。
- 修正用户原稿两处：`penalty` 拆 `penaltyKind`+`procedure`；`language` 归 `liturgy` 且只管礼仪/经典语言。
- **个人化信仰层（用户提醒，2026-11-09）**：制度层描述"群体怎么组织"，个人层描述"这个人到底信什么"。代码已有四件：`faithId`（名义归属，但创建时硬编码 0）、`piety`（**性格轴**，不是对某 faith 的虔诚）、`spiritualFulfillment`（0–100，`UpdatePiety` 按"特质 vs 该 faith 的 virtues/sins"每 tick 调）、`isSecretBeliever`（秘密信徒）。**缺四件**：私人主保 `patron`（接圣徒/圣地/神祇）、私誓 `vows[]`（带期限与违约后果）、改宗史 `conversionHistory[]`、**个体→群体聚合**（`fervor` 现在是独立浮点，不从成员 fulfillment 聚合）。
- 个人层规则：归属≠委身；只由行为更新（捐产/朝圣/守戒/庇护教士；禁止"每年 +1 虔诚"）；个体 fulfillment 分布聚合为群体热忱；高 fulfillment → 封圣/教职/动员，低 + 秘密 → 异端嫌疑/司法/继承争议；无国教时个人仍有 patron/vows/私祭。
- **CK3 1.20 实测（本机 game 目录）**：CK3 已多出 **`rite` 层**，层级是 `religion_family → religion → faith → rite`；`rite` 持有核心 **tenets** + 礼仪专属 doctrines，且有 `founder` 与 `head_of_rite`；doctrine 冲突时 **rite > faith > religion**；官方注释明确"**所有信仰机制挂在 tenet 上，不硬编码在 religion 上**"。
  ⚠ **更正（同一轮内自查）**：我此前说"个人化信条 = 创立/改革信仰时用虔诚买信条"，**错**。CK3 里这是**两套独立系统**：
  ① **`personal_tenet`（个人信条）**：角色级、可选、可传播。证据 `any_personal_tenet`（`ce3_achievements.txt:155`）、`has_personal_tenet_flag = tenet_vows_of_poverty_humble_host`（`feast.txt:916`/`coronation.txt:622`/`debate.txt:512`）、`spread_personal_tenet_intent`（`feast.txt:753/758`）。
  ② **`spiritual_fulfillment`（灵性满足）**：角色级 0–100 状态量，`MAX_SPIRITUAL_FULFILLMENT=100`；来源是**仪式性行为**（朝圣 `pilgrimage.txt:2588`、徒步 `hike.txt:110`、托钵传教、传播信条、神庙 `00_temple_buildings.txt:832`），按宗教家族分型（`has_spiritual_fulfillment_type=christian_fulfillment`），出口是**圣战 CB 档位**（`pam_wars.txt:84-119`）与朝圣成本（`pilgrimage.txt:1086`）。
  ③ 而 **faith 创建/改革**（选 tenets 付 `piety_cost`）是**第三套**，与上面两套分开。
- **我们自己的代码对位**：`spiritualFulfillment` 存在（默认 50、clamp 0–100、入档），**唯一写入** `UpdatePiety`（特质 vs 该 faith 的 virtues/sins，`CharacterManager.cs:102-118`），**唯一后果**是封圣门槛 ≥80（`CanonizationSystem.cs:42`）；**没有来源（无朝圣/仪式/传教加成）**、**没有第二出口（如圣战合法性）**；**`personal_tenet` 完全不存在**。
- 结构修正（仍然成立）：① 礼仪层挂在 **faith 之下**，不是 religion 与 denomination 之间；② `denomination` **是层级、且必挂**（11:50 更正，见下条）。
- **圣俗政治（17:10 用户口径，补第四轴）**：这里指**神圣政治 vs 世俗政治**的关系，不是 Durkheim 的 sacred/profane 分类。**"政教合一"不是布尔，是六种形态**：`sacral-kingship`（神圣王权：法老/天子/天皇）≠ `caesaropapist`（王权统教：拜占庭和谐论/沙皇/亨利八世）≠ `priestly`（祭司统治：达赖政权/伊朗/教皇国）≠ `dualist`（两权分立：Gelasius 双剑/叙任权之争）≠ `autonomous`（教权自主：逊尼乌莱马/美国式分离）≠ `embedded`（无分离：神道村落）。另需 `clergyPosition ∈ {subordinate, exempt, superior}`——同一宗教内不同集团可持不同立场（"沙门不敬王者"就是 dualist 诉求在 sacral-kingship 环境里的出现）。后果可断言：sacral-kingship 下叛乱即渎神；caesaropapist 下教产成财政工具、可催生"皇帝支持的异端"；dualist 下绝罚可削弱合法性并触发解誓/叛乱；priestly 下教法即国法。代码现状：`RealmData.stateReligionId` 无写入，五条后果一条都不成立。
- **学术辨析（16:50，见 `research/RELIGION_SCHOLARSHIP.md`）**：用前沿文献体检 S18。骨架站得住（faith 作传播/分裂单位、`lineage` 作传承〔Hervieu-Léger"记忆之链"〕、denomination 承载主流/分歧、`Patronage` 统一神祇与圣人〔P. Brown〕），但三处是**基督教语法投影**，必须补轴：① `differentiation ∈ {differentiated, embedded}`（中国式弥散宗教，C.K. Yang）——embedded 型 creed/canon 由家族/国家借用；② `exclusivity ∈ {inclusive, henotheistic, exclusive}`（Assmann 摩西区分）——把"一神教才妖魔化"从硬编码改成推导；③ `ritualFrequency`/`ritualArousal` 两浮点（Whitehouse 传播模式，跨文化实证支持连续量而非二元）——替代"多神教没有教统"的刻板。纪律：分类是 etic 标签、不驱动机制；宗教市场论与"圣人取代神"只当假设。
- **神祇与主保（15:30 用户 §4.2.2/§4.2.3；16:00 已按"先思考对不对"修正）**：① 神祇有**起源阶梯**（部落多神并存 → 部族/城邦守护神 → 万神殿；"一族一神"已否）；② 接触/征服/融合**六种结局**（消亡 / 降为下位 / 等同 interpretatio / 吸纳为主保 / 妖魔化 / 剥离神性），判定输入是制度条件，**禁止概率掷骰**；③ **主保（Patronage）是同一结构**：多神教主保神祇、一神教主保圣人、原始宗教祖先精灵；**共用的是主保授予，封圣只是一神教的程序**（术语不许越界）；④ 封圣是**四步流程**（地方崇拜→灵验→社群请愿→权威批准），代码只做了第四步阈值（`spiritualFulfillment ≥ 80`）；⑤ 神格状态与崇拜状态必须分开；⑥ 复杂度分级用同一套字段（`pantheonId=null` = 原始，有万神殿 = 多神，`denomination/magisterium` 复杂化 = 一神）。
- **11:50 更正：`denomination`（宗派）必挂，不是可选**（用户口径：不然"主流/分歧度"挂不上）。层级改为 `family → religion（必挂）→ denomination（必挂）→ faith（传播/分裂单位）`；未分裂的宗教也必须有**默认宗派**（`isDefault=true`）。宗派承载三件事：① `status ∈ {mainstream, tolerated, heterodox, condemned, extinct}`；② `divergence`（与 religion.orthodoxy 的偏离度，**可算不可填**：tenet 重叠 + 礼仪差 + 戒律差，权重入内容表）；③ `mainstreamDenominationId`（跟随人数占比/统治者支持/宗教领袖承认变化）。分裂分两种、不许混：**信分裂**产子 faith（`parentFaithId`），**宗派分裂**产子宗派（`parentDenominationId`）。
- **组织层不新建系统（05:05 用户定稿）**：所有**非独立组织**（修会/隐修会/军事修会/教团、商会/行会、兄弟会/善会、学会、秘密会社、特许公司）共用一套模型 = **实体 + 首领头衔 + 章程 + 财产 + 特许权 + dependency**；差别只在 `orgType` 与 `purposes`，不在机制。宗教四型用 `traits{cloistered,armed,apostolic,mendicant}` + 自洽规则区分；托钵不是第五类而是财产制度。
- **特许权（Privilege）= 统一对象，豁免只是其中一种**：`{grantor, grantee, kind, scope, sinceDay, expiresDay, revocable}`，`kind ∈ {exemption, monopoly, taxation, jurisdiction, arms, mint, selfElection, property, passage, toll}`。现有碎片收编：`RealmLawState.AddCharterHolder`、`ProposalAuthority.CharterHolders`、`LegalNormKind.Charter`、`LocalSuccession.CityCharter`、`TreatyClauseType.TradePrivileges`、`ContractType.Charter`、`BondType.SwornBrotherhood`。特许权是"法律的例外"，与 `LAW_LIFECYCLE.md` 共用位阶/冲突/撤销规则；被侵犯可成诉讼或战争理由。**非独立 = 不持政权头衔**（军事修会成领地政权是唯一例外，走 S16）。

- **04:50 术语定稿（覆盖所有旧写法）**：信仰侧的"谁传自谁"叫 **`lineage` 传承**，**不叫传统**。三词分家：
  - **传承 `lineage`**（信仰系统）：`faith.lineageFaithId` → 父信仰；传播分裂产子 faith（照抄文化的 `parentCultureId/childCultureIds`）。
  - **遗产 `heritage`**（文化/族群系统）：代码已有 `HeritageDef`，与信仰无关。
  - **文化传统**（文化系统）：代码 `TraditionDef`（Production/Political、`solidification`），也不是信仰的。
  - 三者代码里必须分开命名，否则互撞（现状：信仰侧**没有** `lineageFaithId`，需新增）。




- **核证修正（8/8 有来源，`research/RELIGION_FACTS_VERIFIED.md`）**：
：① 431 与 451 是**两条不同裂线**，东方教会未参加两次公议（神学定型于 484/612）⇒ `schisms[]` 需支持多条独立分裂且各带成因；② 逊尼无按立但有 **ijāza 授教许可** ⇒ `ordination.kind ∈ {sacramental, license, appointment, none}`；③ 马尔贾**非正式承认、可多位并存** ⇒ `magisterium{scope, plural}`；④ 锡克经书为"永恒古鲁" ⇒ `canon.living`；⑤ 神道由官办转民间法人 ⇒ `stateRelation` 必须是**时间序列**。


- **跨宗教结构研究（第一版）**：`docs/plan-v3/research/RELIGION_STRUCTURES.md` 用 10 种结构原型（礼仪追认 / 法脉传承 / 学者法理 / 会众契约 / 教阶修会 / 公职祭祀 / 秘密入教 / 军事教团 / 灵媒附体 / 种姓法型）× 案例，检验模型。结论：现有模型能覆盖 A–E 五型，对 F–J 需补 6 项：`authoritySource`、`succession`（含转世）、`property`、`stateRelation`、`initiation.grades[]`+`canon.esoteric`、`looseAggregate`（印度教/神道/民间信仰这类无单一信条的宗教）。
- 三条"不要硬套"：① 不假定宗教必有单一 creed；② 训导权不必依附职位（逊尼乌莱玛/犹太拉比）；③ 分裂归因按类型不同（基督教在治理、佛教在法脉、伊斯兰在继承—权威）。




## D28 关系层：物质关系是投影，契约关系是真源；先决定"读模型还是真源"

- 事实：`EntityRelation` 17 类型 + `RelationRegistry` + `RelationProjection` + `RelationEndpointValidator` + `RelationPersistencePolicy` 全在，但**生产零写入者**；`RelationProjection.Build` 唯一调用点是测试；存档捕获的是空表；没有任何系统按关系查询。
- 代码已暗示的规则（从 `isProjection` + `Capture()` 跳过投影反推）：**物质关系（领属/占领/委任/雇佣/附庸字段）= 投影，不入档可重算；契约关系（附庸契约/共治/租借/保护/朝贡/义务）= 真源，入档**。
- 决策：采纳这条切分；并**先决定关系层是"统一读模型"还是"真源"**——现存的 5 处关系存储（`suzerainId/vassalIds`、`_subordinations`、`DiplomaticRelation`、`TitleHolding`、`CharacterRelation`）意味着它已是第 6 套；若当读模型，各系统保留自己的字段，关系层只做投影 + 统一查询；若当真源，则要迁移那 5 处。
- 倾向：**读模型 + 统一查询**（改动小、可逆），并把"契约关系"作为唯一新增真源（附庸契约/共治/租借/保护/朝贡）。
- 缺口（迁入 `RELATION_LAYER.md` §5）：`obligations` 是裸字符串（无法被法律/条约引用）、无时间演化（legitimacy/stability 无 tick）、无冲突消解（同目标多 from 只靠后写覆盖）、`expiresDay` 无人读、无人际关系对位（联姻→同盟）、无 UI。
- 影响：M1 存档闭合时一并落实"投影不入档 / 契约入档"；M5（法律义务）、M7（附庸/条约）、M8（头衔/联姻）都从这里读。


## D26 法律与习惯的生命周期（用户口径 + 代码骨架）

- 用户口径：已知 → 正在推行 → 正在生效 → 已固化 → 宪法化（后者需相关革新）；无成文法时默认只有**习惯**，习惯在文化传统里；**习惯会变成法，法也会变成习惯**。
- 代码对位：`LegalNormStage` **八态已齐**（`Unknown/Known/Proposed/Pending/Active/Consolidated/Fundamentalized/Repealed`，注释写明"根本化需革新+程序+合法性"）；习惯槽位也留了——`LegalNormKind.Custom`、`LawGroupDef.fallbackLawId`、`LawDef.isFallback`、`TraditionDef.solidification/RoleGateFulfilled/upgradesFrom`。**但只有 3 个转移在跑**，其余全零读写。
- 决策（写进 `docs/plan-v3/LAW_LIFECYCLE.md`）：
  1. **四阶段语义分离**：Pending=行政（推行期/传递）、Active=执行（效果结算）、Consolidated=社会（反抗成本上升）、Fundamentalized=主权（同组普通法不可覆盖）。判据：年限 + 合规度 + 未被挑战 / 革新 + 制宪主体 + 合法性阈值。
  2. **习惯→法**三件齐备：`solidification` 达阈值 + 提出者位阶（`TraditionElevation`）+ 立法能力；生成 `normKind=Statute` 且 `source=custom`/`upgradesFrom=traditionId`。
  3. **法→习惯**：连续 Active ≥N 年且合规度 ≥X → 写回传统（solidification↑ + 编年史）；**撤销后习惯仍在**（法死习惯活）。
  4. **宪法化三前置**：革新 + **制宪主体**（君主/议会/教团）+ 合法性阈值；强行宪法化应触发合法性反噬，而不是静默成功。
- 未决：N/X 的具体数值（等数值标定）；制宪主体如何建模（可挂头衔/官职）。

## D27 法律的失效与效力（补用户模型之外的缺口）

- 失效不止"废除"：`Active → Replaced`（同组新法替代）/ `Suspended`（悬置）/ **纸面法**（合规度低于阈值 → 效果按比例衰减，而非 100% 生效）。
- 效力四轴：**层级**（上位/下位、特别法优先、后法优于前法）、**地域**（`LegalScope`：地方习惯/特许状/边疆特权）、**人格**（接 `SocialIdentityFlags`：贵族/教士/外国人豁免或另适用）、**时间**（生效延迟已有 `enactmentDays`；可加试行期/日落条款）。
- 依据：`LawDef.normKind/scope/precedence/overrides` 字段全在但 **JSON 0 次使用、无读取点**；`LegalScope` 无消费者。
- 影响：M5 施工新增 ⑤–⑧；`fundamentalizedLawIds`/`normStage`/传统固化度必须在 M1 入档，否则读档后"法又活了/习惯又没了"。


## D25 社会四维 = 阶级 / 阶层 / 身份 / 职业；需求**四轴各出**

- 口径（用户）：社会拆成 **阶级、阶层、身份、职业** 四个维度；**需求按四轴各出一套**（不选单轴、不做交叉表）。
- 代码对位（Lead 实读）：四维即 `IdentityProfile` 的四个字段——阶级 `EconomicClass`(8) / 阶层 `SocialStratum`(5) / 身份 `SocialIdentityFlags`(7 位标志) / 职业 `OccupationFlags`(14 位标志)；legacy `SocialClass`(5)、`SocialSubclass`(12) 只是映射源（`LegacyIdentityMapping`）。
- 现状：数据层已建好（`PopulationIdentity.Resolve` 四轴默认时回退 legacy；`SocietyManager.cs:153` 按阶级/阶层聚合，但 `[NonSerialized]` 不入档）；**决策层仍只用 legacy 大类**——需求按 5 大类评 8 维、分化按大类，身份/职业零判定。

### 落地形状（按"四轴各出"推导，待确认两处细节）

```
NeedAxis { Class, Stratum, Identity, Occupation }
NeedReport { axis; key; dimensions[8]; worstDimension; score }
INeedQuery.GetReports(NeedAxis) -> IReadOnlyList<NeedReport>
```

1. **归桶**：每条人口块按四轴各归一次——阶级/阶层是单值，各计 1 次；身份/职业是位标志，**按位展开并把该块人口按位数均分**（`count / bitCount`），以保持人口守恒、避免重复计。
2. **评分**：8 个需求维的公式沿用，但**权重表按轴取**（`ClassNeedWeightTable` 需要扩成四套，或改成 `(axis,key) → weights`）。
3. **政权级 unrest**：四轴各得一个"不满度"（=1−score 或 worstDimension 的缺口），再按该轴覆盖人口加权合成；轴级权重进权重表，不写死在代码里。
4. **派系**：`FactionManager` 现在直接读 `needReport.dimensions[PoliticalAccess]`，改为读"该派系所代表轴"的报告。
5. **存档**：报告是每 tick 派生量，不入档（与现状一致）。

**已确认（2026-11-09 用户"可以"）**：
1. **位标志轴的人口按位均分**（`count / bitCount`），保持人口守恒；不把 flags 组合当 key。
2. **四轴在政权 unrest 里的权重可配**，进内容表（不写死代码）。

- 影响：`ClassNeedsSystem.EvaluateClass(SocialClass)` 与 `ClassNeedWeightTable` 的签名必然改；M4（财政-阶层-稳定）与 M9 的"阶层"部分不得按 5 大类写死；M4 施工新增"四轴需求报告 + 聚合"一项。
- 验收（可断言）：① 四轴各返回一组报告，键数 = 该轴出现的取值数；② 四轴人口合计与人口块总量相等（守恒断言）；③ 改动任一轴的权重记录 → 政权 unrest 变化可复现。


## D24 偶然性不是预算（原则 9）

- 撤回"黑天鹅概率/偶然性预算"的提法：偶然来自**三层机制内部的随机源**——自然层（气候年际波动、13 类灾害，按季节修正概率）、个体层（出生等位基因组合/突变/疾病/死亡年龄）、接触层（谁遇到谁，由地理与事件决定）。
- 禁止**结果层掷骰**（直接决定战争胜负/国家存亡）；随机只发生在**条件层**。
- 与"可复现"不冲突：随机源全部由 world seed 派生。现在的反例是 `PopulationTick` 用 `Environment.TickCount` 播种（H 域），须在 M1 改掉。
- 由此确定"偶然性"的验收方式：**同一 seed 换参数 → 结果可复现地改变**；不同 seed → 分布不同但机制相同（不是靠百分比配额）。


## D15 RPG 的承载：人物为体，不新增系统（措辞已按 D17 校正）

- 决策：不建"RPG 模块"。RPG 内容 = 让人物属性/关系/心境进入**已有判定**：立法（`ActionGate`）、选将（`FindBestGeneral` 等零调用者）、研究（`GetEffectiveStats` 已有 4 下游）、继承（`SuccessionSystem`）、法令传播（`DecreePropagationSystem`）。
- 人物是**观察与干预的单位**，不是玩法模式：玩家可以停在任一人物视角看世界；该人物死亡只是视角失效，不是"游戏结束"。
- 主战场是 **M8**；验收按"一个角色 40 年生命周期全程可玩 + 属性影响 ≥3 个真实决策"。
- 理由：项目已经有 616 行遗传引擎、990 行个体疾病、685 行谥号、108 条特质——再加一套"RPG 系统"只会制造第 N 个半跑模块；缺的是**消费者**，不是新代码。





## D35 V3 优先，但以现有代码为事实

- 仓库当前没有独立 V3 总纲文件；`docs/plan-v3/` 是本轮 V3 计划集，`SYSTEM_MASTER_PLAN.md` 正文仍是 V2 内容。两者冲突时不默认“V3 全对”。
- 裁决顺序：**现有代码事实 > V3 方向 > V2 证据**。V3 更新时按 V3 排期；V2 有更实的 `file:line` 审计时保留为证据；代码与两者都不符时登记欠账，不在计划里假装已实现。
- 影响：后续施工项必须同时标注“V3 意图 / 代码现状 / 迁移动作”，不能只引用计划文字。

## D36 建筑/设施的“容纳人物”落在 SettlementBlock，不落在 FacilityData

- 事实：`FacilityData` 只有 `facilityType/constructionState/material/repairProgress`（`World/Settlement/FacilityData.cs:6-21`），`FacilityType` 只有墙/门/壕/栅/土垒/其他（`FacilityType.cs:3-11`）；`SettlementBlock` 已有 `buildingDefId/kind/subtype/level`（`SettlementBlock.cs:19-60`）；人物只有 `currentSettlementAnchorId/currentTile`（`CharacterLocationService.cs:9-17`）。
- 裁决：**容纳人物的是建筑实例 `SettlementBlock`，不是墙体 `FacilityData`**。新增通用 `Containment`：`capacity`、`occupantCharacterIds[]`、`accessPolicy`、`containmentKind`；人物补 `currentBlockId`。领主地牢是建筑的 `kind/subtype` 或 `containmentKind`，不是新的 `FacilityType`。
- 不做什么：不把“地牢”硬编码成 `FacilityType.Dungeon`；不把 `FacilityData` 变成人物容器；不新建平行“监狱系统”。

## D37 接敌先做探测/接触层，战斗只在接触后结算

- 事实：`CombatManager.DailyTick` 只在 `value2.currentTileIndex == value.currentTileIndex` 时开战（`CombatManager.cs:209`）；`Army` 无视野/探测字段（`Army.cs:14-77`）；`UnitRole.Scout` 已有枚举但未参与地图探测。
- 裁决：先有 **Detection/Contact**，后有 Battle。探测以**斥候可达范围**为主（地形/天气/道路/兵力修正），不是全知视野；双方接触后才进入 `Encounter`，再由现有 `CombatManager.ResolveBattle` 结算。遭遇/会战不强制硬类型，用 `EncounterKind` 标签 + 变量：地形、天气、士气、组织、补给、训练、指挥官、工事、侦察/突袭。
- 影响：`Army`/`MapActor` 补探测字段；`CombatManager` 的“同地块即战”改为“接触后同地块或追击战”；AI 用接触结果选目标，不做全图敌情全知。

## D38 战争分三层：战略 WarState / 战役 Campaign-Front / 战斗 Battle；CB、目标、条约三分

- 事实：`WarState` 只有分数/胜负（`WarState.cs:3-53`），不存 `CasusBelli`/`WarGoal`；CB 与目标在 `DiplomaticRelation.casusBelliList/activeWarGoals`；`DeclareWarWithJustification` 存在于 `DiplomacyManager.cs:388`，但 `GameWorld` 的生产宣战只走 `DeclareWarCore`（`GameWorld.Simulation.cs:1044-1051`），后者创建 `WarState`；正式战争与“敌对行为/劫掠”是两条链。
- 裁决：**战略层** `WarState/WarPlan` 承载参战方、宣战理由、战争目标、时间；**战役层** `Campaign/Front` 承载方向、兵力、补给线、目标地块；**战斗层** `Battle/Encounter` 只负责一次接触的结算。`CasusBelli`=为什么可打，`WarGoal`=打什么，`Treaty`=怎么结束；三者不得混写。
- 规则：正式宣战（含无 CB 的突袭）也必须创建 `WarState`，并把 CB/目标挂上；`DeclareWarWithJustification` 不得再有“改了外交关系但没有 WarState”的死路径。不新增 `PlanType.Military`（D32）。
- **理由固定、目标可变但受约束**：`CasusBelli` 在宣战时锁定，战中不可更换；`WarGoal` 可中途调整，但必须仍在原 CB 授权范围内（`WarJustificationSystem.GetSupportedWarGoals`），两次调整至少间隔 `WarRules.warGoalRevisionCooldownDays`（默认 90 天），无 CB 的突袭不允许改目标。`WarState.lastWarGoalChangeDay/warGoalRevisionCount` 记录变更史，外交投影同步刷新。
- **目标选择受接壤与类型约束**：`ConquerTerritory/BorderAdjustment/ConvertReligion` 必须指向守方地块且与攻方接壤；`ConquerRegion` 的目标区域必须与攻方接壤；不同目标有不同完成条件（战争分阈值只是其中一项，领土目标最终看条约割让）。
- **威望是等级，不是货币**：新增 `PrestigeTier`（Unknown/Local/Regional/Realm/Eminent），各目标要求最低等级（边境/赔款/羞辱→Local，夺地/传教→Regional，夺区/附庸/独立→Realm，灭国→Eminent）。**不扣威望点数**；等级不足时，只有在政权稳定度与中央权威仍足够时才能强推，代价落在**稳定度、不安、廷臣对统治者的好感**上（`WarRules.warGoalForce*`）。
- **两层目标能动性**：统治者层决定“打什么”，受 CB、接壤、威望等级、政治代价约束，不是随手改；执行层由带兵将领根据性格、忠诚、补给与战况自行偏移（后续接入 `CommanderAutonomy`，不得用抽象加成替代）。任何改动都必须留下政治后果与编年史记录。
- 优化：战争相关查询按参战方/战区索引，禁止每军队×每战争×全军队笛卡尔积。

## D39 预加载/AI 预热作为性能工作流，不新建玩法系统

- 事实：全库无 `Preload/Warmup` 生产代码；`ContentRegistry.Initialize` 同步加载，`EnsureAIControllers` 按政权懒创建，`PrepareLoadedWorld` 读档补齐。
- 裁决：新增 `PreloadService`（或等价组合根步骤）预热内容表、AI 控制器/决策上下文、常用查询索引；重计算放后台/分帧，主线程只做 Apply；带预算与取消，不阻塞首帧。AI 预热“上下文”，不预生成不可复现的决策。
- 验收：首年可玩时间、首次 AI tick 延迟、长跑中重复构建缓存次数三项可观测。

## D40 人口单源：地块人口块为权威，聚落人口是派生快照

- 事实：`TileData.populationBlocks` 随 `TileData` 入档（`SaveData.tiles`），`PopulationTick` 每日增长/满意度/饥荒都作用在块上；`HabitationSite.population` 是独立标量，`SettlementData` 继承它，运行期还有 `SettlementDestructionSystem`、`StampedeSystem` 直接增减该标量，形成第二套人口。
- 裁决：**人口唯一权威是 `TileData.populationBlocks`**。`SettlementData.population` 改为派生快照（`derivedPopulation`），由 `SettlementPopulationSystem` 每日聚合：自身地块 + `anchor.controlledAnchorIds` 对应聚落的地块，按地块索引去重；不递归展开从属聚落的受控锚点，避免重复计数。
- 写入口：运行期伤亡/毁灭必须改人口块（按聚落聚合人口比例分摊），不得只改快照；快照只允许**持久化恢复**与**生成期初始值**写入。读点一次性切换（计划 A），不留第三套人口。
- 失效条件：聚落聚合范围内没有人口块时快照为 0，不回落旧标量；等级推进/毁灭/废弃判据统一读派生快照。

## D41 战争议事：宣战与改目标先协商，绕过协商有政治代价

- 机制：`CouncilConsultationSystem` 在宣战/改目标前召集议事成员——优先在职官员；早期没有官职时由同政权有身份人物充任。成员立场由**性格（胆量/贪婪/同情/荣誉）+ 对统治者的好感 + 目标激进程度 + 政权稳定度/不安**决定，输出支持/反对/弃权与批准度。
- 决策模式：`ConsultAndAbide`（默认，议事多数反对就作罢）、`ConsultAndOverride`（强推）、`SkipConsultation`（不协商）。协商通过不额外收费；强推或不协商的代价落在**议事成员对统治者的好感、稳定度、不安**，不是扣威望点数。
- 记录：`WarState` 保存 `councilConsulted/councilSkipped/councilOverridden/councilSupporters/councilOpponents/councilApproval` 与改目标时的支持/反对数；编年史留痕。
- 与 D40 一致：所有代价必须能解释为人的反应或政权的政治状态，不用抽象货币替代协商。

## D42 财政税率单源与税基口径（P1.2 第一批）

- 税率唯一真源是 `RealmData.taxSystem`；`EconomyManager` 的全局 `_taxSystem` 只作旧测试/缺省兜底，生产结算不得再统一读全局税率。
- 税基 = 土地生产力（fertility × development × 10）× 人口因子 × 秩序因子；人口取 `TileData.populationBlocks` 聚合，秩序用 `tile.order` 作控制度代理。人口/控制度不再是税基外的抽象乘数。
- 不做：暂不引入 `vault` 与 `treasury` 二选一、不另建收支表；四轴需求报告留到 P1.2 后续。

## D43 国库单源：realm.treasury 是唯一货币余额，vault 是货物储备

- 事实：`TreasuryLedger.TryPayNational` 曾在有货币物产时花 `currencySystem.vault` 并回写 `realm.treasury`，无货币物产时又花 `realm.treasury`，形成"货币两本账"；UI/AI 直接读 treasury，付款却可能扣 vault。
- 裁决：**货币唯一可支付余额是 `realm.treasury`**；`currencySystem.vault` 只存货物（粮草、货币物产作为储备），不是第二本可支付余额。`TryPayNational` 只扣 treasury 的 money 与 vault 的 food；付款失败回滚 treasury。`ReconcileNationalCurrency` 保留作旧档迁移，不再在每次付款时镜像。
- 影响：vault 富裕不能覆盖国库赤字；储备与预算分离，后续收支表分别展示"货币余额/货物储备"。

## D44 聚落表就地替换：子系统持有引用，生成期不得重新赋值

- 事实：`GameWorld.InitializeSubsystems` 在 `InitializeWorld` 阶段构造 `SettlementSimulationSystem` 并持有 `settlements` 字典引用；`GenerateSettlements` 之后用 `settlements = item2` 重新赋值，导致聚落模拟/生产/生命周期一直在操作旧空表（长跑看似正常，实际这些系统空转）。
- 裁决：生成期一律 **就地 Clear + 填充** 现有字典（`AdoptSettlements`），不得替换字段引用；同理适用于任何在子系统构造后才生成、且被子系统持有引用的容器。
- 附带修正：营地降级必须走 `TryDowngradeDueToDestruction`，`TryTransition` 对 Sedentary→TemporaryEncampment 是禁止转移。

## D45 收支报告只汇总真实国库流水

- 机制：`TreasuryLedger` 增加运行时流水（`Record/GetHistory/ClearHistory`，上限 2000 条，不入档）；`GameWorld.GetRealmBudgetReport(realmId, windowDays)` 只读聚合窗口内的收入/支出/净额与分项。
- 已接：税收入（`PoliticsSimulationSystem` 每日入账时记录）。支出随命令/军费/建筑维护逐步接入，不预造费率；报告不得写任何模拟状态。
- 不做：不新建第二套账本；`realm.treasury` 仍是唯一货币余额（D43）。

## D46 四轴人口报告先落地，需求评分后接

- 轴：阶级（`EconomicClass`）、阶层（`SocialStratum`）、身份（由 legacy `socialClass` 映射的 `SocialIdentityFlags`）、职业（`OccupationFlags`）。
- 归桶：阶级/阶层各计 1 次；身份/职业是位标志，按位展开并把该块人口按位数均分，保证四轴人口合计与人口块总量相等（守恒断言）。
- 已做：`SocialAxisReportSystem` + `GameWorld.GetSocialAxisReports` 只读报告。未做：四轴需求评分与政权 unrest 权重（D25 后半），不假装已接。

## D47 四轴需求评分与 unrest 权重（D25 后半）

- 评分沿用现有 `ClassNeedsSystem` 的阶级满足度作为底分（8 维需求已实现），再叠加位置修正：阶层的上下位置、身份（Royalty/Noble/Clergy/Citizen/Freedman/Foreigner/Outlaw）、职业（农/工/商/学/兵/官/祭/矿/水手/牧/医/师/力役）。修正解释为社会位置与职业风险，不是抽象货币。
- 身份/职业仍按位均分人口；每桶记录 `needsSatisfaction`，每轴记录按人口加权的 `axisSatisfaction`；四轴合计仍与人口块总量守恒。
- `SocialAxisWeights` 提供四轴权重（默认均分，可配）；`GetSocialAxisUnrest` = 100 − 加权满足度。改权重 → unrest 改变且同权重可复现，满足 D25 验收③。

## D48 法律生命周期写入方（P1.3 第一批）

- 阶段：`Active → Consolidated（连续 20 年）→ Fundamentalized（连续 50 年 + legitimacy ≥ 70 + 该组无 pending）`；换法时 `SetActiveLaw` 把旧法记入 `repealedLawIds`、年限清零、阶段回 Active。
- 写入方：`LawRealmHost.BeginEnactLaw` 标 Pending；`LawLifecycleSystem.YearlyTick` 由年度法律效果调度调用；`Fundamentalized` 同时写入 `fundamentalizedLawIds`（普通法律/法令不能覆盖）。
- 不做：暂不接革新门槛（LawDef 无 requiredInnovations 字段）；教理合并（WP3）与八接线点仍属 P1.3 剩余。

## D49 革新 unlockRefs 第一消费者：建筑门禁

- `InnovationTree` 新增 `IsUnlockReferenced/IsUnlockGranted/GrantInnovation`：只有**已完成的革新**（`_realmInnovations`）才算解锁；未被任何革新引用的内容不设门槛，避免把全部既有建筑一刀切锁死。
- 消费者：`BuildingSystem.StartBuildingInternal` 在扣款前校验 `InnovationUnlockKind.Building`；`GameWorld` 在构造 `InnovationTree` 后注入 `BuildingSystem.Innovations`。`SettlementProduction.TryCraft` 校验 `InnovationUnlockKind.Recipe`（输出物 id），未引用配方不设门槛。`LawContracts.BeginEnactLaw` 校验 `InnovationUnlockKind.Law`（法律 key），未引用法律不设门槛。`InnovationTree.AreItemInnovationsMet` 校验 `InnovationUnlockKind.Equipment`；Unit 消费者要等 P1.5 征兵路径落地后再接。
- 其余消费者（Recipe/Law/Unit/Equipment）按同一 API 后续接入，不另造映射表。

## D50 军队日结与军事占领（P1.5 第一批）

- `Army.DailyTick` 之前从未注册进调度（军队不行军、不耗补）；新增 `ArmySchedule`（`army.daily`，order 15，在战斗日结之前）统一推进补给/组织/训练/行军。
- 行军后 `GameWorld.TryOccupyByArmy`：进入交战方领土时调用 `PoliticalManager.OccupyTile` 标记 `occupyingRealmId`；**所有权仍由和约决定**，占领只是军事状态，避免与外交割让两套写入口。
- 未做：征兵路径（依赖人力/物资/财政）、海军写侧、军队标记绘制；这些仍是 P1.5 剩余。

## D51 选将接入军队创建（P1.6 第一批）

- `GameWorld.CreateArmy(ownerRealmId, -1, tile)` 现在调用 `CharacterManager.FindBestGeneral` 选统帅能力最高者，并把 `commandedArmyId` 写回人物；显式传指挥官时保持原行为。
- 不做：不新建"将军池/任命系统"；指挥官仍是人物 id，军队仍是唯一军事实体。

## D52 征兵路径：人口→军队，兵种受革新门禁

- `RecruitmentSystem.TryRecruit`：校验政权/兵种/数量；兵种 `requiredInnovations` 全部已掌握且 `InnovationUnlockKind.Unit` 未被未完成革新锁住；按 `count × manpowerCost` 从政权核心/所属地块人口块按每块最多 10% 分摊扣除；按 `UnitDef.recruitCost` 从本区市场扣物资；已有同地块同政权军队则补编，否则新建（自动选将）。
- 不做：不新增“人力储备”第二本账——人口块就是人力池；财政工资/装备折旧暂未接入，避免预造费率。
- 影响：P1.4 的 Unit 消费者由征兵入口正式消费，不再是空接。

## D53 海军日结写侧（P1.5）

- 新增 `NavySchedule`（`navy.daily`，order 16）：每舰队按 `0.05/舰/日` 消耗补给；断补后士气/组织下降，驻港训练缓慢恢复。
- 未做：海军寻路/海战结算/舰船建造消耗；这些仍属 P1.5 剩余，不硬接空逻辑。

## D54 婚姻入口与人口流程（P1.6 第一批）

- `GameWorld.TryArrangeMarriage` 成为婚姻唯一世界层入口：条件由 `CharacterManager.Marry` 判定；跨政权联姻改善外交关系；编年史留痕。
- `AutoProcreate` 的未婚配对改为“先收集候选 → 统一 Marry → Procreate”，避免枚举人口列表时改关系/家族集合；Marry 真正进入人口流程。
- 顺带修复 `CharacterData.ModifyRelation` 对 `relations/history` 为 null 的 NRE（旧档/手工构造关系时会出现）。

## D55 摄政评分消费治理能力与威望等级（P1.6）

- `SuccessionSystem.RegentScore` = 威望等级 × 1000 + `CalculateRuleAbility()` × 10 + 年龄；威望只按等级计权，不再用裸点数压过治理能力。
- 作用面：同家族、行政区、官职、同政权候选四条摄政推举路径统一使用该评分；测试改为跨等级比较（150 vs 10），避免两个同为 Unknown 时把随机能力当成威望差异。

## D56 教义 schema 第一批：optionId → DoctrineBindings（P1.3 WP3）

- 内容层已有 `Doctrines.json` 的 optionId（doctrine_/ethics/ritual/institution/material 前缀），但运行时只有 `Doctrine{name,category,strictness}`，没有可消费的绑定。
- 新增 `DoctrineBindings`：把选中 optionId 解析成伦理立场（同性/婚外情/巫术：罪行/忌讳/接纳）、离婚（禁止/许可/允许）、葬礼（土/火/天/木乃伊）、神职性别与婚配、和平主义、君权神授。`DoctrineBindingHost.Resolve(ReligionDef)` 是唯一解析入口。
- 未做：八接线点消费与参数级 schema（group→option→parameter）；本批只落“可被系统读取的绑定快照”，不假装已改行为。

## D57 教义绑定第一个消费者：同性婚姻是否允许（P1.3 WP3）

- `CharacterManager.Marry(a,b,allowSameSex=false)` 保留原默认；`GameWorld.TryArrangeMarriage` 从政权国教解析 `DoctrineBindings.homosexuality`，只有 `Accepted` 才放行同性婚姻。
- 这是 WP3 的第一条真实消费链：内容选项 → FaithHost 绑定 → 世界层婚姻入口；没有 Accepted 内容时行为保持旧口径（拒绝），不会凭空放开。
- 其余绑定点（伦理入罪、神职婚配/性别、葬礼、和平主义）仍待接。

## D58 教义伦理 → 司法入罪（P1.3 WP3 第二点）

- `CrimeBehavior`/`CrimeType` 增加 `SexualMisconduct`、`Witchcraft`；`CrimeRegistry` 注册对应罪行（性伦理 40 / 巫术 50），仍走既有司法系统，不新建审判流程。
- `GameWorld.IsDoctrineCriminal(realmId, behavior)` 按国教伦理绑定判定：只有 `Crime` 入罪；`Shunned`/`Accepted`/未指定都不入罪。`TryTrialDoctrineCrime` 非罪行直接驳回，入罪才调用既有 `TryTrialCrime`。
- 不做：`Shunned` 的社会排斥后果（关系/声望）暂未接，留给后续 WP3 批次。

## D59 教义和平主义 → 宗教战争门禁（P1.3 WP3 第三点）

- `GameWorld.IsStateFaithPacifist(realmId)` 读国教 `DoctrineBindings.pacifism`。
- 若为真：`Crusade/ReligiousConflict` 宣战直接拒绝；`DeclareGreatHolyWar` 直接拒绝。普通世俗战争不受影响，避免把和平主义误写成“不能打仗”。
- 测试：临时给国教加 `doctrine_pacifism`，断言宗教战争被拒，`finally` 还原内容。

## D60 Shunned 的社会后果（P1.3 WP3 第四点）

- `IsDoctrineShunned` 与 `ApplyShunnedStigma`：当伦理绑定为 `Shunned` 时，同政权、同信仰、在世的成年人（最多 12 人）对该行为人的好感下降 5，并写编年史；不入罪、不走司法。
- `TryTrialDoctrineCrime` 在非罪行分支调用它：Crime 走司法，Shunned 走社会排斥，Accepted/未指定无反应。三条口径互斥，避免“忌讳”只是空标签。

## D61 删除 legacy GameSaveSystem（P2.5 双源清理第一步）

- 事实：`GameSaveSystem` 已标 `[Obsolete]`、未接游戏循环，全库无引用；唯一残留是 `SaveJsonMigration` 仍用 `GameSaveData` 读旧档。
- 裁决：删除 `GameSaveSystem.cs`（约 700 行的第二套写/读路径），保留 `GameSaveData` 仅作旧档迁移 DTO；新档一律走 `SaveSystem + SaveData`。
- 下一步：把 `GameSaveData` 的字段并进 `SaveData` 后删除迁移 DTO；本轮不硬删，避免旧档不可读。

## D62 军事占领压力 → 聚落毁灭（P1.1 毁灭端口接线）

- `SettlementData.occupationPressureDays` 随存档往返；军队进入交战方聚落地块后，由 `ApplyOccupationPressure` 每日累加。
- 连续被同一占领方占领 90 天 → `SettlementDestructionSystem.DestroySettlement(..., Dismantle)`，进入废墟；占领方变化/退出则清零。
- 军事占领仍只写 `occupyingRealmId`，所有权与割让仍归和约；毁灭是占领的长期后果，不是第二套领土系统。

## D63 海军寻路/行军（P1.5）

- 新增 `NavyMovementSystem`：用 `PathfindingSystem(isNavy=true)` 规划海路，每日推进一格；路径含起点时剥掉，终点清空回 Idle。
- `NavySchedule` 在补给日结后调用 `MoveTick`；不写陆军路径、不共享 Army.MovePath。
- 未做：海战结算、舰船建造消耗；海军仍不是陆军子类。

## D64 教职接线：性别/独身/君权神授的单一判定（P1.3 WP3 第五点）

- 新增 `DoctrineIdentityRules`（FaithHost）：`CanHoldReligiousOffice(bindings, isMale)`、`CanMarry(bindings, SocialIdentityFlags)`、`RequiresCelibacy`、`IsSacredKingship`。教职性别、教职婚姻、君权神授只在这一处判定，供任官/婚配/宗教领袖遴选共用；这就是计划里「教理性别/婚姻与 M5 人格效力合并为一个 handler」的落点。
- `GameWorld.FaithLeadership`（`faith.leadership.monthly`，order 38）：
  - 君权神授 → 宗教领袖恒为该信仰覆盖政权的君主（结构性规则，不是加成）。
  - 其余信仰 → 从信奉该信仰的政权里按虔信遴选，学者优先、贵族次之；教职性别为男性专属时跳过女性；独身档跳过已婚者。
  - 只有现任领袖死亡/违规才换人，月结一次，不做每日全量扫描。
- `TryArrangeMarriage` 增加独身门禁：在任宗教领袖所属信仰要求独身时，婚配直接拒绝并给出理由；平民不受教职婚姻教义影响。
- 未接：教职任免的玩家入口（官职 0–5 仍无语义定义）；`Shunned` 之外的人格效力（法律适用按身份的差异）仍属 M5 剩余。
- 葬礼：`DoctrineBindings.funeral` 已可解析，但当前没有遗体/仪式/纪念物系统，唯一可接的只有抽象加成，违反宪章原则 5（机制优先于数值）。裁决：**内容就绪、消费者暂缓**，待仪式/节期系统落地后再接线；不假装已完成。


## D65 军队地图标记（P1.5 最后一个代码项）

- 契约：`Core.Contracts.MapArmyInfo` + `IMapArmyView`（只带 Core 类型，`combatState` 用 int 传值）；`MapWorldViewAdapter` 实现，投影 `GameWorld.armies`，跳过 `CombatState.Dead`。
- 渲染：`ArmyMarkerLayer` 与 `SettlementIconLayer` 同构——代码创建、程序化箭头 Sprite、按政权 id 确定性配色（交战红/围城橙/溃退灰）、每帧轻量跟随 `currentTileIndex`、相机 billboard。
- 开关：受 `MapLayerConfig.showArmyMarkers` 控制（默认关，属可选叠加层，不改变既有画面）；`MapRenderer.Start`/`SetWorldView`/尺寸重同步三处接上。
- Rendering 仍只依赖 `Core.Contracts`，没有把 `GameWorld/Army` 带进表现层。
- 未做：舰队标记（`Navy` 还没有地图视图契约）；海战结算；舰船建造消耗。

## D66 文化传播/同化首个执行点（P2.1 第一批）

- 事实：`CultureTransition.GetGroupResistance/CanCultureMerge` 与 `CultureSimilarity` 早已存在，但全库 0 调用；文化此前只有阶段演化与地图着色，没有可观察的人口变化。
- 新增 `CultureTransmissionSystem.MonthlyTick(realms, cultures, tiles)`：逐地块读政权 `primaryCultureId`，对非主文化人口块计算既有群体阻力；阻力低于 `AssimilationResistanceCeiling=0.45` 时累加 `PopulationBlock.culturePenetration`（既有字段，已是满意度输入），满 100 才换文化。
- 换文化时优先并入「种族/信仰/阶级/职业一致」的同文化人口块，人口守恒；不做碎片人口。
- 阻力高于上限时进度每月回落 3（接触减少），不产生反向同化。
- 调度：`culture.transmission.monthly`（order 39），月结一次，不逐日扫描。
- 未做：文化**分裂**（需要运行时新建文化 id/命名/子文化登记）与**融合**（两个文化合并为一个新文化）；本批只开「传播/同化」一条可验证链。

## D67 一个 UI 一个文件，注册进管理器（P1.6 UI 口径）

- 用户裁决：**每个 UI 面板只由一个文件负责**（构建/数据/交互都在该文件），管理器不再为每个面板持有一大组 `[SerializeField]` 字段与私有方法；面板构建后注册到管理器。
- 新增 `IUserInterfacePanel`（PanelId/IsOpen/Build/Show/Hide）与 `UiPanelRegistry`（Register/TryGet/Get/HideAll）；`UIManager.Panels` 是唯一注册表。
- 第一个落地：`CharacterPanelView`（新文件）——自建标题栏/正文/翻页/关闭，只读 `ICharacterQuery + ICharacterDetailQuery`（不引用 Simulation 家族），支持窄契约注入以便测试；`UIManager` 启动时创建并注册，`OpenCharacterPanel`/翻页/关闭优先转调它。
- 旧场景字段 `characterPanel` 保留为回退（当前场景值为 `fileID: 0`，即面板对象已缺失）；EditMode 里未构建视图时仍走旧路径，既有测试不变。
- 后续：家族树、革新面板按同一模式各建一个文件并注册；完成后再删除旧字段/旧方法。

## D68 家族树/革新面板同模式落地（P1.6 / P1.4 UI）

- `FamilyTreePanelView`：单文件自建面板，只读 `ICharacterQuery + ICharacterDetailQuery`，展示王朝/家族/父母/配偶/兄弟姐妹/子女与生死状态，支持翻页；注册为 `family_tree`。
- `InnovationPanelView`：单文件自建面板，只读 `IInnovationQuery`，展示已研究数与名称、可研究项与前置名称；注册为 `innovation`；只展示，不改研究状态。
- `UIManager` 启动时构建并注册两者；`SetWorldReadModel` 统一传播。场景里 `familyTreeOpenButton` 为 `fileID: 0`，革新面板原本无入口，因此补 `C/F/I` 三个键盘入口（输入框聚焦与主菜单时不响应），不新造顶栏按钮。
- 共用构建骨架抽到 `UiPanelBuilder`（Rect/Text/Button 重复劳动），面板内容与交互仍各自一个文件负责。

## D69 P1 施工面收口

- P1.1–P1.6 的代码项均已落地；葬礼按 D64 明确暂缓（无仪式系统），海军海战/舰船建造不属于 P1.5 计划的「海军写侧」，留到 P2 统一裁决。
- 进入 P2：文化分裂/融合、信仰六层与教义参数 schema、信息传播/Intrigue、内容外提与 Mods、架构 A–F 与双源清理、Compute/Apply 两段式。

## D70 Mods 布局：一级子目录即一个 mod（P2.4 F5 第一刀）

- 事实：`StreamingAssets/Mods/` 下已有 `Dna/DnaDefs.json`（标准 mod 布局：mod 根内再放 `Dna/` 等目录），但 `ContentSourceCatalog` 把整个 `Mods/` 当成一个源，按 `Mods/Dna/DnaDefs.json` 之外的标准路径查找会落空 ⇒ **该 mod 实际从未被加载**。
- 裁决：`Mods/` 的一级子目录各算一个 mod 源，按目录名稳定排序后给 100、101… 优先级；没有子目录时才退回“整个 Mods 根 = 单个平铺 mod”兼容旧布局。
- 覆盖仍走既有 provider 链（Base→mods 优先级）：同 id 后者覆盖前者，不新增平行内容库。
- 未做：启动期包校验器（F5 后半）、`mod.json` 清单/依赖/启用开关；当前布局不读清单。

## D71 启动期 mod 清单校验（P2.4 F5 第二刀）

- `ContentPackageManifest` 增 `enabled`（默认 true）与 `dependencies`（暂只记录，不做自动排序/拉取）。
- `ContentSourceCatalog` 对每个 mod 目录读 `mod.json`：存在则走 `ContentPackageValidator`，清单非法或 `enabled=false` 时整包跳过并留日志；缺清单时按兼容模式加载（当前 `Mods/Dna` 即无清单）。
- 校验只做结构（formatVersion/packageId/contentTypes/路径逃逸），不做跨 mod 依赖解析；依赖字段先落数据，排期留给后续。
- 测试覆盖：合法加载、禁用跳过、非法跳过、缺清单兼容。

## D72 文化融合（P2.1 第二批）

- 新增 `CultureFusionSystem.MonthlyTick`：政权内某文化人口占比 ≤15%、且不是任何政权的主文化、平均整合度 ≥60、`CultureTransition.CanCultureMerge` 通过 ⇒ 被主文化吸收。
- 融合的实际后果有两层：① 该政权内该文化的人口块并入主文化（复用同化入口，人口守恒、同属性合并）；② 主文化从被吸收文化吸收最多 2 条可兼容传统（`CultureTransitionHost.ListTraditionCandidates`，含角色门禁与互斥检查）。
- `CultureData.mergedIntoCultureId` 记录吸收结果；被吸收文化保留实体（人物仍引用其 cultureId），但不再参与传播/融合。
- 调度 `culture.fusion.monthly`（order 40），编年史留痕；同化与融合共用 `culturePenetration`，不新增"融合点"。
- 未做：文化**分裂**（需要运行时新建文化 id 与命名）；融合后主文化颜色的重算。

## D73 文化分裂（P2.1 第三批，P2.1 收口）

- 新增 `CultureSplitSystem.MonthlyTick`：某文化在「非故土」政权内人口占比 ≥25%、平均整合度 <25、母文化在别的政权仍是主文化、`allowsBranching`、冷却 10 年、子文化数 <4 ⇒ 就地分出一个子文化。
- 子文化继承母文化的语言/语言族/族群/传承/传统/阶段/成熟度，`parentCultureId` 指向母文化、`allowsBranching=false`（防止无限增殖）；命名 `母文化名·宿主政权名支`，颜色在母色上偏 0.06 色相。
- 宿主政权内该文化的人口块改挂子文化（复用同化入口，人口守恒）；母文化记 `childCultureIds` 与 `lastSplitDay`。
- 调度 `culture.split.monthly`（order 41），编年史留痕。分裂、同化、融合三者互斥：整合度高→同化/融合，整合度低且有故土→分裂。
- **P2.1 收口**：传播、融合、分裂三条链均有执行点与测试；未做：融合后主文化颜色重算（表现层，不影响模拟）。

## D74 教义 schema：组→档、域/序、参数注册表（P2.2 第一刀）

- `DoctrineOptionDef` 增 `groupId/kind/level/parameters`；`DoctrineParameterDef{key,value,source}`。
- `DoctrineSchema`：组由 optionId 前缀派生（ethics/marriage/funeral/clerical_*/ritual_devotion/sacred_material/theology），每组带 domain 与 kind（sequence/category）；参数键走全局注册表（`marriage.consanguinity_degree`、`marriage.spouse_count`），内容不得自造 key，值必须带 source 或 `TODO_M05`。
- `DoctrinePool.Load` 回填组与组内序、校验每条选项；未知组/未注册参数/无来源参数记录 `Debug.LogError`，不静默吞掉。`GetGroupIds/GetGroupOptions` 成为消费入口。
- 测试覆盖：前缀映射、域/序、未注册参数拒绝、已注册+来源通过、无来源拒绝、真实 46 条内容全部可归组。
- 未做：组→档的 UI 选择、`divergence` 计算按组权重、参数消费点（目前只有声明与校验）。

## D75 宗派运行时创建与挂靠（P2.2 六层第二刀）

- `GameWorld.CreateDenomination(faithId, name, parentDenominationId)`：从一条 faith 分出宗派，宗派必挂同一 religion、父宗派必须同教；写 `sinceDay`、`status=Tolerated`、`isDefault=false`，把 faith 挂过去并重算成员关系，编年史留痕。
- `GameWorld.AttachFaithToDenomination(faithId, denominationId)`：分裂后邀请同教 faith 挂靠的唯一入口；跨教拒绝。
- 宗派 id 从现有正 id 递增；默认宗派的负 id 段不受影响。成员关系沿用 `RebuildDenominationMembership`，不维护第二份列表。
- 未做：分歧度触发的自动分裂/合一/妥协判定（需要 divergence 计算与正统边界），本批只给「分裂/挂靠」的写入口。

## D76 教义分歧度按「组」计算（P2.2 第三刀）

- 新增 `DoctrineDivergence.Calculate(a, b, options)`：按组比较；`sequence` 组取组内档位距离（分母为该组全局最大 level，不是本次选中项的最大值），`category` 组取集合距离（1 − 交集/并集）；两边都缺的组不计入分母；结果 0–100。
- `ReligionCatalog.GetDivergence` 改为委托该函数，删除旧的「每项差 30 × pillar 权重 × 非 doctrine 0.8」口径——旧口径把偏离度算成选项计数的加权和，无法表达「两档相距多远」。
- 权重目前统一（TODO_M05）；等内容给出按域权重后再替换，不在此处硬编码。
- 测试覆盖：同集=0、两组中一组不同=50、sequence 档距、category 部分重合按并集、单边缺组=100。
- 未做：正统边界（orthodoxy.tenetIds/exclusions）与异端阈值判定；本批只统一「分歧度怎么算」。

## D77 计划类型收口 + 绰号表外提（§5.1 冲突 1 / P2.4）

- `PlanType` 的 `Trade/Diplomacy/Migration/Military` 加 `[Obsolete]` 标注：保留枚举值只为存档 int 序号稳定（Unity 枚举序连锁），明确「不得使用」；全库已无引用。§5.1 冲突 1 的「两种口径并存」由此消除。
- 绰号表 81 条从 `EpithetCatalog` 代码表外提到 `StreamingAssets/Base/Epithet/Epithets.json`；`EpithetDef` 标 `[Serializable]`，`ContentDefinitionIndex` 新增 `Epithet` provider 与加载器，Base→Mods 同 id 覆盖。
- `EpithetCatalog.LoadFromContent/ResetContent`：内容加载后覆盖；无内容时仍走代码兜底，避免早期测试/空内容世界拿不到数据。
- 测试：81 条齐全且 id 唯一、枚举合法；代码兜底仍可用；内容覆盖优先生效。
- 未做：其余 17 张表的外提（逐张排期，机制同上）。

## D78 建筑表外提（P2.4 第二张表）

- 29 条建筑从 `BuildingSystem.InitializeBuildingDefs` 外提到 `StreamingAssets/Base/Building/Buildings.json`；`BuildingContentDef` 用 `materialCost[{goodsId,amount}]` 表达字典（`BuildingDef.materialCost` 是 `[NonSerialized]` 字典，JsonUtility 不能直读）。
- `BuildingCatalog`：内容加载后由 `BuildingSystem` 构造时复制；未加载时仍走原代码表，保证早期测试/空内容世界可用。`ContentDefinitionIndex` 新增 Building provider，Base→Mods 同 id 覆盖。
- 测试：29 条齐全且 id 唯一、材料合法；内容转换（类别/工期/材料字典）；内容优先与代码兜底两条路径。
- 未做：其余 15 张表（单位/商品/灾害/政体门槛/阶层门槛等）逐张外提。

## D79 兵种表外提（P2.4 第三张表）

- 14 条兵种从 `GameWorld.InitializeUnitDefs` 外提到 `StreamingAssets/Base/Unit/Units.json`；`UnitContentDef` 用 `recruitCost[{goodsId,amount}]` 表达字典（`UnitDef.recruitCost/terrainModifiers` 是 `[NonSerialized]`）。
- 原代码里 `AddUnitDef` 的默认招募成本与 `SetUnitRecruitCosts` 的覆盖在生成 JSON 时合并为最终值，避免读档/加载后出现两套成本。
- `UnitCatalog` + `ContentDefinitionIndex.Unit` provider：内容优先，未加载时 `GameWorld` 仍走原代码表；Base→Mods 同 id 覆盖。
- 测试：14 条齐全/唯一/成本合法；类别、成本字典、革新前置转换。
- 未做：其余 14 张表（商品 57 / 灾害 12 / 政体门槛 35 / 阶层门槛等）。

## D80 灾害表外提（P2.4 第四张表）

- 12 条灾害从 `DisasterSystem.InitializeDisasterDefs` 外提到 `StreamingAssets/Base/Disaster/Disasters.json`；`DisasterContentDef` 用 int 传枚举，`DisasterCatalog` 转回 `DisasterDef`。
- 时长钳制：`min ≥ 1`、`max ≥ min`（内容写 0 时不会产生负时长或反向区间）。
- `DisasterCatalog` + `ContentDefinitionIndex.Disaster` provider（该表合法使用 0 作为 Drought 键，store 显式允许默认键）；内容优先、代码兜底。
- 测试：12 条齐全/类型唯一/区间合法；转换与钳制。
- 未做：其余 13 张表。

## D81 商品表外提（P2.4 第五张表）

- 57 条商品从 `GameWorld.InitializeGoodsDefs` 外提到 `StreamingAssets/Base/Goods/Goods.json`；生成时合并了 `MarkPerishable/MarkLiving/MarkNaturalResource` 的后置标记，避免代码与内容两套状态。
- `GoodsCatalog` 转回 `GoodsDef`：自然资源的默认生物群系在目录层补全（与代码 `DefaultNaturalBiomes` 同口径），`spawnCondition` 用 `Unrestricted`；属性仍由既有 `GoodsPropertyCatalog` 合并，`ApplyGoodsProperties` 成为唯一合并点。
- `ContentDefinitionIndex.Goods` provider 允许 0 键（小麦）；内容优先、代码兜底；Base→Mods 覆盖。
- 测试：57 条齐全/唯一/自然丰度合法；自然标记与默认群系转换。
- 未做：其余 12 张表。

## D82 正统边界与宗派状态（P2.2 第四刀）

- `ReligionDef` 增 `orthodoxyTenets/orthodoxyExclusions`（可选；空=未声明边界）。
- `OrthodoxyEvaluator`：候选 faith 的教义必须包含全部必备项、不得包含排除项；未声明边界返回 `Unspecified`，不自动判异端（failMode=block）。
- `DenominationStatusRules`：声明性越界 → `Heterodox`（优先于分歧度）；未越界但分歧度 ≥30 → `Tolerated`；否则 `Mainstream`。阈值标 `TODO_M05`。
- `GameWorld.TickDenominationStatuses`（`faith.orthodoxy.monthly`，order 42）：对每个非默认宗派，取成员 faith 与其上位 religion 的分歧度/越界数，写回 `Denomination.status` 并留编年史。
- 测试：未声明边界、缺必备、含排除、合规；状态三档判定。
- 未做：合一/妥协/敌意的局势阶段与自动分裂（需要宗教局势状态机与玩家/机构裁决入口）。

## D83 宗教局势阶段（P2.2 第五刀）

- `ReligionStage`：合一/脆弱的合一/妥协/敌意/分裂；`ReligionStageRules.StageFor(divergence)` 按 20/40/60/80 分档（TODO_M05）。
- `GameWorld.TickReligionStages`（`faith.stage.monthly`，order 43）：对每个有 ≥2 条 faith 的 religion，取「faith 自身教义 vs 上位 religion 教义」的最大分歧度定阶段；达到分裂阈值时，只把分歧最大的 faith 分出宗派（若它仍挂默认宗派），避免每月重复分裂。
- 阶段本身是**派生值**，不入档；只有分裂动作写实体（Denomination/faith.denominationId），与既有存档字段一致。
- 未做：合一（消除分歧）与妥协（保留分歧但维持共融）的裁决入口；当前阶段用于观测与分裂触发，不假装已实现谈判。

## D84 合一/妥协入口与教义覆盖入档（P2.2 收口）

- `FaithSystem` 增 `doctrineIds`（运行时教义覆盖，空=沿用内容表）与 `communionUntilDay`（共融期限）；`FaithDoctrine.GetIds/SetIds` 是唯一读写口径。
- `ReligionCatalog.GetDivergence(doctrineIdsA, doctrineIdsB)` 重载；分歧度/正统判定改用有效教义集合（覆盖优先），不再直接读内容定义。
- `GameWorld.TryUnifyReligion`：同教各 faith 采用最常见的教义集合（平票取上位 religion 正统集合），清共融期限；`TryCompromiseReligion`：保留各自教义，设定共融期限；`TrySchismReligion`：显式分出分歧最大的 faith。
- 局势月结：若同教全部 faith 都在共融期内，阶段最高只到「妥协」，不会升级为敌意/分裂。
- 入档：`FaithSaveData` 增 `doctrineIds/communionUntilDay`，读档 overlay；旧档默认空/-1，不冲内容口径。
- 测试：合一后教义一致、妥协写共融期限、DTO 往返。

## D85 政权货币余额单一入口（P2.5 C 第一步）

- 新增 `RealmTreasury`（Get/TrySpend/Spend/Add/Set）：`RealmData.treasury` 仍是存档字段，运行时运行代码经此增减；`TrySpend` 先预检后整笔扣款，不产生部分扣款。
- 已迁移：建筑扣款、`TreasuryLedger` 国家付款/退款、军事预算、经济改善投资。`LawAndDecreeSystem` 的 `ref float treasury` 纯函数保持原样（它是算法层，不持有 RealmData）。
- 未迁移：外交赔款等必须允许负余额的路径仍可用 `Spend`；`DiplomacyManager` 的内部转账下一批再收口。
- 测试：余额不足不扣款、足额扣款、`Spend` 允许负余额、Add/Set。
- 未做：`stability`/`population` 的同类入口；字段仍未私有化（存档直接序列化，收紧需 DTO 配合）。

## D86 特质表外提（P2.4 第六张表）

- 108 条人格特质从 `PersonalityTraitDatabase` 的外提为 `StreamingAssets/Base/Trait/Traits.json`；`TraitContentLoader` 懒加载并转回 `PersonalityTrait`（枚举越界回落到 0，坏档不抛）。
- `PersonalityTraitDatabase.All` 改为属性：内容表可用时返回内容表，否则回退代码兜底数组；所有既有消费者（按数组用）无需改调用点。
- 测试：108 条齐全/唯一/枚举合法；加载器字段与修正值（`brave_1` 武力 +1、冲突 `craven_1`）。
- 未做：其余内容表；代码兜底表暂保留（删表需先确认真实内容加载在全部入口都发生）。

## D87 政权稳定度单一入口（P2.5 C 第二步）

- 新增 `RealmStability`（Get/Adjust/Set/Drift）：统一钳制 0–100；`Drift` 向基准值按比例靠拢，替代裸 `Mathf.Lerp`。
- 迁移帝国级写点：AI 决策、法律年度效果、政体改革、政权更替、外交赔款、战争议事代价、政治系统回归。
- 修正旧口径不一致：有的只 `Max(0)`、有的只 `Min(100)`，现在两端都钳。
- `LawEffects` 的局部 `e.stability` 是算法中间量（非 RealmData），保持原样。
- 测试：两端钳制、Set、Drift。
- 未做：population 入口（人口块是单一真源，写点分散在迁移/生育/征兵，需按场景逐个收口）。

## D88 信息滞后：已知人物的过期遗忘（P2.3 第一刀）

- `KnownCharacterInfo` 增 `characterRealmId`（Learn 时写当前所属政权；旧档 -1 保守保留）；显式参数less构造器避免结构体字段初始化报错。
- `CharacterKnowledgeRegistry.PruneStale(currentDay, maxAgeDays)`：只清「非本政权且超过期限无接触」的条目；本政权人物永远在视野内，不因时间被遗忘。
- `GameWorld` 月结 `knowledge.decay.monthly`（order 44），期限 3 年（1095 天，TODO_M05）。
- 存档：`KnownCharacterSaveData` 增 `characterRealmId`；读档经 `Learn` 按当前人物归属重建，不依赖旧值。
- 测试：外邦过期被遗忘、本政权保留、近期外邦保留、旧档未知归属保守保留。
- 未做：Intrigue（WP5）——计划本身要求先有 S19 地图知识；当前只有角色知识，不硬造密谋系统。

## D89 聚落形态建造门槛外提（P2.4 第七张表）

- 30 条 `BuildableType` 建造门槛从 `BuildingAvailabilitySystem.RegisterAllRequirements` 外提到 `StreamingAssets/Base/Buildable/BuildableTypes.json`；`BuildableRequirementLoader` 懒加载并转回 `BuildingRequirement`（生物群系/海洋层级/聚落等级用 int 数组，越界丢弃）。
- `BuildingAvailabilitySystem.Initialize` 内容优先、代码兜底；`allowedBiomes` 等数组字段在加载时重建，避免 JsonUtility 对枚举数组的兼容问题。
- 测试：30 条齐全/唯一/区间合法；关隘形态（瓶颈、6 个群系、坡度 5–40）转换正确。
- 长跑回归：`longrun.cmd` 2 seed × 100 年通过（1/1，260s），新加的月结系统未造成超时。
- 未做：其余零散常量表（多为逐类 switch/权重，不是可外提的平表）。

## D90 影响力场 Compute/Apply 分离（P2.6 第一刀）

- 事实：`SettlementInfluenceSystem.Calculate` 原先在计算过程中直接写 `anchor.influenceTier`；`MapWorldViewAdapter.TryGetInfluenceOverlay`（查询路径）每次调用都**整场重算**，既昂贵又写模拟状态。
- 拆分：`Calculate` 只产 `InfluenceField`（纯读）；新增 `Apply(settlements, field)` 只写 anchor 等级；`UpdateControlTiers` 日结按「Calculate → Apply → 缓存」锁步执行。
- 查询路径改为读 `SettlementInfluenceSystem.LastField`：未到日结/未结算时返回 false，不再重算、不再写状态。
- 测试：Apply 写 anchor、空输入不抛、Calculate 不写 anchor。
- 未做：调度器全局两相 API（当前只有该重量级系统需要，先落在系统内部；无消费者的通用抽象不提前建）。

## D91 mod 依赖排序（P2.4 F5 收口）

- `ContentSourceCatalog` 先读各 mod 的 `mod.json`，按 `dependencies[].packageId` 做稳定拓扑排序：被依赖者先加载、优先级更低。
- 缺依赖只告警并忽略该边（不让缺件 mod 静默改变加载顺序）；依赖成环告警后按目录名顺序兜底，不中断启动。
- 无清单/平铺布局兼容路径保持原样；`enabled=false`/非法清单仍在排序前剔除。
- 测试：A 依赖 B → B 先加载；既有布局/校验测试不变。
- 未做：跨 mod 内容冲突的细粒度诊断（同 id 覆盖仍是“后者胜”）。

## D92 经济原型文案外提（P2.4 第八张表）

- 11 条 `EconomicalArchetypeInfo`（名称/描述/五轴偏好）从 `EconomicalArchetypes` 外提到 `StreamingAssets/Base/Archetype/EconomicalArchetypes.json`。
- `EconomicalArchetypeLoader` 懒加载；`EconomicalArchetypes.All` 改为属性：内容优先、代码兜底；`Get()` 语义不变。
- 测试：11 条齐全/唯一/枚举合法；好战原型名称与 war/build 偏好转换正确。
- 未做：`PersonalityDimensions`/`DnaLocus`/`GenerationStage` 等属于枚举或流程顺序，不是可编辑平表，不外提。

## D93 设置程序集独立（P2.5 B 第一步）

- 事实：`*.app` 忽略规则误吞了 `Scripts/App/MyriadCreation.App/` 整个目录，App 程序集源码此前从未入库（GameManager/SceneFlow/Bootstrap/Settings 全部只在本地）。已在 `.gitignore` 加目录级例外并入库。
- 新增 `MyriadCreation.Settings` 程序集（引用 Core + Infrastructure），把 `SettingsModel/SettingsService` 从 App 移出；App、UI、两个测试程序集都显式引用它。
- 目的：UI 对 App 的依赖只剩 `Bootstrap/SceneFlowController/GameManager`（下一步改用 `AppServices` 契约），设置不再需要 App。
- 未做：UI 真正去掉 `MyriadCreation.App` 引用；UI 仍引用 Infrastructure（Save/Audio）与 World（SettlementData 标签），这两项留给 B 的后续步骤。

## D94 UI 去 App/World 依赖（P2.5 B 主刀）

- 方向反转：UI 不再引用 `MyriadCreation.App` 或 `MyriadCreation.World`；App 引用 UI（App 装配 UI）。架构门禁同步改为「App 必引 UI、UI 不得引 App」，层序 UI(rank6) < App(rank7)。
- `MainMenuUI` 去掉 `Bootstrap/SceneFlowController/GameManager/WorldSetupOptions`：开新档/自定义世界改走 `AppServices.AppFlow.StartNewGame(NewGameRequestDto)`；读档走 `AppServices.GameSession.LoadGame`；自定义模式用 `NewGameRequestDto.ContentModeCustom` 常量。
- `UIManager`/`UIManager.Panels` 的 GameManager 访问改 `AppServices.GameSession`。
- `SiteTypeLabels` 移到 World 程序集（`MyriadCreation.World.Presentation`），UI 不再因一个标签文件依赖 World；SettlementDetailPanel 删除未使用的 World using。
- 未做：UI 仍引用 Infrastructure（SaveSystem/SfxPlayer）；Save/Audio 需要契约化后才能去掉。B 剩余这一项。

## D95 UI 去 Infrastructure 依赖（P2.5 B 收口）

- 音频独立：`MusicPlayerSystem/SfxPlayer` 从 Infrastructure 移到新 `MyriadCreation.Audio` 程序集（仅引 Core）；Settings、UI、Infrastructure（旧档 DTO）、测试显式引用。
- 存档槽契约：`Save.Contracts.ISaveSlotService`（列目录/列存档/删除）；Infrastructure 提供 `SaveSlotService`，Bootstrap 在 Awake 注册到 `AppServices.SaveSlots`；UI 的 SaveLoad/Settings 面板只依赖契约。
- UI asmdef 最终 references：Core / Content / Rendering / App.Contracts / Save.Contracts / Settings / Audio / UI / TextMeshPro——不再引用 App、World、Infrastructure。
- 架构门禁保持：UI 不得引用 Simulation 家族；App 装配 UI。
- 未做：`SaveSystem` 的读/写仍由 App 层（Bootstrap/GameManager）直接调用；若以后玩家侧也要读写入口，再扩契约。

## D96 存档运行时独立，删除 Infrastructure 程序集（P2.5 A 收口）

- 19 个 `Infrastructure.Save` 文件整体迁入新 `MyriadCreation.Save.Runtime`（引用 Core/Save.Contracts/Content/World/Simulation/Faith/Culture/Audio）；命名空间保持 `MyriadCreation.Infrastructure.Save`，调用方无需改 using。
- `MyriadCreation.Infrastructure` 程序集随之删除（音频已拆到 Audio、设置已拆到 Settings、存档运行时已拆到 Save.Runtime）；Editor/App/两个测试程序集把引用换成 `Save.Runtime`。
- 判据达成：UI 不引 Infrastructure；App/Editor/Tests 只通过 Save.Runtime 访问存档实现；Core/Save.Contracts 保持为契约层。
- 架构门禁新增 `Save.Runtime` 分层位（与 Rendering/Infrastructure 同层）。
- 未做：`SaveSystem` 仍是静态入口；若要多平台后端，再在 `Save.Contracts` 上加读写契约。

## D97 P2.5 F（Host 适配层移出 sim.asmdef）本轮作废，理由与替代

- 现状：`LawHost/FaithHost/CultureHost/ContentHost` 都是**适配器**，直接持有 `GameWorld/RealmData/CharacterManager` 等 Simulation.State/WorldState 类型；把它们移到独立程序集的前提是先把这些类型抽成契约（约 30 个文件、跨 4 个子系统），否则只是把循环依赖换个 asmdef。
- 裁决：F 本轮**作废**，维持同一程序集内的 Host 分层；已完成的是更外层的解耦（A：Infrastructure 删除、B：UI 去 App/World/Infrastructure、Save.Contracts/Audio/Settings 独立）。F 的触发条件写死为「当 C 的状态封装把 RealmData/GameWorld 收成查询+命令后，再按 `IFaithContext` 的模式抽契约」。
- 这不是“没做”，而是拒绝在没有契约消费者时新增一层空抽象（宪章原则 5/单一真源）。

## D98 P2.3 Intrigue 本轮作废（前置缺失）

- 计划自己写明：WP5 Intrigue 须先有 **S19 地图知识**（谁知道哪块地/哪条路）。当前只有角色知识（`CharacterKnowledgeRegistry`），没有地图知识层。
- 已交付的信息传播部分：角色知识的过期遗忘（D88）。Intrigue 的密谋链、命令延迟、消息伪造在 S19 落地前不硬造。
- 触发条件：S19 地图知识入档并有查询/写入入口后，再开 WP5。

## D99 P2.6 调度器全局两相作废；P2.4 剩余表清点

- 调度器级 `Compute → Apply` 两相：当前唯一需要「先读场、再整批写」的重量级系统是影响力（已按系统内部拆分并缓存，D90）；其余系统是单相增量写。无第二个消费者时引入全局两相 API 只会增加锁步复杂度。
- 数值纪律不变：新增阈值均标 `TODO_M05`（教派状态 30/局势 20-40-60-80/信息遗忘 1095 天/教义参数）。
- P2.4 清点：计划点名的平表已外提 8 张（绰号 81、建筑 29、单位 14、商品 57、灾害 12、建造门槛 30、特质 108、经济原型 11）；法律表原已是 JSON；其余“表”是逐类 switch/枚举映射/流程顺序（如 PersonalityDimensions、DnaLocus、GenerationStage），不是可编辑内容，不外提。

## D100 遗传双轨收口：GenomeInstance 为真源（P2.5 E）

- `CharacterManager.CreateCharacter` 有父母时先走 `GeneticsEngine.Reproduce`（父/母 GenomeInstance + 指定子代性别，确定性 System.Random 种子）生成子代基因组，再用 `LegacyDnaAdapter.ToLegacyData` 产出 `DnaData` 兼容快照；子代对象同时写 `genome` 与 `dna`。
- 内容缺基因组/父母基因组不可得时才回退旧 `DnaSystem.Inherit`，保证不会生成无基因人物；`GetGenome` 仍能把旧档 DnaData 懒转成 GenomeInstance，旧档可读。
- 表型/魅力/疾病等既有消费者继续读 DnaData 快照，行为不变；新代码可只读 genome。
- 测试：双亲子代同时有 genome 与 6 座 DnaData 位点。
- 未做：彻底删除 DnaData 字段（它仍是存档 DTO 与大量消费者的输入；删除需同批改存档与表型链，风险大于收益）。

## D101 法律人格效力（M5 身份轴）落地

- `LawDef` 增 `appliesTo/exemptIdentities`（`SocialIdentityFlags` 掩码）；`LawApplicability.AppliesTo`：豁免优先，`appliesTo=None` 表示不限身份。
- `CharacterIdentity.Of(character, realmId)`：按角色给出身份旗标（Clergy 只给教士，不再把 Noble 也算作教士），外政权人物补 `Foreigner`。
- `GameWorld.HasLegalExemption(realmId, characterId)`：查现行 `activeLawId` 对应定义，命中不适用/豁免即返回 true；`TryTrialCrime` 与教义罪行审判入口据此不启动司法程序。
- 内容：`privilege` 组新增 `clergy_forum`（教士法庭，`exemptIdentities=Clergy`）；默认未设为现行法，需推行后生效，既有行为不变。
- `DefaultLawCatalog.CloneLaw` 补齐两个新字段（否则内容加载后被克隆丢掉）；测试基准表同步新增该法。
- 测试：掩码豁免/限定范围；世界里推行教士法庭后教士豁免、平民不豁免；JSON 计数与字段对拍。
- §5.1 冲突 2 的“法律人格效力”欠账由此关闭。

## D102 删除 legacy GameSaveData，法律索引随内容重载失效

- `GameSaveData` 已无生产读写路径，仅作为旧 JSON 形态被测试引用；删除该 DTO，`RealmBasicSaveData` 一并消失；`TitleHoldingSaveData/TitleInstanceSaveData/ChronicleEntrySaveData` 移入 `SaveData.cs` 继续被活存档使用。
- `SaveJsonMigration` 只保留地图旧键迁移（`FromMapSaveJson`），删除 `FromGameSaveJson`；测试改用 `MapSaveData`。活存档唯一路径仍是 `SaveSystem + SaveData`。
- `DefaultLawCatalog.ResetLawIndex` 在内容重载/重置时清空 lawId 索引，避免用旧定义做人格效力/豁免判定。
- 验证：`EXIT=0`、`876/878`、零 `error CS`。

## D103 货币/稳定度写点全量收口 + 门禁

- 剩余直接写点全部改走 `RealmTreasury`/`RealmStability`：AI 补贴、文化建国加成、法律推行扣款、外交赔款/赠款、游牧收入、政治收入、政体更替稳定度。
- 新增 `RealmMutationGatewayTests`：扫描 `Scripts/Simulation/**/*.cs`，禁止 `realm.treasury/stability` 的直接赋值（报告 DTO、TileData、LawEffect 中间量等已知非 RealmData 目标除外）。以后新增绕过会红。
- 字段本身仍为 public（存档 DTO/大量读点），但写入路径已单源；把字段私有化需要同时改 RealmDTO 映射与读点，留作 C 的下一步。
- 验证：`EXIT=0`、`877/879`、零 `error CS`。

## D104 删除 UIManager 旧角色/家族面板双源（一个 UI 一个文件）

- `UIManager` 删除 `characterPanel/familyTreePanel/charNameText...familyTreeText` 等场景绑定字段与 `_characterList/_charIndex`，删除 `UpdateCharacterPanel/RefreshCharacterList/RefreshFamilyTreePanel/CurrentCharacterId/FillCharacterTexts/FamilySummary/PersonalitySummary` 旧实现。
- 角色/家族面板唯一实现为 `CharacterPanelView`/`FamilyTreePanelView`（已注册到 `UiPanelRegistry`）；UIManager 只保留打开/关闭/翻页的薄转调与 `charOpenButton` 入口（顶栏按钮仍可用）。
- 测试改为只验证 UIManager 的地块面板；角色面板由 `CharacterPanelViewTests` 覆盖。场景 YAML 中的旧字段名变为未知键，Unity 忽略，不再有第二套渲染路径。
- 验证：`EXIT=0`、`877/879`、零 `error CS`。

## D105 删除 legacy 地图存档迁移路径

- `MapSaveData`/`SaveJsonMigration` 无生产调用者（`SaveSystem` 只读 `SaveData`），删除两者；`HabitationSiteSaveData` 的规范键测试改用测试内 DTO，保留字段契约断言。
- 旧 `settlements/burgs` JSON 迁移路径实际已不可达（活档入口不读 GameSaveData/MapSaveData），删除后不再维护第二套地图 DTO。
- 验证：`EXIT=0`、`876/878`、零 `error CS`。

## D106 PopulationLedger：人口块写点单源（P2.5 C）

- 新增 `PopulationLedger`（Core.Data）：Ensure/Total/AddCount/Add/Scale/RemoveFromIndex/SplitToNewBlock/ChangeCulture/ChangeFaith/Prune；同属性合并、人口守恒。
- 迁移：MapActor 增减人口、文化同化/融合/分裂、传教改宗（缩放与拆分）、疾病减员、饥荒减员、劫掠屠杀、人口增长；`CultureTransmissionSystem.ConvertBlock` 变薄包装。
- 阶梯再平衡 `SocialDifferentiation` 仍保留自身 deposit/withdraw（它是按阶层重分配的算法内部量），在门禁中显式豁免并注明。
- 新增 `PopulationMutationGatewayTests`：扫描 `.count *=/+=/-=`，除 `PopulationLedger` 与 `SocialDifferentiation` 外禁止直接改人口。
- 测试：合并/守恒、拆分、改文化合并、减员与碎片清理。
- 验证：`EXIT=0`、`882/884`、零 `error CS`。

## D107 GenomeInstance 成为运行时遗传主路径（P2.5 E）

- `CreateCharacter` 新增 `genomeOverride`；父母生育/新生直接使用 GenomeInstance，不再生成 DnaData；表型由 `DnaSystem.ComputeExpression(genome, race)` 推导（显性/杂合/隐性方向保留，幅度不再每次随机）。
- 魅力加成改由 `DnaSystem.IsAppearanceHomozygous(genome, race)` 判断，不再读 DnaData 位点。
- `Procreate` 直接把子代 genome 传回 `CreateCharacter`，去掉“genome→dna→genome”的往返。
- `LegacyDnaAdapter` 现在只出现在 `DnaData.GetGenome`（旧 DnaData 输入/旧档迁移）与显式 `dna` 参数兼容路径；正常新生/读档不写 DnaData（存档本来就只存 genome）。
- 测试更新：子代仅有 GenomeInstance，`dna == null`。
- 未做：彻底删除 `DnaData` 类型（旧测试/迁移入口仍用），以及 `DnaSystem` 旧随机表达式（保留作兼容）。
- 验证：`EXIT=0`、`882/884`、零 `error CS`。

## D108 调度器 Compute→Apply 两相 + 影响力迁移（P2.6）

- `ISimulationScheduler.RegisterPhased(id, cadence, order, compute, apply)`：同一 tick 内先执行全部到期系统的 Compute，再统一执行 Apply（锁步读后写，不交错）；`SimulationScheduler` 的 Apply 不进预算采样（写相轻量），预算只控 Compute。
- `settlement-influence.daily` 改为两相：Compute 只产 `InfluenceField`，Apply 写 anchor 并缓存 `LastField`；`SettlementControlSystem` 不再内部调用 `UpdateControlTiers`。
- 测试：两相条目的 Compute 全部先于 Apply；多个两相条目按注册序 Apply；既有影响力测试保留。
- 验证：`EXIT=0`、`884/886`、零 `error CS`。
- 未做：其余重量级系统尚未迁移到两相（先完成一个可测消费者，避免空抽象）。

## D109 教义快照移出 Simulation（P2.5 F 第一刀）

- `DoctrineBindings/DoctrineBindingHost/DoctrineCrime/DoctrineIdentityRules` 从 `Simulation.FaithHost` 移到 `Content.Definitions`：教义解析只依赖内容表与 Core，不再反向依赖 Simulation。
- 命名空间改为 `MyriadCreation.Content.Definitions`；调用方改用 Content 命名（11 处引用）。
- 效果：Faith 叶子只出不可变快照（RELIGION_V2 的 F 原则），Simulation 仍使用它但不构成循环依赖。
- 验证：`EXIT=0`、`884/886`、零 `error CS`。
- 未做：Faith/Culture/Law 的适配器与 Host 文件夹尚未迁到独立程序集；这是 F 的剩余主体。

## D110 Host 适配层独立 + Host 文件夹退出 Simulation（P2.5 F）

- 新增 `MyriadCreation.Simulation.Hosts` 程序集：承载 `FaithContracts`/`CultureContracts` 两个契约适配器；通过 `Core.Contracts.SimulationHostRegistry` 的工厂注册，Simulation 只引用契约，不反向引用 Hosts（无 asmdef 循环）。
- `HostRegistration.EnsureRegistered` 在运行时由 `RuntimeInitializeOnLoadMethod` 注册；EditMode 用 `[SetUpFixture]` 显式注册。
- `GameWorld.Contracts` 的 Faith/Culture 查询/命令改为接口 + 注册表工厂，查询与命令共享同一适配器实例（保持既有测试语义）。
- 其余 Host 逻辑归入 `Simulation/Systems/{FaithRuntime,CultureRuntime,LawRuntime}`：Simulation 不再有 `*Host` 文件夹；法律运行逻辑仍属仿真层（不是适配器），不入 Hosts 程序集。
- 空 `FaithContextAdapter`（无调用者）删除；教义快照上一刀已移入 Content。
- 验证：`EXIT=0`、`884/886`、零 `error CS`。

## D111 架构解耦目标收口（C/E/F/P2.6）

- C：`RealmTreasury/RealmStability` 为唯一写入口，源码门禁阻断直接赋值；`PopulationLedger` 覆盖人口块增删/转移/改身份，迁移增长/饥荒/疾病/传教/文化/劫掠写点，门禁阻断绕过。
- E：新生/生育/运行时表型以 GenomeInstance 为主，`DnaData` 不再由正常路径生成；`LegacyDnaAdapter` 只出现在 `DnaData` 旧输入转换（旧档/测试），存档本身只存 genome。
- F：新增 `MyriadCreation.Simulation.Hosts` 程序集承载 Faith/Culture 契约适配器，`SimulationHostRegistry` 反转依赖；Simulation 不再含 `*Host` 文件夹，法律/信仰/文化运行逻辑归入 `Systems/*Runtime`。
- P2.6：`RegisterPhased` 提供 Compute→Apply 两相（全部 Compute 后统一 Apply），影响力场完成迁移并有顺序测试。
- 最终验证：`build.cmd` `EXIT=0`、`884/886`（2 个 Explicit 跳过）、零 `error CS`；`longrun` 2 seed×100 年 `1/1` 通过、`EXIT=0`。

## D112 程序化家族纹章（借鉴纹章生成思路，不复制实现）

- 新增 `Heraldry`：由 `familyId + 名称 + 建国年` 确定性生成 `pattern`（bend/chevron/cross/saltire/paly/quarterly/fess/pall）与三色（field/charge/detail），只存字符串，不依赖美术资源。
- `CreateFamily` 时 `Ensure` 写入；旧档/缺省按需补齐且幂等；`FamilySaveData` 增 `coaPattern/coaColors` 并往返。
- 测试：确定性、幂等、存档往返。
- 为什么不用参考项目代码：纹章规则可抽象成“确定性符号组合”，参考实现的资源/代码许可不明；这里只借模型。
- 城市俯视图：当前 `SettlementBlock` 有区划/面积/城墙数据但没有布局坐标；要做得先定义“块→俯视布局”的确定性算法与渲染层，属于独立子项目，暂不硬塞。
- 验证：`EXIT=0`、`887/889`、零 `error CS`。

## D113 纹章模型对齐 Azgaar/Armoria（MIT）

- 参考 Azgaar FMG（MIT）的纹章数据模型：`division`（perPale/perFess/perBend/perChevron/perCross/perSaltire/perPile/gyronny）、`ordinary`（bend/chevron/cross/saltire/fess/pale/chief/pall/bordure/canton）、盾形与三色。
- `Heraldry.Generate` 输出 `division|ordinary|shield` + `field|charge|detail`；底场与主纹章遵循“金属不压金属、颜色不压颜色”，`Classify` 暴露金属/颜色/污色分类。
- 仍不复制其图标/渲染资源；只借符号模型，家族创建/存档字段不变（复用 coaPattern/coaColors）。
- 城市俯视图：Azgaar 的 `burgs-generator` 生成聚落位置/人口/经济与 SVG 图标，不是街道级俯视布局；因此不按它做“城市俯视图”，需要自研布局。
- 验证：`EXIT=0`、`887/889`、零 `error CS`。

## D114 NPP：Earth Simulator 生态模型移植

- 从本机 `E:\SteamLibrary\...\Earth Simulator\EarthSimulator\ecology.js` 读取 Miami NPP 公式（温度 sigmoid + 降水指数 + 45/55°C 叶片上限），在 `World.Terrain.EcologyModel` 重新实现（不复制代码）。
- `TileData.npp` 落盘、`PlanetTerrainGenerator` 生成时计算；`CarryingCapacitySystem` 以 `0.5+0.5*npp` 缩放承载力（`npp=0` 视为旧档/未计算保持旧口径）。
- 测试：温度/降水双限制、高温封顶、承载力随 NPP 变化。
- 未做：NPP 驱动植被演替/食物链/饥荒（Earth Simulator 的 fauna 需要独立子系统）；TTHTOM 的 polity/office/flag schema 仍待接入。
- 验证：`EXIT=0`、`889/891`、零 `error CS`。

## D115 纹章/旗帜的条件性（用户裁定）

- 家族纹章**不是普遍存在**：它是文化习俗，取决于内容/事件更新。`CultureData.heraldryEnabled` 默认 false；`CreateFamily` 只有该文化启用时才生成纹章，否则 `coaPattern/coaColors` 保持空。
- 政权旗帜同样不是普遍存在：早期大多数政权只有**军旗**，现代意义上的“国旗”出现很晚且意义不同。规划中的 `BannerKind` 分 `None / MilitaryBanner / HouseholdBanner / StateFlag`；StateFlag 需民族主义/印刷/革命类革新与相应政体，不能给所有政权发国旗。
- 参考项目的旗帜生成（TTHTOM `flag_profile`）只用于有旗帜的政体，且先做军旗/家旗层，不把现代国旗当默认。
- 验证：`EXIT=0`、`889/891`、零 `error CS`；纹章改为按文化开关。

## D116 农业—食物链（P3.0）

- 产出由**耕作者 × 肥力 × NPP × 开发度**推导（`AgricultureYield`），不读繁荣度等抽象字段：`farmers * 0.03 * (0.2+0.8*fertility) * (0.5+0.5*npp) * (0.7+0.3*development)`。
- 只有 `SocialClass.Peasant` 计入耕作者；土地贫瘠（`fertility<=0.02`）、非陆地、未存在地块产出为 0，不得凭空产粮。旧档 `npp=0` 回退中性值 0.5，保持旧口径可玩。
- 作物写入地区 `TradeCenter` 的 `goodsId=0`（粮食），与既有口粮消费/饥荒处罚共用一条库存链，不另开“农业产出”字段。
- `ProduceResources` 修正：自然资源与农业分开门禁。此前 `resources==null` 会跳过整块地，导致无矿无木的地块永远不产粮。
- 校准：100 农民、肥力 0.6、NPP 0.5、开发 0.1 → 约 1.12/日，扣 100 人口粮 1.0 后略有盈余；肥力降到 0.5（旱年）→ 0.81/日，库存见底并触发饥荒轻罚。系数是校准值，调整需同时更新 `AgricultureYieldTests` 的方向断言（不断言具体数值）。
- 已知未做：食物篮子仍只吃 `goodsId=0`（肉/鱼/稻谷不参与口粮），季节/灾害只通过肥力间接影响；留待 P3.2 生态与灾害联动。
- 测试：`AgricultureYieldTests` 7 例（纯函数方向、NPP 旧档回退、入账守恒、旱灾饥荒、容量约束）；`EconomyConservationTests` 的缺粮夹具改为贫瘠地（`fertility=0`），避免农业自给掩盖饥荒前提。
- 验证：`EXIT=0`、`896/898`（2 个 Explicit 跳过）、零 `error CS`。

## D117 官职内容表与运行（P3.1 第一批）

- 参考 TTHTOM `polity_profile.central_offices` 的字段形态（rank/modules/appointment_order/candidate_gender/candidate_royal/term_years/salary/dismissal_resistance），只借 schema 与“职务=模块集合”的思路，不复制其内容/代码。
- 内容表：`StreamingAssets/Base/Polity/Offices.json`，8 槽位。`slot 0-5` 与旧 `OfficialOffice` 枚举顺序严格对齐（Governor/DistrictGovernor/Chancellor/Steward/Marshal/WarCommander），旧档整数键无需迁移即可读；新增 `6 审判官`、`7 宫廷学士`。
- `OfficeCatalog`：内容优先，Base 打底、Mods 按 slot 覆盖（在全部来源合并后统一刷新）；缺内容时回退内置六职，保证测试/工具环境可运行。重复加载整表替换，不静默合并两套口径。
- `OfficeSystem` 只做四件事：按内容表补缺（出身/性别过滤、角色优先序、同分按 characterId 稳定决胜）、任期到期/死亡离任、俸禄按日折算从国库支出（国库不足不付、不透支）、按模块查询在职官员。
- 存档：`RealmData.officeAppointedDays` + `RealmOfficeSaveData.officeAppointedDays`。旧档缺省为空 = 终身任职，避免“读档后所有官员同时到期”。
- 调度：`offices.daily`（优先级 26）每日补缺 + 任期检查 + 俸禄；战争结束仍保留即时补缺。
- 已知未做（下一批）：模块尚未接到提案/审案/征税/任免；`appointmentOrder` 的 `council` 目前只作为候选顺序标记，尚未强制议事会通过；罢免阻力只入表、未接罢免动作。
- 验证：`EXIT=0`、`906/908`（2 个 Explicit 跳过）、零 `error CS`；新增 `OfficeSystemTests` 10 例。

## D118 官职职权接线（P3.1 第二批）

- **提案权**：`LawRealmContext.IsCentralOfficeHolder` 改为查内容表模块——只有持 `law_proposal` 的官职（默认宰相）能推中央机构法；一个角色可能同时挂多个槽位，必须看完全部槽位再判否。表中不存在的旧槽位保持“任一官职”旧行为。
- **审案权**：`JudicialSystem.TrialCrime` 增加 `hasJudge`；政权没有持 `judiciary` 的在职官员时案件 `Dismissed`（法庭不成立），不是判无罪。GameWorld 调用点传入模块查询结果。
- **征税没有做硬门禁**：世界生成只给每个政权君主+配偶，若把“无 taxation 官员=无税收”接上，前十几年国库收入为 0，会直接摧毁现有经济与长跑。现有 `TaxSystem` 的税率/税基链保持不变；`taxation` 模块先作为“征收者身份/任免资格”的内容声明，等宫廷人物供给（P3.3/P3.6）补上再收紧。这是有意保留的欠账，不是遗漏。
- **任免/罢免**：`dismissalResistance` 只入表，尚未接动作层；`personnel` 模块待与 `ActionIds.AppointTitle` 一起接。
- 测试适配：`LawDecreePipelineTests` 的“中央机构 holder 可提案”改用槽位 2（宰相）；新增“区长官无 law_proposal 不能提案”“无审判官时驳回案件”两例。
- 验证：`EXIT=0`、`908/910`（2 个 Explicit 跳过）、零 `error CS`。

## D119 生态演替与野生群落（P3.2 第一批）

- 参考 Earth Simulator 的 `ecology.js`/`fauna.js`：植被向 NPP 潜力趋近、破坏快于恢复；野生群落跟随植被与人类压力。只借模型，不搬运代码/数据。
- 聚合口径：`TileData.vegetation`（0–1）与 `TileData.wildlife`（0–1，草食动物密度），**不存逐格物种清单**——物种层需要独立表与更大预算，暂不做，避免半套系统。
- `EcosystemSystem`：每月 O(N)、无随机。目标植被 = NPP × (1 − 0.75 × 人口压力)；压力 = 人口 / (200 + 800×植被)。植被恢复 0.02/月、退化 0.065/月；野生群落向 `植被×0.8×(1−0.9×压力)` 响应 0.03/月。速率与 Earth Simulator 的 GROW/DECAY 同量级，是模型常量而非平衡加成。
- 旧档兼容：`vegetation/wildlife` 为 0 时按 `npp` 惰性补齐（植被=NPP，野生=0.4×植被）；世界生成时直接写入初值。
- 存档：`TileData` 随 `SaveData.tiles` 整体序列化，两个新字段自动往返；`npp` 同样随地块落盘。
- 已知未做：狩猎/渔业尚未接入食物链（`wildlife` 不产肉）、物种与灭绝、火灾/放牧反馈；这些需要与 P3.0 食物篮子一起做，避免一次跨太大。
- 测试：`EcosystemTests` 6 例（旧档补齐、向 NPP 恢复、人口压力压低植被与野生、海陆边界、确定性、存档往返）。
- 验证：`EXIT=0`、`914/916`（2 个 Explicit 跳过）、零 `error CS`。

## D120 食物篮子与狩猎（P3.2 第二批）

- `GoodsDef.edible/nutrition`：口粮资格进内容表（`Goods.json` 中 0 小麦、1 肉类、2 鱼类、10 稻谷标 `edible`），盐/矿物即使归在 Food 类也不充饥。旧内容/测试夹具缺字段时 `nutrition` 按 1 处理，`edible` 缺省 false。
- `ProcessConsumption` 改为按货号升序吃“可食库存”，不再只看 0 号。库存不足时先吃光全部可食库存再进饥荒分支（沿用原语义，避免卡在 0<stock<need）。
- 狩猎：`EcosystemSystem.Harvest` 按人口取肉（人均日粮的 10% 为上限），产出与野生密度扣减同源；`EconomyManager.ProduceResources` 把肉写入 1 号货，和农业共用库存/仓容/保质期链。
- `EcosystemSystem` 的 `TileData` 参数改为 `ref`（`TileData` 是 struct，按值传会把演替写丢）；`Tick` 使用 `ref` 局部变量原地更新。
- 种间/物种层、渔业、火灾与放牧反馈仍未做：需要独立物种表与更大预算，暂不半途插入。
- 测试：新增 `Salt_IsNotEdible`、`CityWithOnlyMeat_DoesNotStarve`、`WildlifeHarvest_ProducesMeatAndReducesHerd`、`Harvest_TakesMeatAndReducesWildlife`、`Harvest_WithoutPeopleOrWildlifeIsZero`。
- 验证：`EXIT=0`、`919/921`（2 个 Explicit 跳过）、零 `error CS`。

## D121 建造令的 AI 调用者（P3.3 第一批）

- 现状：`ConstructionPlanSystem.CreateConstructionPlan` 只有 API 与存档，没有任何生产调用者；P3.3 首先补调用者。
- `AIController.TryPlanConstruction`：每 180 日（按 realmId 错峰）根据“是否在战 / 财政余量”选建筑（战→石墙 401，财政 <800→农田 100，否则集市 500），在开发度最高、该建筑类别等级最低的己方地块上调用统一 `CreateConstructionPlan`。不新建建造系统、不直接写 `buildingLevels`。
- 计划自带 treasury/construction_days 需求，财政门禁由 `CanBuildBuilding` 统一判定；国库不足时不会立项。
- 战斗/贸易/外交/迁徙仍按 D32 不走 Plan；`PlanType.Military` 的 §9.4 设想与 D32 冲突，以 D32 为准（战争归 Warfare/ManpowerSystem）。
- 顺带修两个潜在崩溃：`GetAvailableInnovations` 列表可能含 null（排序解引用），以及 `AIPersonality.preferredDomains` 未初始化时比较器 NRE；两者都是内容不完整/测试环境的真实路径。
- 验证：`EXIT=0`、`926/928`（2 个 Explicit 跳过）、零 `error CS`；新增 `ConstructionPlanAITests` 2 例。

## D122 S19 地图知识层（P3.5 第一刀）

- `MapKnowledge`：每政权一张位图（`byte[]`），只存“知道/不知道”，不存传闻强度；读取不写状态。
- 写入口三个：`SeedOwnership`（自己拥有的地块+一圈邻地，生成时播种）、`RevealRadius`（军队按 `scoutRange` 每月揭示，切比雪夫方形网格）、`Restore`（读档）。后续商队/探险只加写入口，不另开知识系统。
- 存档：`SaveData.realmKnowledge` 为 `RealmKnowledgeSaveData { realmId, bitsBase64 }`；坏 Base64 段只让该政权退回全未知，不让整档读失败。
- UI/密谋读取：`GameWorld.Knowledge`；P3.5 的 Intrigue 必须在“目标地块已知”条件下才允许立项（下一步接入）。
- 性能：MarkKnown O(1)，RevealRadius O(r²)，SeadOwnership O(N) 只在生成/月度跑；存储 = 每政权 ceil(N/8) 字节。
- 验证：`EXIT=0`、`926/928`（2 个 Explicit 跳过）、零 `error CS`；新增 `MapKnowledgeTests` 5 例。

## D123 政权旗帜与城市俯视布局（P3.4）

- 旗帜四态（`BannerKind`）：`None / MilitaryBanner / HouseholdBanner / StateFlag`，都是合法状态，不强制每个政权都有旗。
- 条件（中立表述，不绑定现实文明）：
  - 无君主/执政官 → `None`；
  - 已获得民族主义革新（内容 1017）且定居政体 → `StateFlag`；
  - 统治家族已有纹章（`CultureData.heraldryEnabled` 才会生成）→ `HouseholdBanner`；
  - 其余有君主的政体 → `MilitaryBanner`（早期默认，符合“先有军旗”）。
- 生成：`BannerSystem.Generate` 由 `realmId + 名称 + 类型` 确定性产出 `类型|布局` 与三色（field/charge/accent），遵循金属不压金属；不生成美术资源。类型变化才重算，否则保留。
- 存档：`RealmOfficeSaveData` 增 `bannerKind/bannerPattern/bannerColors`；旧档缺省 0/空 = 无旗。
- 城市俯视图：`CityLayoutGenerator` 只产布局数据（`CityLayoutPlan`：100×100 画布、按 `areaRatio` 的竖条街区、道路间隙、城墙外环），按 `blockId` 稳定排序，确定性、不存档、读档重算；渲染层后续把矩形光栅化成 Sprite。空聚落返回空布局，不抛异常。
- 未做：旗帜/城市布局的实际 Sprite 渲染与 UI 入口；`StateFlag` 的政体条件目前只有“定居”，共和/宪章政体细分等政体系统补齐后再收紧。
- 验证：`EXIT=0`、`937/939`（2 个 Explicit 跳过）、零 `error CS`（含 `BannerSystemTests` 6 例、`CityLayoutTests` 5 例）。

## D124 密谋计划复活（P3.5 第二刀）

- D98 的触发条件（S19 有写入/查询入口并入档）已满足；`PlanType.Intrigue` 重新启用，不是新建第二套情报系统。
- `IntriguePlanSystem`：立项要求目标人物在世、目标地块在发起政权的地图知识内；否则返回 null（信息不足不能凭空阴谋）。计划带 initiator 参与者，预计 30 日。
- 执行：目标死亡 → `target_dead` 失败；目标离开已知区域 → `target_lost` 失败；目标地块有军队 → `guarded` 失败；否则完成并写编年史。进度判定放在执行器内、先于 PlanSystem 的“progress≥1 自动完成”，避免有守卫也被自动判成功。
- 不引入“阴谋成功率”随机数或能力值加成：结果只由可观察条件（目标存活/知识/守卫）决定。
- AI 调用者：每 365 日（按 realmId 错峰）对“目标地块已知”的他国君主发起一次；没有已知目标就不行动。
- 未做：消息伪造/延迟传播、秘密与把柄、被察觉后的反向密谋；这些需要独立信息传播层，暂不硬造。
- 测试：`IntriguePlanTests` 4 例（未知目标不立项、目标死亡失败、无守卫完成、有守卫失败）。
- 验证：`EXIT=0`、`941/943`（2 个 Explicit 跳过）、零 `error CS`。

## D125 P3.6 内容/本地化/架构尾巴（本轮）

- 本地化：官职名新增 `office_Judge`、`office_CourtScholar`（en / zh-Hans / zh-Hant）；其他语言没有官职块时走 `Localization.Get(key, fallback)` 回退内容名，不硬填未翻译文案。
- 内容：官职表 `Polity/Offices.json`、群系资源 `Biome/BiomeResources.json`、商品口粮资格 `Goods.json` 已走内容层；徽章/旗帜条件当前在代码中（`BannerSystem`），因为它们是规则而不是可枚举内容，等政体/革新 schema 稳定后再外提为表。
- 存档：新增字段全部可选（`officeAppointedDays`、`bannerKind/bannerPattern/bannerColors`、`realmKnowledge`），旧档缺省值有明确语义（终身、无旗、全未知），不需要新 SaveVersion。
- 架构尾巴明确不做（有理由）：
  - `RealmData` 字段全面私有化：当前大量 Host/UI 只读访问，收益主要是封装，风险是跨 20+ 文件的机械改动；留给后续专门批次。
  - `DnaData` 删除：仍有旧档迁移输入，保留为兼容入口。
  - 法律 Host 再拆：P2.5 已按 Hosts 程序集反转，继续拆没有新消费者。
- `Exploration`（P3.3 剩余）：S19 已提供知识层，但还缺“远征实体/路线”这一过程载体；现在立项只能空转，继续按 D32/D99 暂不启用，等航海/远征系统。
- 验证：`EXIT=0`、`942/944`（2 个 Explicit 跳过）、零 `error CS`（本地化改动后复跑）。

## D126 基因组/物种内容化（D1）

- 纯定义（`GenomeDef/GenomeLocusDef/AlleleDef/AlleleTraitEffect/AppearanceStyleDef/AppearanceChannel/PigmentDef/SpeciesDef/SpeciesCategory/ReproductiveIsolation/SexChromosomeSystemDef/SexDeterminationSystem/GeneticInheritance/GeneticsContentPack`）从 `Simulation.Genetics` 迁入 `Content.Definitions/Genetics`：定义属内容层，引擎/目录留在 Simulation，符合既有程序集边界。
- `ContentDefinitionIndex` 新增 `Genome`/`Species` 两个 provider（`Base/Genetics/Genomes.json`、`Species.json`），Base 打底、Mods 按 id 覆盖；物种引用不存在基因组（且非内置 `genome_human`）时剔除并告警，不拖垮整包。
- `ContentRegistry` 只做桥接：把 `_definitions.Genomes/Species` 注册进 `GeneticsCatalog`，不另存一份定义。
- 修复 provider store 未接属性字典的 bug：`Offices/Genomes/Species` 之前写入临时字典，导致 `OfficeCatalog` 实际一直走内置兜底；现在内容表真正生效。
- `ContentPackageLayout` 支持 `Genetics` 目录；`DelegateContentProvider` 把 `Genetics/Genomes.json` 视为内容根标记（否则只有 Genetics 的 mod 会被当成“多包目录”拆错）。
- 复杂度：内容只在初始化读一次，运行期查字典 O(1)；无 tick 开销。
- 测试：`GeneticsContentIndexTests` 3 例（加载、Mod 覆盖、坏引用剔除）；既有 Offices/GOODS 内容测试保持全绿。
- 验证：`EXIT=0`、`945/947`（2 个 Explicit 跳过）、零 `error CS`。

## D127 身体构造/体表/代谢位点与表型（D2）

- `AlleleTraitEffect` 增加 `discreteTraitId/discreteValue`：离散性状由等位基因表达，不靠随机标签；加性通道（traitId/additiveEffect）继续用于隔热、护甲、体型、食性、耐温。
- 新增结构化表型 `BodyPlanPhenotype`（wingType/hornType/tailType/posture）、`IntegumentPhenotype`（skinType/insulation/naturalArmor）、`MetabolicPhenotype`（dietHerbivore/dietCarnivore/tempToleranceC/size），由 `PhenotypeResult` 暴露；`GetDiscrete` 供机制查询。
- `GeneticsEngine.ComputePhenotype`：离散性状按显性规则取等位基因值，缺位点回退中性默认（none/skin/biped、体型 1、食性 0.5、耐温 0）；加性位点折算为可解释生理量（体型 = 1 + 两份加性，耐温 = 两份加性 °C）。
- 人类默认基因组扩到 16 个位点：新增 body_plan（翼/角/尾/姿态）、integument（皮/隔热/护甲）、metabolism（体型/食性/耐温），人类等位基因都是中性值，不改变既有角色表现。
- 旧 `GenomeInstance` 数组短于基因组时，缺位点按 -1 处理并回退默认；D6 再做一次性补齐迁移与存档版本。
- 复杂度：表型计算 O(位点数)，纯函数、无随机；运行期只读。
- 测试：`BodyPhenotypeTests` 5 例（显性/隐性、加性生理量、缺位点回退、创始人与繁殖覆盖新位点）；旧迁移测试改为按默认基因组位点数断言，不再写死 6。
- 验证：`EXIT=0`、`950/952`（2 个 Explicit 跳过）、零 `error CS`。

## D128 表型→机制接线（D3）

- **角/爪/体型/天然护甲 → 个人战力**：`PhenotypeMechanics.ProwessBonus` 在 `CharacterManager.CreateCharacter` 中加到最后一次 `prowess` 推导之后；只读身体构造，不新建通用加成层。中性表型返回 0。
- **隔热/耐温 → 寒热健康损耗**：`CharacterData.DailyTick(day, year, ambientTempC)` 增加表型驱动的健康损耗；`CharacterManager.DailyTick` 接收 `ambientAtTile`，`CharacterSchedule` 由 GameWorld 注入 `tiles[tileIndex].annualTemp`。舒适区：`[-10 - 耐温 - 隔热×10, 30 + 耐温 - 隔热×5]`，损耗上限 0.5/日，避免极端气候一天致死。旧调用（不传温度）默认 20°C，行为不变。
- **翼型 → 斥候范围**：`DetectionContactService` 增加 `CommanderResolver`（GameWorld 注入人物查询），具翼指挥官的军队 `scoutRange` +2（膜翼）/+1（羽翼）；无翼 0。接入既有 `ComputeScoutRange`，不新建视野系统。
- **食性 → 口粮结构暂缓**：人口块没有物种字段（只有阶层），若按“统治种族食性”硬接会把全体人口当成一个物种。等人口块带物种归属后再做，先记欠账；本轮三条机制已满足验收。
- 测试：`PhenotypeMechanicsTests` 7 例（中性无加成、角爪体型加战力、隔热寒暑双向、翼型斥候、具翼指挥官实际扩大范围、酷暑实际掉血）。
- 验证：`EXIT=0`、`956/958`（2 个 Explicit 跳过）、零 `error CS`。

## D129 物种目录与纯内容驱动的瓦伊凡（D4/D5）

- `GeneticsCatalog.FindSpeciesForGenome`：由基因组反查物种（内容覆盖优先，`genome_human` 回退内置人类）；物种目录继续用 `GeneticsCatalog` 的注册表，不新建第二套。
- 生殖隔离沿用 `GeneticCompatibility.Evaluate`：同种可育 → 先判定；任一方 `reproductiveIsolation != None` 则跨种不可育；否则按父/母渗入率取较小值。内容表里的 `reproductiveIsolation` 是唯一开关。
- 新增真实内容：
  - `Base/Genetics/Genomes.json`：`genome_wyvern`（膜翼/角质角/长尾/四足/鳞皮/隔热/护甲/体型/肉食/耐温）与 `genome_drake`（无翼、角/鳞/长尾的近缘地龙），全部 10 个位点、固定等位基因频率。
  - `Base/Genetics/Species.json`：人类/瓦伊凡/地龙；瓦伊凡与地龙声明生殖隔离，跨种不可育。
- 代码没有任何 `wyvern`/`drake` 特判：翼、角、皮、尾、食性全部由基因组位点推导；`SpeciesWyvernTests` 用地龙反证“同属龙类但无翼位点优势等位基因就不会飞”。
- 复杂度：物种查询 O(物种数)（内容规模小），表型 O(位点)；无 tick 开销。
- 测试：`SpeciesWyvernTests` 5 例（内容加载、瓦伊凡表型、地龙反证、隔离矩阵、按基因组反查物种）。
- 验证：`EXIT=0`、`961/963`（2 个 Explicit 跳过）、零 `error CS`。

## D130 旧 GenomeInstance 结构迁移（D6）

- `GenomeInstance` 增 `genomeVersion`（旧档缺省 0）；`GenomeMigration.CurrentVersion = 2`。
- `GenomeMigration.Upgrade`：读档/取基因组时就地补齐到当前基因组位点数；旧位点原样保留，新位点优先取**中性等位基因**（加性 0，离散 none/skin/biped/short），没有中性项才取 `defaultFrequency` 最高者；并列取索引最小，保证确定性。
- 接线：`CharacterSaveData.ToCharacter()` 在还原后调用一次；`CharacterData.GetGenome` 对运行时旧实例也调用，避免绕过存档路径的旧数据漏迁移。
- 复杂度 O(位点数)，只在读档/首次取基因组时发生；已补齐实例直接返回，不重复分配。
- 测试：`GenomeMigrationTests` 6 例（补齐长度、旧位点保留、新位点中性、幂等、JSON 往返、迁移后可繁殖、GetGenome 路径）。
- 验证：`EXIT=0`、`967/969`（2 个 Explicit 跳过）、零 `error CS`。

## D131 DNA/物种目标收口（D7）

- 表型缓存：`CharacterData.GetCachedPhenotype` 在基因组不变时只推导一次，`DailyTick` 的寒热结算与机制查询共用；`SetPhenotypeCache` 在创建角色时复用已算表型，`GetGenome` 迁移/替换基因组时清空缓存。避免百年长跑里“每人每天重算 16 位点”的分配与 CPU 浪费。
- 最终验证：`build` 971 例、969 通过、0 失败、零 `error CS`（2 例 Explicit 跳过）；`longrun` 2 seed×100 年 `1/1`、`EXIT=0`。
- 交付范围对照 `DNA_SPECIES_PLAN.md §4`：
  1. 基因组/物种内容表可加载、Mod 覆盖、坏引用剔除 — D126/D129；
  2. 新位点可遗传/突变/推导表型 — D127 + 突变测试；
  3. 三条机制接线 — D128（战力/寒热/斥候）；
  4. 瓦伊凡纯 JSON、无物种特判 — D129；
  5. 旧档迁移、可繁殖、存档往返 — D130；
  6. 文档与最终验证 — 本条。
- 未做（明确欠账）：食性→口粮结构（人口块无物种字段）；逐格物种丰度/食物网；3D/DNA 直接建模。

## D132 宫廷人物供给与征税硬门禁（P4.0）

- 世界生成末段为每个政权创建 3 名宫廷人物（Noble/Scholar/Military，成年、同文化、非君主家族），由 `CreateInitialCourtiers` 负责。**必须在所有依赖全局 Random 的生成步骤之后调用**：`CreateCharacter` 会消耗全局随机数，早调用会改变地图/聚落/初始单位结果（本轮首次实现踩到，已修正）。
- 生成结束调用 `EnsureOfficeHolders`，开局官职即可被担任；`offices` 调度从月度改回每日（优先级 12，早于政治 15），已满时只遍历槽位，空槽才扫候选。
- 恢复 `taxation` 硬门禁：`PoliticsSimulationSystem` 查 `OfficeSystem.HasModuleHolder(..., taxation)`；无征税官时 `EconomyManager.SettleTaxes(..., hasCollector:false)` 返回 0，不是税率归零。
- 测试适配：战争/议事测试改用 `WarDecisionMode.SkipConsultation` 隔离议事变量；`CouncilConsultationTests` 在构造议事会前清空自动填充的官职，避免人数漂移。
- 验证：`EXIT=0`、`973/975`（2 个 Explicit 跳过）、零 `error CS`；`longrun` 2 seed×100 年 `1/1`、`EXIT=0`（税收硬门禁未摧毁经济）。

## D133 远征实体与探索计划（P4.1）

- 新增 `Expedition`（Simulation.State）：owner/leader/home/current/route/cursor/supplies/state/failReason；路线在立项时用八向 BFS 一次算好，运行期只推进 cursor，不每日重算寻路。
- `ExpeditionSystem`：每日扣 0.2 补给、移动一格、按 `RevealRadius=1` 揭示地图知识；补给耗尽 → `supplies` 失败；同格有他国军队 → `intercepted` 失败；抵达终点 → Completed；失败/完成都写编年史。
- `ExplorationPlanSystem`：立项要求领队在世、目标为陆地、BFS 有路；创建远征并把 `plan.targetId` 指向远征 id；进度由 `routeCursor/route.Count` 驱动，远征失败/完成映射为计划 Fail/Complete。
- 调度：`expeditions.daily`（优先级 29，早于计划 30）；`GameWorld.expeditions` 字典 + 自增 id。
- 存档：`ExpeditionSaveData`/`ExpeditionPersistence`，`SaveData.expeditions`；旧档为 null 时保持空表；读档恢复 id 计数。
- 复杂度：路线 BFS O(N) 仅在立项时；每日 O(远征数×1)；知识揭示 O(r²)。
- 测试：`ExpeditionTests` 4 例（立项+完成+知识揭示、补给失败、拦截失败、DTO 往返）。
- 验证：`EXIT=0`、`977/979`（2 个 Explicit 跳过）、零 `error CS`。

## D134 城市俯视 Sprite 与独立面板（P4.2）

- 布局类型从 `World.Settlement` 迁到 `Core.Data`，输入改为 `CityBlockSpec`（blockId/areaRatio/districtType/isWall/enabled）：World 不再被 Rendering/UI 反向依赖；`SettlementBlock` 映射留在 `SettlementQueryAdapter`。
- `ISettlementQuery.GetSettlementBlocks(anchorId)` 返回纯 DTO `SettlementBlockRowDto`；GameWorld/ReadModel/Adapter 三层透传，Fake 与测试同步。
- `CityLayoutRenderer`：布局→RGBA32 纹理（街区按区划上色、道路间隙为背景、城墙外环 2px）；`RenderCached` 按 key 做 LRU（默认 8），同布局同图；纹理按需生成、不参与主 tick。
- UI：新增 `CityViewPanel`（一个 UI 一个文件），实现 `IUserInterfacePanel`，由 `UIManager.RegisterRuntimePanels` 创建并注册到 `UiPanelRegistry`；`SettlementDetailPanel` 底部新增“城市视图”按钮，调用 `UIManager.OpenCityView`；无区块/无聚落显示合法空态。
- 复杂度：布局 O(B log B)，纹理 O(W×H)，缓存 O(1)；缓存淘汰时销毁旧纹理。
- 测试：`CityViewTests` 4 例（纹理确定性、缓存命中/淘汰、面板注册+空态、有区块标题/渲染）。
- 验证：`EXIT=0`、`981/983`（2 个 Explicit 跳过）、零 `error CS`。

## D135 渔业、火灾、放牧反馈（P4.3）

- `TileData.fishStock`（沿海 0–1）：生成时沿海给 0.8；`EcosystemSystem` 月度向 `0.8×(1−0.5×人口压力)` 恢复；`HarvestFish` 按人口需求捕捞，产量与鱼群扣减同源；`EconomyManager.ProduceResources` 写入 2 号货（鱼），与狩猎/农业共用库存链。
- `TileData.livestock`（0–1）：月度向 `min(1, 人口/800)` 趋近；放牧压力按 `MaxGrazingShare=0.3` 压低目标植被；无新阶层/新系统。
- 火灾：`ShouldBurn` 只对“陆地、植被≥0.7、年降水<500mm、年均温≥20°C”的地块按 `tileIndex×year` 确定性 hash 判定；`Burn` 烧掉植被/野生/牲畜；`EcosystemSystem.Tick` 在演替后处理，随后按非火灾年恢复。阈值是模型常量，不是平衡加成。
- 复杂度：捕鱼/火灾都在既有月度 O(N) 循环内；每个地块 O(1)。
- 旧档：新字段缺省 0，沿海旧档鱼群为 0（需一次生成/事件补种；不影响存档读取）。
- 测试：`EcologyExtensionTests` 5 例（沿海捕鱼、鱼群恢复、放牧压低植被、火灾确定性/恢复、字段往返）。
- 验证：`EXIT=0`、`986/988`（2 个 Explicit 跳过）、零 `error CS`。

## D136 生态物种表与物种池（P4.4）

- 新增 `Content.Definitions.EcologySpeciesDef`/`EcologySpeciesCatalog`：生态物种只描述承载/捕猎有意义的性状（role/habitat/bodySize/fecundity/diet），与遗传 `SpeciesDef` 通过 `speciesId` 对齐，不复制遗传定义。
- `Base/Ecology/Species.json`：森林（鹿/狼）、草原（羚羊/野牛）、荒漠（骆驼）、湿地（野猪）、苔原（驯鹿）、海岸（鱼群）、通用（野兔）；`ContentDefinitionIndex` 新增 `EcologySpecies` provider，Base 打底、Mods 按 id 覆盖。
- `EcosystemSystem`：`HabitatOf` 把群系归为 forest/grass/arid/wet/tundra/coast/generic；野生承载 × `CarryingFactor(habitat, herbivore)`（含体型/繁殖/食性），捕猎产出 × `HuntYieldFactor`（最大体型）；鱼群承载/捕捞 × `CarryingFactor("coast","fish")`。
- 不存逐格物种数组：物种池按栖息地查表，承载/捕猎是池内性状的纯函数；空表返回 1，保持旧行为。
- 复杂度：内容只在初始化读一次；运行期每组地块 O(池大小)（池很小），无 tick 额外分配。
- 测试：`EcologySpeciesTests` 4 例（内容加载/栖息地分类、承载与捕猎差异、Tick 下森林>荒漠、Mods 覆盖）。
- 验证：`EXIT=0`、`990/992`（2 个 Explicit 跳过）、零 `error CS`。

## D137 P4 欠账收口验证

- `build`：994 例、992 通过、0 失败、零 `error CS`（2 个 Explicit 跳过）。
- `longrun`：2 seed × 100 年 `1/1`、`EXIT=0`。
- 对照 `P4_DEFERRED_PLAN.md §4`：
  1. 宫廷/官职/征税：开局 3 名宫廷人物、生成末段填官职、`taxation` 硬门禁、移除后 0 税收与补缺恢复（D132 + `CourtAndTaxGateTests`）。
  2. 远征：BFS 路线、知识揭示、补给/拦截失败、计划完成、DTO 与 Persistence 往返（D133 + `ExpeditionTests`）。
  3. 城市视图：Core 布局、确定性纹理、LRU、`CityViewPanel` 注册与空态、聚落面板入口（D134 + `CityViewTests`）。
  4. 渔业/火灾/放牧：`fishStock` 产 2 号货、火灾确定性/恢复、放牧压植被（D135 + `EcologyExtensionTests`）。
  5. 生态物种表：Base/Mods 加载、承载/捕猎受体型/繁殖/食性影响（D136 + `EcologySpeciesTests`）。
  6. 最终验证与文档同步：本条。
- 明确未做（不在 P4 范围）：逐格物种个体/完整食物网、3D 城市模型、远征 UI 入口、旧档沿海鱼群补种。

## D138 默认世界自然基线（P5.0–P5.1）

- **撤回 P4.0 的“开局政权 + 3 名宫廷”前提**：世界生成不再预置政权、君主、配偶、宫廷、官职、国教、高祭司、军队或玩家政权。`P4.0` 的“无征税官则无税”方向保留，但“谁有征收权”改由行政区划与仓储机制决定。
- `WorldSetupOptions.CreateDefault()` 改为自然基线：`generatePolities=false`、`initialPolityCount=0`、`generateSettlements=true`、`initialSettlementCount=-1`、`generateInitialUnits=false`。聚落是人群，不是国家。
- `CreateStandard()` 明确为**沙盒预置**：3 个政权、君主+配偶、国教、高祭司=君主、一支军队、`PlayerRealmId=0`；仅供测试/调试，不是默认新游戏。
- 新增 `StateFormationSystem`（月 tick，优先级 37，规则判定）+ `StateFormationHost`（写入）：无主聚落存在 ≥8 年、人口 ≥200、开发 ≥6、地区仓储 ≥人口 90 天口粮时，自然形成一个政权；每月最多一个，按 `anchorId` 稳定排序。
- 建国时：领土=聚落地块+最多 2 块同省无主邻地；首领由当地人口产生（`CharacterManager.CreateFoundingLeader`，含家族/配偶）；地方显贵按人口比例产生（1 人/约 120 人，封顶 5，`SeedFoundingNotables`）；`treasury=0`、`stateReligionId=-1`、`stability` 取聚落稳定度、`centralization` 由文化阶段推导。**删除 `ApplyPathBonuses` 的 stability=55/treasury=2000 等硬加成**。
- 关键前置 bug：`AnchorGenerator.CreatePair` 未把 `SettlementData.anchor` 指向刚创建的 `AnchorData`，导致生成期 `settlement.tileIndex == -1`，初始人口被写进 -1 号地块；城市人口快照为 0，180 天后被当成“人口流失”废弃。现已在 `CreatePair` 中回填 `anchor`，并在 `SeedPopulation` 用聚落开发度把地块开发度抬到 0–1，避免城市按未开发土地产粮。
- 测试：`NaturalEmergenceTests`（默认世界 0 政权/0 角色/有聚落；够格建国；无剩余/太年轻不建国；官职门槛；配偶/平民不得任官）。验证：`EXIT=0`、`1005/1001`、零 `error CS`。

## D139 官职随制度与人口出现（P5.2）

- 删除世界生成与旧档兜底的 `CreateInitialCourtiers` 调用；`CreateInitialCourtiers` 降为**测试/沙盒显式播种**工具，生产路径不得调用。
- `OfficeDef` 新增内容门槛：`minTiles/minPopulation/minCentralization/minCultureStage`（0=不限，旧内容/Mods 兼容）；`Offices.json` 为 8 个官职补齐门槛（地方长官 2 地/150 人，宰相 6 地/600 人/中枢 0.25/文化阶段 2 等）。
- `OfficeSystem.FillVacancies` 增加 `OfficeRealmContext`（实际控制地块、人口、中枢、文化阶段）；`GameWorld.EnsureOfficeHolders` 只在存在空槽时做一次 O(N) 地块扫描构造 context，满编时不扫全图。
- 候选资格排除 `Ruler/Spouse/Heir/Commoner/Courier`；配偶不再因“有一个活人”自动成为宰相。
- `InitializeDefaultRealms` 生成后只建立行政区划，不填官职；官职由每日 `offices.daily` 在政权出现后按门槛补缺。
- 测试：`CourtAndTaxGateTests`（生成后 0 宫廷/0 官职；显式播种后才补缺）、`NaturalEmergenceTests.OfficeThresholds_RequireTerritoryAndPopulation`、`SpouseAndCommoner_AreNotOfficeCandidates`。

## D140 机制化税收（P5.3）

- 删除 `EconomyManager.SettleTaxes` 与 `TaxSystem.CalculateTileTax` 的 `fertility×development×10×人口×秩序×税率` 抽象税基；不再直接往 `realm.treasury` 加“算出来的税额”。
- 新增 `TaxCollectionSystem`：
  1. **征收资格**：地区属于某行政区划，且该区划有在世持有人（首都级区划允许君主直领，但只限首都所在地区）；没有行政区划/持有人就没有征收。
  2. **征实物**：只从地区 `TradeCenter.inventory` 取真实货物；按 `TaxSystem` 类别税率（农业/畜牧/矿业/工艺/奢侈/盐专营）；先扣人口 90 天口粮 `reserveDays`，只征剩余；食用货与非食用货分别处理。
  3. **运输损耗**：按地区中心到首都的曼哈顿距离 × `transportLossPerTile`（上限 50%），实际入库=征收量×(1−损耗)。
  4. **货币化**：只有 `CurrencyStage >= MintedCoin` 且当地市场有真实需求时，才把**非食用**货物按 `TradeCenter.GetGoodsPrice` 卖出，销售量受 `localDemand` 限制；所得计入 `RealmTreasury` 并记 `tax` 流水。物物交换阶段不产生货币税。
  5. **实物流水**：`TaxReceiptLedger` 记录政权/日期/地区/货物/入库量，供 UI 与长跑断言。
- `PoliticsSimulationSystem` 每日调用 `EconomyManager.CollectTaxes`，法律/法令的征收强度乘子在该结算点消费；不再直接 `RealmTreasury.Add` 抽象税额。
- 沙盒预置政权从 `MintedCoin` 开始（便于测试/调试货币税）；自然政权仍从 `Barter` 开始。
- 测试：`TaxSingleSourceTests`（税率单源、高税率多征、无行政区划不征、90 天口粮保护、物物交换无货币/铸币+市场才有货币）、`CourtAndTaxGateTests`（实物从地方仓储进国家仓、移除持有人停征/恢复）、`BudgetReportTests`（真实售货产生 tax 流水）、`LawEffectRuntimeTests`（征收强度乘子按实物量缩放）。
- 验证：`EXIT=0`、`1005/1001`、零 `error CS`。

## D141 P5 收口验证（2026-11-14）

- **全量 EditMode**：`EXIT=0`、`1004` 例、`1001` 通过、`0` 失败、零 `error CS`（3 个 Explicit 按需跳过）。
- **自然世界 100 年长跑**：`NaturalEmergenceTests.NaturalLongRun_FormsRealmOfficesAndTaxReceipts`（1 seed × 100 年，48×24，`StateFormationSystem.MaxRealms=8`）通过，耗时 187.8s；长跑过程中出现过政权、官职与 `TaxReceiptLedger` 实物税流水。
- **施工中修复的前置 bug**：
  1. `AnchorGenerator.CreatePair` 未回填 `SettlementData.anchor`，初始人口写进 -1 号地块，城市人口快照为 0、180 天后被废弃；
  2. 聚落地块开发度为 0，城市按未开发土地产粮，产出低于口粮；
  3. `currentDay` 每年回绕，建国年龄与 `foundingTick` 必须用 `currentYear*365+currentDay`；
  4. Unity/Mono 的 `Dictionary` 在改写已有键时也递增 version，边枚举边 `RemoveGoods`/同键赋值会抛 "Collection was modified"；
  5. 税收按政权全图扫描是 O(政权×地块×天)，改为只扫行政区划所在地区的 16 格。
- **自然政权上限**：小地图默认最多 8 个自然政权（`MaxRealms=8`），是实体规模/性能上限，不是历史规律；大地图可另行配置。
- **仍留欠账**：营地补给无来源、`SandboxSpawnSystem` 随机地块造人、稳定度回归/种族常数/聚落财富只减不增、铸币发行与在途运输队列。

## D142 聚落生命周期闭合（P6）

- **营地补给有来源**：`CampData.Tick` 不再只消耗；每日从所在地块获得农业劳动产出（`AgricultureYield.ComputeForLabor`）+ 狩猎（`EcosystemSystem.HarvestForPeople`）+ 捕鱼（`HarvestFishForPeople`），产出从地块植被/野生/鱼群真实扣减。补给消耗统一为 `0.01/人/日`，与人口口粮同单位（原 0.1 是 10 倍口径错误）。营地能在有产出的地块活过 5 年并把 `permanence` 推到 100，进而可演化为聚落；无产出地块仍会废弃。
- **人口迁移替代随机造人**：`SandboxSpawnSystem.TrySeedPopulation` 改为从人口 > 承载力 1.1 倍的源地块，向邻近可承载地块移出约 10% 人口；源地块按 `PopulationLedger.RemoveFromIndex` 扣减、目标地块按 `PopulationLedger.Add` 增加，总人口守恒；没有过载源/合适目标就不新增人口。原“随机地块凭空加 4–16 人”删除。
- **聚落财富来源**：商队到货时按实际入库货物的 `baseValue` 计成交价值，其中 5% 留在目的地聚落 `wealth`（仓储/卸货/交易服务）；没有聚落/没有成交就不加。
- **聚落开发来源**：`SettlementSimulationSystem` 每日按人口规模产生的建设劳动推进 `development`（`gain * deltaDays * 0.01`），不再只减不增。
- 测试：`SettlementLifecycleTests` 4 例（营地正反向、迁移守恒、无过载源不造人）。验证：`EXIT=0`、`1006/1003`、零 `error CS`（3 个 Explicit 跳过）。
- 仍留欠账：完整市场价格/货币流通、迁徙路线寻路、营地仓储上限、聚落财富的消费端。
- **长跑回归**：P6 改动后 100 年自然长跑通过（189.0s），P5 自然建国/官职/实物税流水仍成立。

## D143 P7.0 时间尺度与 200 年建国周期（2026-11-14）

- **五档倍速单源**：新增 `GameSpeedScale`（App.Contracts）`{1,2,5,10,30}`、暂停 0、上限 30，`Clamp/IndexOf/Next`；`GameManager.SetGameSpeed` 与 TopBar 循环按钮共用，旧 1x/2x/3x 按钮运行时隐藏。测试 `GameSpeedScaleTests`。
- **建国门槛**：聚落年龄 ≥200 年、人口 ≥800、开发 ≥15、地区仓储 ≥180 天口粮；`MaxRealms=8`。`NaturalHundredYears_NoRealmBeforeStateCycle` 与 `NaturalLongRun_FormsRealmOfficesAndTaxReceipts` 通过。
- **世界气温公式修正**：`ComputeBaseAnnualTemperature` 原按全表归一化高程 ×65℃ 罚海拔，默认世界均温 -28.7℃、半图为冰盖；改为相对海平面高程 ×45℃，破碎化补算同口径。修复后均温约 0℃、冰盖约 23%，肥力 p90 0.5。
- **生成期肥力一致性**：气候重算/破碎化后按当前群系把肥力夹到潜在值（`ClampFertilityToCurrentClimate`），并在气候模拟改群系时同步夹取；不再出现“沙漠地块肥力 0.8、潜力 0.02”。第二套气候模型（`PlanetClimateSimulator`）不再重判群系，气候模型统一列为 P7.5 欠账。
- **承载力机制化**：`2400 × 地形 × NPP × 开发 × 肥力`；农业 NPP 对河流/海岸设灌溉下限（0.65/0.45）；人口超载由“增长率归零”改为马尔萨斯净减少。
- **人口与秩序**：修复 `PopulationTick` 先缩放再写回旧块导致增长被覆盖的 bug；自然增长从 0.002/日（≈73%/年）降到 0.00003/日（≈1%/年）；稳定/秩序每月向 50 恢复；未初始化的文化渗透按中性 50。
- **食物链**：可食货列表惰性重建 + 兜底商品表显式 `MarkEdible`；饥荒与消费统一按经济系统的可食货清单与营养折算；饥荒线改为“全区不足 7 天且缺口 >50%”，死亡率随缺口（≤2%）；出口保留本地 180 天口粮；主粮储存期 1800→7300 天；**口粮独立仓容**，非食用货最多占共享仓容 60%，避免矿石/木材把粮食挤到无法入库。
- **聚落选址**：省治落在省域内“肥力×NPP×水”最高地块，额外村落从地力前 1/3 抽取；初始人口按选址得分平方给（40 + max×score²），不再把两千人塞进干旱海岸。
- **其他长跑 bug**：蝗群改为“到达新地块才结算一次”（原 -2.0/日直接清零）；营地演化聚落时 `fortifiedOutpostData` 空引用；迁移只搬“超过承载 1.1 倍的部分”，每次 ≤2%。
- 测试：`GameSpeedScaleTests`、`SoilRecoveryTests`、`SwarmDamageTests`、`AgricultureYieldTests`（旱年场景改用肥力 0.1）、`EconomyConservationTests.InitiateTrades_KeepsLocalFoodReserve`、`SettlementLifecycleTests`（过载源 1200 人）。
- 验证：100 年无政权通过（101.4s）；220 年自然长跑出现政权/官职/实物税流水通过（202.6s）；全量 EditMode：`EXIT=0`、1021 例、1013 通过、0 失败、零 `error CS`（8 个 Explicit 按需跳过）。
- 欠账（P7.1/P7.6）：革新数量与研究速度、仓储设施化（粮仓/盐仓/金库/货栈分级与升级配方）、第二套气候模型合并、30x 下的事件队列压力测试。

## D144 P8.0 历法与时间尺度（2026-11-14）

- **GameCalendar 成为日/年/季节唯一来源**：`hoursPerDay`（自转，默认 24，仅显示与昼夜推导）、`daysPerYear`（公转，默认 365）、`seasons`（默认 4，边界按年长/季数计算）、`ticksPerDay`（默认 1，世界模拟以“日”为原子步长）、`daysPerTick`（史前快进/高倍速批处理）。提供 `SeasonIndex/AbsoluteDay/YearOfAbsoluteDay/DayOfYearOfAbsoluteDay/HourOfDay`。
- **五档速度语义**：`GameSpeedScale` 的 1/2/5/10/30 表示“游戏日/现实秒”（`tickInterval=1s`、`daysPerTick=1` 时）；30x 上限不变。史前跨度不靠继续抬高 `Time.timeScale`，而靠 `daysPerTick` 批处理。
- **自转/公转是两个世界参数**：`WorldSetupOptions.calendar` 提供 `hoursPerDay`（自转）与 `daysPerYear`（公转），新局克隆到 `GameWorld.calendar`；`PlanetClimateSimulator` 读 `DiurnalRangeFactor = sqrt(24/hoursPerDay)` 调整昼夜温差（转得快温差小、转得慢温差大），公转通过季节长度/年长影响所有按年系统。完整气候耦合仍留 P8.3。
- **调度器 cadence 改为区间累计**：Entry 记录 `elapsedDays`，首次按 `(day-1) % interval` 补齐相位，之后按 `deltaDays` 累加；`daysPerTick=30/90` 时月度/季节/年度系统不会因跳日漏触发。`LongTerm` 间隔读 `SimulationScheduler.DaysPerYear`。
- **修复“时间双推进”**：`GameTick` 与 `RunDiagnosticDays` 原来先直接调用 `AdvanceTime()`，调度器里的 `simulation.time.daily` 又推进一次，长跑实际以两倍速度老化（这也是 P7 诊断里“150 年就出现政权”的来源）。现在只由调度器推进一次。
- **替换运行时裸 365/91**：`OfficeSystem`、`LawEffectRuntime`、`WarRules`、`WarJustificationSystem`、`DiplomacyManager`、`CombatManager`、`SuccessionSystem`、`PoliticsSimulationSystem`、`StateFormationSystem`、`SettlementEvolutionSystem`、`CharacterManager`、`GameWorld.Budget/Simulation`、`DisasterSystem` 等改用 `calendar.AbsoluteDay/daysPerYear` 或 `GameCalendar.Default*`；运行时 grep `365/91` 只剩日历自身。
- 测试：`GameCalendarTests`（4）、`SimulationSchedulerCadenceTests`（4，含 30/90/365 跳日）、`CalendarIntegrationTests`（2 + 100 年 Explicit：365 与 360 天两套各 100 年）。
- 验证：全量 EditMode `EXIT=0`、1035 例、1026 通过、0 失败、零 `error CS`（9 个 Explicit 跳过）；100 年双历法回归通过（81.1s）。
- 说明：5000–7000 年不作为时间门禁；P8.1 的城市/政权只由机制涌现，该区间是文献校准带（Zeder 2011、Çatalhöyük 7400–5600 cal BC、Uruk 晚第五至第四千年、Yoffee 2005、Trigger 2003 等，见 P8 计划 §6）。

## D145 P8.1 城市与政权的机制涌现（2026-11-14）

- **取消年份门禁**：`StateFormationSystem` 删除 `MinSettlementAgeYears` 与 `ageDays` 检查，不再读世界/聚落年龄；门槛只剩可指认的物质条件：城市形态、人口 ≥800、开发 ≥15、地区仓储 ≥180 天口粮；`MaxRealms=8` 仍是实体规模上限。
- **城市形态在既有系统内完善**：不新建系统，`SettlementEvolutionSystem.TryUrbanize` 负责村镇→城市；条件为定居、人口 ≥1200、开发 ≥20、有市场、营建就绪、地区可食库存 ≥人口×180 天。成立时写编年史 `settlement_urbanized`，并记录 `FirstCityYear` 观测值。
- **世界生成不再预置城市**：`AnchorGenerator` 的省中心与港口由 `SettlementForm.City` 改回默认村镇；城市必须由机制在运行时出现（此前 P7.0 让每个省治开局即城市，等于绕过整条演化链）。
- **政权形成也去年龄化**：`StateFormationHost` 记录 `FirstRealmYear`；建国仍由 `StateFormationHost` 创建开国首领与 Household（既有 P5 设计），首领不是额外数值门槛。
- **批处理等价性**：`EconomyManager.DailyTick(int days)` 按实际跨天数缩放产粮/资源产出、口粮与盐消费、腐损（`(1-日损)^days`）；`EconomySchedule` 传 `context.deltaDays`。贸易发车与商队移动仍按 tick，标为已知近似。
- **诊断推进语义修正**：`RunDiagnosticDays(n)` 现在推进恰好 n 天（内部 `ceil(n/daysPerTick)` 个 tick），此前 `daysPerTick>1` 时会把一次调用当成一天、实际推进 n×daysPerTick 天。
- **观测而非配置**：新增 Explicit 测试 `NaturalLongRun_ObservesFirstCityAndRealmYears`，48×24、seed 4242、`daysPerTick=30`、窗口 7000 年，输出 `firstCity/firstRealm` 年份。
- **观测结果**：`firstCity=109`、`firstRealm=109`（worldYear=109，58 聚落、2 城、1 政权）。原因可指认：默认世界开局即为有市场的定居村镇（人口数百、开发 20–50），距 1200 人城市只差约一世纪的人口增长；5000–7000 年是“从采集基线到城市”的文献校准带，本作当前开局已跳过采集阶段。
- 测试：`SettlementUrbanizationTests` 4 例；`NaturalEmergenceTests.TooYoungSettlement_DoesNotFormRealm` 改为 `ZeroAgeCity_CanFormRealm`；旧的“100 年内无政权”断言随年份门一并删除。
- 验证：全量 EditMode `EXIT=0`、1039 例、1030 通过、0 失败、零 `error CS`（9 个 Explicit 跳过）；7000 年观测窗口在 109 年即满足城市与政权，长跑 4.3s。
- 欠账：市场目前只在生成期置位、运行时没有“市场涌现”机制；开局村镇的初始开发度仍是生成常量。把开局改为营地/游群基线、让市场随人口与交换涌现，是逼近文献校准带的正路。

## D146 P9.1 革新目录扩容（2026-11-14）

- **规模**：`Innovations.json` 由 186 条扩到 **446 条**；26 个领域全部 ≥10（原先文字/宗教/教育仅 1–2 条）；era5（1500 后）由 2 条扩到 64 条。
- **新增内容**：史前生计（植物驯化、鱼梁、火塘管理、地穴居所）、文字谱系（陶符、楔形、圣书体、字母、纸张书写）、数学（位值制、零、代数、三角、概率）、神学（神谱、创世叙事、救赎论、正统教义、宗教改革）、法律（习惯法、判例、证据规则、契约法、商法、国际法）、建筑（土坯、石砌、城墙、穹顶、桥梁、码头）、医学（正骨、解剖、药典、医院、检疫）、机械（杠杆、滑轮、齿轮、水钟、水车、曲柄、凸轮）、工业时代（蒸汽机、铁路、电报、细菌学说、麻醉、中央银行、成文宪法、普选权等）。
- **来源**：145 条旧条目的“技术史/制度史通识条目（待补具体来源）”全部替换为领域内可核查文献（Zeder 2011、Tylecote 1992、Trigger 2003、Daniels & Bright 1996、Katz 2009、Mokyr 1990 等）；运行时兜底定义 1025/1 也补来源。
- **审计**：新增 `InnovationCatalogAuditTests` 4 例——总数 ≥420、每领域 ≥10、era5 ≥30、来源非空且不含“待补”、前置 DAG 无环、ID/名称唯一。
- **前置修正**：`InnovationSystemTests` 的“前置时代不得晚于本条目”暴露 6 处跨时代前置（爆破采矿、待客礼、财产观念、口述谱系、神庙学校、宫廷学校、书吏培养），已逐条改挂更早节点或调整时代。
- 验证：全量 EditMode `EXIT=0`、1043 例、1034 通过、0 失败、零 `error CS`（9 个 Explicit 跳过）。

## D147 P9.2 全系统革新接线（2026-11-14）

- **法律/法令 100% 门槛**：50 条法律、2 条法令全部有 `requiredInnovationIds`。tier1 用开端节点（习惯法、军队编制、城市特许状、祭司阶层、祖先记忆、领土主权、文书行政），tier2+ 至少一条；行政/财政类用簿籍、上计、财政署、度量衡等。
- **开国基础制度知识**：`StateFormationSystem.FoundingKnowledge = {习惯法, 军队编制, 城市特许状, 祭司阶层, 祖先记忆, 领土主权, 文书行政}`，建国时写入新政权；否则开国当天连部族惯例都不可推行。
- **建筑门槛真正生效**：`BuildingContentDef/BuildingDef` 新增 `requiredInnovation`，29 条建筑全部映射（农田→刀耕火种、粮仓→谷仓、铁匠铺→块炼铁、银行→银行业、要塞→棱堡等）；`BuildingSystem.CanBuildBuilding` 同时接受“直接掌握”与“unlockRefs 指向该建筑”两条等价路径。
- **单位/配方/货物/宗教**：单位 14/14、配方 43/43、加工货物（铁/铜/青铜/钢/面粉/麻布/纸/苇席/陶器/玻璃）已挂门槛，原料保留 `-1` 显式默认可用；宗教 44/44（根信仰→祭祀神学，教派→正统教义）。修掉锡矿引用的悬空革新 1104。
- **测试**：`LawInnovationGateTests`（5）、`ContentInnovationGateAuditTests`（6）；`LawContentJsonTests` 不再复制革新 id，JSON 为唯一来源。
- 验证：全量 EditMode `EXIT=0`、1054 例、1045 通过、0 失败、零 `error CS`（9 个 Explicit 跳过）。

## D148 P9.3 社会实践池、灵感与掌握（2026-11-14）

- **政权实践池**：`InnovationTree` 新增按领域累计的实践池（农业/采矿/手工等），来源是真实产出——农业与矿产入库量、配方成品量；不是抽象点数。
- **立项门槛**：`practiceRequirement` 未配置时按 `researchCost × 0.5` 推导；`StartResearch` 在运行时（有 world）要求实践达到需求 50%，否则不可立项。纯单元路径（world 为空）不读实践池，保留给测试/调试。
- **角色掌握**：沿用既有 `InnovationKnowledgeSystem`（practice 0–3 mastery），新增 `GetRealmMastery(characterIds, innovationId)` 取政权内最高熟练度；研究完成时研究者自动 `Learn` 到 1 级。
- **内容字段**：`InnovationDef` 新增 `practiceRequirement / insightWeight / requiredRealmMastery`，为后续按条目差异化预留。
- **即时效果**：法律/建筑列表本来就随政权已研究革新变化；现在“能否开始研究”也受真实实践约束，形成“实践→立项→完成→解锁”的闭环。灵感基础概率与上限仍由 `ResearchPlanSystem`（0.0005/日，上限 0.03/日）控制，学者属性与相关实践提高概率。
- 测试：`RealmPracticeGateTests` 4 例（无实践拒绝、49% 拒绝、50% 通过、按领域/政权隔离、政权掌握取最大值）；保存/持久化测试补实践种子。
- 验证：全量 EditMode `EXIT=0`、1058 例、1049 通过、0 失败、零 `error CS`（9 个 Explicit 跳过）。

## D149 P9.4 河流作为水体与船运（2026-11-14）

- **河网字段终于有生产者**：`HydrologySystem.ApplyToTiles` 现在写回 `riverStreamOrder / riverFlowAccumulation / riverWidthMeters / riverDepthMeters / riverCurrentMps`。此前五字段恒为 0，`IsNavigable` 在真实世界几乎永远为 false，河运名存实亡。宽/深/流速按汇流面积用 Leopold & Maddock 水力几何指数（W∝Q^0.5、D∝Q^0.35、V∝Q^0.1）推导。
- **单一水体判定**：`RiverNavigability` 提供 `WaterBodyKind`、`IsBoatPassable`、参数化 `IsNavigable`；`TerrainConditions.IsNavigableRiver` 委托同一实现，不再各写一套阈值。
- **贸易方式由真实连通性决定**：撤掉第一版的抽象 `waterShare` 采样倍率；`ClassifyRoute` 以可通航水体做 BFS，判断两地是陆运、河运还是海运。
- **用船单位而不是魔法系数**：`UnitDef` 增加 `cargoCapacity`，Units.json 给船只填载货量（桨帆船 150、帆船战舰 250、撞角战船 80、远洋贸易船 800）；水运商队的容量与速度直接读船单位，陆运沿用商队基准；水路效率不再被道路等级拖累。
- **河网审计**：新增 `RiverNetworkAudit.CountRiverTilesWithoutOutlet`，可检查断头河段。
- 测试：`WaterwayTests` 8 例（水体分类、可通航、`TerrainConditions` 同源、水力字段生产者、路线方式、水路效率、孤立河段、汇流河序）。
- 验证：全量 EditMode `EXIT=0`、1066 例、1057 通过、0 失败、零 `error CS`（9 个 Explicit 跳过）。

## D150 P9.5 河流改道与城市兴衰（2026-11-14）

- **河网终于在生产链里活下来**：`PlanetTerrainGenerator` 算出的河被旧 `TerrainGenerator.TrackRivers` 全表清零重画，真实世界长期是 0 条河。现在改为 `RebuildRiverNetwork()` 按当前高程/海陆重跑水文，并在破碎化之后再跑一次；阈值按地图面积缩放（`max(3, area/1024)`），小图也能成河。
- **河网字段**：`ApplyToTiles` 写回河序、汇流面积、宽/深/流速（Leopold & Maddock 水力几何），供可通行与河运使用。
- **改道机制**：`RiverAvulsion` 按汇流量/坡度算年风险（上限 0.08），触发时废弃该段与相邻 1–2 段河道，在 2 格外最低旱地开新道；每年最多一次，编年史记 `river_avulsion`，`RiverAvulsionCount` 观测计数。
- **城市衰退**：聚落周边（半径 1）没有河流/海岸水源，或多年干旱（土壤湿度 <12 且降水 <400mm）时累计环境压力；满 3 年判衰退，降级为营地，编年史记死因；城市死亡计入 `CityCollapsedCount` 与 `LastCityDeclineCause`。
- **观测**：500 年诊断（128×64、90 天/tick）中改道 51 次，6 座城市失去水源、环境压力达 990/1095 天；城市建立 263 座。
- 测试：`CityDeclineTests` 4 例（改道断流换道、缺水跨阈值、有水回退、干旱即使有河也衰退）；`WaterwayTests` 8 例。
- 验证：全量 EditMode `EXIT=0`、1070 例、1061 通过、0 失败、零 `error CS`（9 个 Explicit 跳过）；7000 年观测：48×24 默认观测（90 天/tick、7000 年）：firstCity=109、firstRealm=109、建城 30、城市死亡 0、改道 0——该尺寸地图没有成河，环境链不触发；128×64 的 500 年诊断中改道 51 次、6 城失水、压力 990/1095 天，机制在默认尺寸上成立。

## D151 P10.1–P10.2 实践覆盖与研究解冻、存档闭合（2026-11-14）

- **实践按社会分工产生**：新增 `settlement-practice.daily`（`SettlementSimulationSystem.PracticeDailyTick`），按聚落人口的阶层构成累计实践：农民→农业/营建/手工/习俗，商人→经济/运输/手工/数学/文字/法律/机械/冶金，贵族教士→治理/行政/法律/神学/宗教制度/哲学/教育/仪式/医学/自然认知/传承/节庆/社会思想/军事思想/军事制度，奴隶→采矿/营建/农业/手工，王室→治理/法律/行政/传承/仪式/节庆。26 个领域全部有真实来源，不再被 50% 门槛锁死。
- **额外来源**：军队每日按人力给军事思想/军事制度实践；建筑开工按营建与建筑门槛所属领域给实践。
- **AI 选题**：`InnovationTree.GetResearchableInnovations` 过滤“实践未达 50%”的项；`AIController` 改用它，避免每天重试不可立项项。
- **存档闭合**：`InnovationTreeSaveData.realmPractice` 保存政权实践池；`HabitationSiteSaveData` 保存环境压力与衰退原因；`SaveData` 保存城市建立/死亡/改道计数与最近死因。`SaveSystemRoundTripTests` 增加逐字段断言。
- 测试：`PracticeCoverageTests` 2 例（26 领域均有实践、可立项列表遵守实践门槛）；保存往返测试通过。
- 验证：全量 EditMode `EXIT=0`、1075 例、1065 通过、0 失败、零 `error CS`（10 个 Explicit 跳过）。

## D152 P10.3 宗教链运行时接线（2026-11-14）

- **默认民间信仰**：内容新增 `ReligionDef.isFolkDefault`；新增 faith 层 `601 民间信仰`（parent 600，Succession，无革新门槛），宗教层 `600 原始崇拜` 同步无门槛。世界生成时 `SeedFolkFaith` 把未持有信仰的人口写为 601。
- **国教确立**：新增 `faith.adoption.daily` → `TryAdoptMajorityFaithForRealm`：政权无国教时，按核心领土人口信仰多数（≥40%）选择，且该信仰所属 religion 必须 `ReligionCatalog.IsAvailable`（革新门槛）。确立时写编年史。
- **门槛真正生效**：`FaithContracts.SetStateReligion` 现在检查 `ReligionCatalog.IsAvailable(faith.religionId, hasInnovation)`；缺前置时返回“缺少该宗教的前置革新”。
- **教义绑定**：沿用既有 `DoctrineBindings`（教会性别/婚姻、葬礼、同性/通奸/巫术伦理等 option→binding 映射），内容 `selectedDoctrines` 已能驱动；本次只补“国教路径”这一处断链。
- 测试：`ReligionAdoptionTests` 3 例（民间信仰内容标记与生成播种、多数确立国教、缺革新拒绝/授权后通过）；`ContentInnovationGateAuditTests` 与 `FaithPersistenceTests` 适配新增 faith。
- 验证：全量 EditMode `EXIT=0`、1078 例、1068 通过、0 失败、零 `error CS`（10 个 Explicit 跳过）。

## D153 P10.4 城市化分工条件与批处理口径（2026-11-14）

- **城市不是人多的大村**：`SettlementEvolutionSystem.TryUrbanize` 增加三层机制条件：① `hasMarket`（省治/港口，临时市集不算）；② 非农人口占比 ≥12%；③ 中心地职能（首都/实际港口/贸易流量 ≥60/行政·商业·宗教·文化·工业职能）。
- **初始职业构成**：生成期 `SeedStartingOccupations` 从农民块中划出非农人口（省治/港口 18%，普通村落 5%，其中教士 4%/1%），走 `PopulationLedger.SplitToNewBlock`，总人口守恒；后续由 `SocialDifferentiation` 按政权状况演化。
- **批处理口径**：人口增长由 `1 + growth × daysPerTick` 改为 `(1 + growth)^daysPerTick` 复利，避免大步长线性放大。
- **观测**：500 年 128×64 诊断城市 71/420（约 17%，此前 263/420）；7000 年 48×24 观测 firstCity=109、firstRealm=109、城市 4/55、建立 4、死亡 0。
- 测试：`SettlementUrbanizationTests` 新增“无非农分工仍是村镇”；`PopulationMutationGatewayTests` 要求人口变动走 `PopulationLedger`；`SocialAxisReportTests` 的满足度钳位到 0–100。
- 验证：全量 EditMode `EXIT=0`、1079 例、1069 通过、0 失败、零 `error CS`（10 个 Explicit 跳过）。

## D154 P10.5 经济日结性能（2026-11-14）

- **消费按地区聚合**：`ProcessConsumption` 不再对每个地块重复扫描可食货清单（旧实现 O(地块×货种)）；先按地区汇总人口，每个地区只算一次口粮与库存，缺粮时才回扫地塊做稳定度惩罚。语义不变，守恒测试 18/18 通过。
- **单产滚动缓存**：`ProduceResources` 用 `_cropYieldCache`，首次全表算一次，之后每 tick 只重算约 1/30 地块；气候/肥力缓慢变化，日级精度足够。
- **实测**：128×64（8192 地块）经济日结平均 **3.24ms**（旧实现约 28ms），回到调度预算内；7000 年 48×24 观测从约 149s 降到约 85s。
- 测试：`EconomyTickPerformanceTests`（20 次采样平均 <25ms，实测 3.24ms）；`EconomyConservationTests` 18/18。
- 验证：全量 EditMode `EXIT=0`、1080 例、1070 通过、0 失败、零 `error CS`（10 个 Explicit 跳过）。

## D155 P10.6 工程卫生：死代码、警告清零、面板注册与依赖边界（2026-11-14）

- **死代码**：删除 `LawRuntime/LawSystem.cs`（全库零外部引用；`LawEffects` 仍被 `AIDecisionSystem` 消费，保留）。
- **契约清理**：删除 `RuntimeMapEditingController` 的 `[SerializeField] world` 与 obsolete `BindWorld(Object)` 兼容壳。控制器只持有 `IMapWorldView` 与 `IMapEditCommandService`；编辑命令经 `WorldEditService` 的 provider 解析当前世界，读档自动切换。`GameManager` 两处注入点（`InjectMapWorldView`、`LoadGame`）在服务为空时兜底创建，避免快速读档早于 `Awake` 导致控制器拿到 null 服务。
- **回归测试改为行为契约**：`WorldRebindOnLoadTests` 不再反射已删字段，改为"读档后控制器拿到编辑服务 + 一次 `SetTerrain` 落在新世界"，active/inactive 两条路径都覆盖。
- **警告清零（152 → 0）**：
  - `FindObjectsByType<T>(FindObjectsInactive, FindObjectsSortMode)` 全部换成不带 `FindObjectsSortMode` 的重载（`SceneFlowController`、PlayMode 测试）；
  - 迁移期旧字段（文化七板块、`RealmDTO.composition`）在消费文件顶部用 `#pragma warning disable 0618` 标注，作为迁移期唯一临时手段；
  - 删除 `UIManager.Panels` 中两个从未读取的聚落人物锚点字段（CS0414）；
  - 全库重复 `using` 扫描为 0。
- **面板注册口径**：运行时面板以 `UIManager.Panels`（`UiPanelRegistry`）为唯一入口。本次补注册 `GovernmentPanel`（其 `Build/Show/Hide/IsOpen` 与接口完全一致）。聚落详情面板是"锚点选择驱动"（`Show(anchorId)`，由 `ISettlementDetailUi` 契约绑定），存读档/设置/主菜单是"流程驱动"（`Build(parent, onClose)` 回调），签名与 `IUserInterfacePanel` 不兼容；不为它们造假适配，注册表范围明确为"可由管理器按 id 开关的运行时面板"。
- **依赖收窄**：`MyriadCreation.Save.Runtime.asmdef` 移除 `MyriadCreation.Audio`（该程序集无 Audio 代码）。仍引用 World/Simulation/Faith/Culture 的 DTO 映射属于序列化边界欠账（主计划 A2/A3），本轮不假装解耦，保留在后续计划。
- **验证**：全量 EditMode `EXIT=0`、1079 例、1069 通过、0 失败、10 个 Explicit 跳过、零 `warning CS`、零 `error CS`。

## D156 P10.1 验收补齐：研究批处理折算、民间实践源与选题短板（2026-11-14）

- **日结研究漏乘 deltaDays（真 bug）**：`InnovationResearchSchedule` 每 tick 只加一次 `researchRate`，`daysPerTick=90` 时长跑实际只有 1/90 速度。实测 365 天进度增量 0.0、控制器速率 1.203。修复为 `researchRate × ctx.deltaDays`。
- **民间实践源**：医学、自然认知、神学、军事思想、教育、仪式、节庆、社会思想此前只由贵族/教士贡献；早期聚落几乎无专职教士，导致 8 个领域长期零实践。平民阶层补入低于教士的份额（节庆 0.08、仪式 0.05、物候 0.03、草药 0.02、育儿口传 0.02、纠纷规范 0.02、神话 0.01、乡勇经验 0.01）——都是真实日常活动，不新增平行数值系统。
- **选题短板优先**：`AIController.SelectDailyIntent` 在个性偏好之后，优先选"本政权完全未掌握该领域"的可立项革新，再按时代权重与成本排序。只改排序，不放宽实践门槛、不跳过前置；解释为"缺文字/历法的政权会先补短板"。
- **实测（seed 4242，200 年，daysPerTick=90）**：
  - 48×24：修复前 10 项 / 16 个空领域 → 修复后 104 项 / 8 个空领域；
  - 128×64：8 个政权共 939 项，**26/26 领域全部非零**（补平民实践后空领域 8 → 1，加选题短板后 0）。
- 测试：`InnovationResearchBatchingTests`（90 天跳步应推进 rate×90）；`NaturalEmergenceTests.Diagnose_InnovationFieldCoverage_200Years` 现为硬断言 26/26 且默认 Explicit。
- 验证：全量 EditMode `EXIT=0`、1081 例、1070 通过、0 失败、11 个 Explicit 跳过、零 warning/error CS。

## D157 A1/A2 第一切片：信仰映射器回迁，Save.Runtime 去掉 Faith 引用（2026-11-14）

- **DTO 与映射器分离**：`FaithSaveData` 纯字段骨架迁到 `MyriadCreation.Save.Contracts`（只依赖 Core）；`FromFaith` / `ApplyTo` / 捕获 / 还原 / 宗派映射搬到 `Simulation.WorldState.FaithSaveMapping`。
- **删除存档层映射器**：`FaithPersistence.cs`、`DenominationPersistence.cs`、旧 `FaithSaveData.cs` 移出 `Save.Runtime`；`SaveSystem` 改调 `FaithSaveMapping`。
- **引用收窄**：`MyriadCreation.Save.Runtime.asmdef` 移除 `MyriadCreation.Faith`，编译通过（判据："删掉引用还能编译"）。仍保留 World/Simulation/Content/Culture——A2/A3 尚未收口，不冒充完成。
- **存档格式不变**：字段名/类型/JSON 形状不动，`SaveVersion` 不递增；`FaithPersistenceTests` 与 `FaithUnityTests` 仅改调用点与日志前缀（`[FaithSaveMapping]`）。
- 验证：全量 EditMode `EXIT=0`、1081 例、1070 通过、0 失败、11 Explicit、零 warning/error CS。

## D158 A1/A2 第二切片：文化 DTO 分离，Save.Runtime 去掉 Culture 引用（2026-11-14）

- **DTO**：新增 `Save.Contracts.CultureSaveData`（含 `InheritanceLawSaveData` / `OfficeTitleSaveData`），字段名与旧版直接序列化 `CultureData` 一致；继承法与官衔展开成同名字段，JSON 形状不变。
- **映射器**：`Simulation.WorldState.CultureSaveMapping` 负责 `CultureData ↔ CultureSaveData`；`GameWorld.CaptureCultures/RestoreCultures` 作为存档收口，存档层不再直接触碰 `CultureData`。
- **引用收窄**：`Save.Runtime.asmdef` 移除 `MyriadCreation.Culture`；剩 Core / Save.Contracts / Content / World / Simulation。
- **测试**：`CultureSaveMappingTests` 做 JSON 往返逐字段断言。
- 验证：全量 EditMode `EXIT=0`、1082 例、1071 通过、0 失败、11 Explicit、零 warning/error CS。

## D159 A2/A3 收口：存档层拆为 Contracts / Runtime / World（2026-11-14）

- **三段分工**：
  - `Save.Contracts`：文件 schema（纯 DTO，只依赖 Core）；
  - `Save.Runtime`：槽位与纯策略，`references = Core + Save.Contracts`，**不再引用任何领域程序集**（含 Audio/Faith/Culture/World/Simulation）；
  - `Save.World`：领域捕获层（`SaveSystem` 与各 `*Persistence`/`*SaveData` 映射器），显式引用 Content/World/Simulation。
- **迁移**：12 个领域感知文件 + `SaveSlotService`/`RelationPersistencePolicy` 从 `SaveRuntime/` 移到 `SaveWorld/`；`App/Editor/Tests` 补 `MyriadCreation.Save.World` 引用。
- **诚实口径**：这是"文件 IO 与领域捕获"分离，尚未把捕获器折进 `Simulation`（A2 的最终形态）；`Save.World` 仍是领域感知适配层，不冒充"捕获器已归领域"。
- 验证：全量 EditMode `EXIT=0`、1082 例、1071 通过、0 失败、11 Explicit、零 warning/error CS；`Save.Runtime.asmdef` 仅剩 Core + Save.Contracts。

## D160 面板注册收口：聚落详情接入注册表（2026-11-14）

- `SettlementDetailPanel` 实现 `IUserInterfacePanel`（`PanelId="settlement-detail"`，`Show()` 重开最近选中聚落；未选择时为无操作）。
- 注册点：`UIManager.SetWorldReadModel` 找到既有面板时注册；`UiFactory.EnsureSettlementDetailUi` 创建/复用后向 UIManager 注册（管理器尚未创建则跳过，Awake 侧补注册）。
- 注册表现覆盖：Character / FamilyTree / Innovation / CityView / Government / SettlementDetail。主菜单、存读档、设置仍是流程驱动（`Build(parent, onClose)` 回调）且不常驻游戏内，按签名不硬套 `IUserInterfacePanel`，口径写入 D155。
- 验证：全量 EditMode `EXIT=0`、1082 例、1071 通过、0 失败、零 warning/error CS。

## D161 P11.1 专精节点：技能值 + 真实实践解锁操作（2026-11-14）

- **数据驱动**：`SpecialtyPerkDef` + `SpecialtyPerkCatalog` 读取 `StreamingAssets/Base/Specialty/SpecialtyPerks.json`（8 个节点：斥候分遣、夜袭、佯退、结阵、巡按、联姻试探、踏勘、离间）。
- **门槛是机制不是数值**：解锁 = 既有技能值（prowess/military/management/social/conspiracy/scholarship）达到节点门槛 **且** 该专精的真实实践累计达标；实践按 `AddSpecialtyExperience` 累计，不搞打怪掉经验。
- **人物状态**：`CharacterData.specialtyExperience[6]` + `unlockedPerks`；`CharacterSaveData` 同步字段并往返。
- **解锁消费**：`SpecialtyPerkSystem.TryUnlock/TryUnlockAll/CanUseAction`；后续 P11.2 用 `scout_detach` 真正改变斥候分遣操作。
- 测试：`SpecialtyPerkTests` 4 例（高技能零实践不解锁、达标解锁、幂等、存档往返）。
- 验证：全量 EditMode `EXIT=0`、1086 例、1075 通过、0 失败、11 Explicit、零 warning/error CS。

## D162 P11.2 接敌：单向探测、斥候分遣、接触与会战分离（2026-11-14）

- **单向探测**：`CanDetect(observer, target)` 只看观察方自己的斥候范围，取消旧 `max(双方 scoutRange)` 的全知口径；`CanContact` = 任一方看到即接触。
- **斥候分遣**：`Army.scoutDetached/scoutTileIndex`；`TryDetachScouts` 要求将领已解锁 `scout_detach`（P11.1 专精节点），分遣后**观测原点前移到斥候地块**——不凭空加射程（机制优先，避免抽象加成）。
- **归队规则**：斥候离开主军超过 leash（主军基础侦察范围 +1，表示指挥/传令可达距离）自动归队；主军阵亡同样归队。
- **接触≠会战**：`CombatManager.DailyTick` 只在同地块结算战损；不同地块仅记录 `DetectionContact`，并按观察者对去重。
- **入档**：`ArmySaveData` 增加 `scoutDetached/scoutTileIndex`。
- 测试：`DetectionContactTests` 新增 4 例（单向探测、perk 门槛、斥候原点前移、越界归队）+ 既有同格才开战 2 例。
- 验证：全量 EditMode `EXIT=0`、1089 例、1078 通过、0 失败、11 Explicit、零 warning/error CS。

## D163 P11.3 宗教分组：风俗 customs 与伦理扩充（2026-11-14）

- **术语与分组**：`DoctrineSchema` 新增 `customs` 组（域 customs，category 型）；伦理前缀扩入弑亲/放贷。组/域/序仍是单一真源，不在消费者里各写一遍。
- **新增内容**（15 项，全部带 `bindsTo`）：
  - 风俗 9 项：禁酒/节制/许可、共食宴、日常祝祷、简朴服饰、圣乐、安息休耕、待客之礼；
  - 伦理 6 项：弑亲、放贷取息各三档（罪行/忌讳/容忍）。
- **真实消费**：`DoctrineCrimeBehavior` 增 Drinking/Usury/Kinslaying；`DoctrineBindings.alcohol/usury/kinslaying` 进 `IsDoctrineCriminal`/`IsDoctrineShunned`——禁酒真的能把饮酒送进司法流程，忌讳只降好感。
- **绑定点校验**：`DoctrineOptionDef.bindsTo`（`域:键`）；`DoctrineSchema.ValidateOption` 拒绝缺失/未知绑定；无消费者的写 `display:`。现有 46 项一并补齐，当前共 61 项。
- **诚实口径**：`crime:*` 已有消费者；`custom:/calendar:/festival:/ritual:` 等绑定点已登记但消费者随相应系统接入，不冒充已生效。
- 测试：`DoctrineCustomsTests` 5 例（全量绑定合法性、customs 组识别与 schema 校验、禁酒入罪、节制/许可不入罪、弑亲/放贷映射）。
- 验证：全量 EditMode `EXIT=0`、1094 例、1083 通过、0 失败、11 Explicit、零 warning/error CS。

## D164 P11.6 游牧营地移动：Pitched/Packed/Moving 与单一归属（2026-11-14）

- **状态机**：`CampMobility{Pitched,Packed,Moving}`；`CampData.mobility/targetTileIndex`。
  - `PackCamp`：移除地块占用（`tile.campId=-1`）与地图锚点，保留 campId/anchorId 以便重扎；`ActiveHabitationSites` 不再返回收起营地。
  - `MoveCamp`：进入 Moving；每 tick 向目标推进一格（只走陆地，遇水停一天，不自动改道）。
  - `UnpackCamp`：在目标地块重扎，恢复锚点与地块占用。
- **单一真源**：归属只认 `ownerActorId`；`ownerRealmId` 是管辖快照，不在地块/锚点重复存归属。
- **不悬空**：迁移每步同步 `tile.campId` 与 `AnchorData.tileIndex`，旧地块占用清除；读档时 Packed 不建锚点。
- **入档**：`HabitationSiteSaveData.camp_mobility/camp_target_tile`，`SettlementPersistence` 还原；`SettlementPersistenceTests.RoundTrip_PreservesCamps` 断言 Moving/目标往返。
- **机制复盘**：收起不是"删除营地"，移动不是传送；采集按当天所在地块进行，收起状态无本地采集。
- 测试：`CampMobilityTests` 5 例（收起清占用/锚点、迁移推进与到达、重扎、收起非活动点、DTO 捕获）+ 存档往返扩展。
- 验证：全量 EditMode `EXIT=0`、1099 例、1088 通过、0 失败、11 Explicit、零 warning/error CS。

## D165 P11.5 传统链：革新→传统→教义/法律（2026-11-14）

- **固化**：`TraditionConversionSystem.TrySpawnTraditions` 按"该政权已掌握传统的 requiredInnovations + 文化成熟度 ≥ solidification + 无相斥传统"把传统写入 `CultureData.traditionIds`。不新增平行进度条，成熟度就是积累的过程量。
- **转换**：`TraditionConversions.json` 声明 `targetKind=doctrine|law`、`targetId`、`minimumMaturity`；教义写入国教 `FaithSystem.doctrineIds`，法律走既有 `ILawCommand.BeginEnactLaw`（不绕过立法流程）。
- **接线**：每月文化演替时，按 `realm.primaryCultureId` 扫描一次；新增传统当月尝试转换。
- **内容**：农耕祭仪→共食宴、祖先崇拜→祖灵信仰、行会传统→行会特许、战团传统→民兵、海贸传统→边市、议事传统→地方自治。
- **测试**：`TraditionConversionTests` 5 例（革新/成熟度门、教义写入、法律经 ILawCommand、无传统不得转换）。
- 验证：全量 EditMode `EXIT=0`、1104 例、1093 通过、0 失败、11 Explicit、零 warning/error CS。

## D166 P11.4 地形材质：等高线、配置与素材许可（2026-11-14）

- **现状核对**：山影（Hillshade）+坡度笔触早已在 `MapRenderer.ApplyTerrainShading` 中存在（西北 45° 光源），本轮补的是**等高线**与材质配置。
- **等高线**：`TerrainContour.ShouldDraw` 纯函数；按归一化高程间隔（默认 0.05）在西/北邻跨层时落 1px 暗线；`MapLayerConfig.showContours/contourInterval` 可关可调。线宽不随坡度膨胀，避免糊成色带。
- **素材许可**：新增 `docs/art/ASSET_LICENSES.md`，登记 Poly Haven / ambientCG（CC0）与 Bootstrap Icons（MIT）的用途与状态；当前未引入任何外部二进制，运行时仍零联网。
- **未完成**：before/after 截图尚未产出（需要一次真实渲染捕获），不冒充完成。
- 测试：`TerrainContourTests` 3 例。
- 验证：全量 EditMode `EXIT=0`、1107 例、1096 通过、0 失败、11 Explicit、零 warning/error CS。

## D167 P11.4 截图工件与 P11.7 遗留欠账判据（2026-11-14）

- **截图**：`TerrainPreviewCaptureTests`（Explicit）用真实几何导出 `docs/art/terrain-preview.png`（512×256，seed 4242）；山影对比度提高（±0.26/0.22），等高线墨色 0.80，配置可关。
- **许可**：`docs/art/ASSET_LICENSES.md` 登记 CC0/MIT 来源；当前未入库任何外部二进制，运行时不联网。
- **P11.7 判据**：
  - `Save.Runtime`：asmdef 仅 Core + Save.Contracts（已达成）；`Save.World` 保留为领域捕获适配层，折进 `Simulation` 的 A2 最终形态列为后续架构项，不收窄定义冒充完成。
  - 流程面板（MainMenu/SaveLoad/Settings）：`Build(parent, onClose)` 签名与 `IUserInterfacePanel` 不兼容，维持注册表外；注册表覆盖 6 个游戏内面板。
  - 运输"方式"：由 `animals/carts/boats` 编成表达，`ArmyPersistenceTests` 逐项断言入档；不另设 mode 字段。
  - 斥候分遣：`scoutDetached/scoutTileIndex` 入档并在同一测试断言。
- 验证：全量 EditMode `EXIT=0`、1108 例、1096 通过、0 失败、11 Explicit、零 warning/error CS。

## D168 P11.1 收口：三个专精节点的真实动作（2026-11-14）

- **field_survey → 实地踏勘**：`GameWorld.TrySurveyTile(realmId, surveyorId, tileIndex)` 需随员已解锁该节点，真实揭示目标地块周边知识；重复踏勘返回 false，不刷状态。
- **night_raid → 夜袭**：`CombatManager.TryNightRaid(raider, target, mapWidth)` 需将领解锁且两军相邻一格；只打乱组织/士气，不进入 `ResolveBattle`（夜袭不是会战）。
- **scout_detach → 斥候分遣**（既有）：解锁后才允许 `TryDetachScouts`。
- 三个动作都有"未解锁必须失败"的测试；配合 `SpecialtyPerkTests` 的"高技能零实践不解锁"。
- 验证：全量 EditMode `EXIT=0`、1111 例、1099 通过、0 失败、11 Explicit、零 warning/error CS。


## D169 聚落内视只读查询与 WebGL 构建入口（2026-11-29）

- **同一面板、同一模拟**：在既有 `SettlementDetailPanel` 内完成“聚落概要 → 城市区划 → 设施/建筑 → 人物”下钻；不新增大厅、模式、场景或平行人物系统。Esc 在下钻层返回，在概要层关闭。
- **契约扩展**：`ISettlementQuery` 增加区划、结构和结构内人物三个只读查询；城市区划 `CityDistrict` 不混同于政权行政区划。公共分组 `settlement-common` 只承接无独立区划或根级结构/旧设施，不在查询时创建区块。
- **人数单一真源**：只统计存活且 `currentSettlementAnchorId`、`currentBlockId` 同时匹配的人物；`occupantCharacterIds` 仅作陈旧对账索引，不增加人数。人物按 id 稳定排序；`totalCount` 先于 UI 截断取得，显示上限只限制 DTO 行数。
- **设置与空态**：显示档位为 10/20/25/30，默认 25；接入 `SettingsModel`、PlayerPrefs、设置页应用/重置和已打开建筑页刷新。无块级容纳关系的旧 `FacilityData` 明确显示空态，不虚构人物。聚落形态/等级改为可读文本，不再显示枚举整数。
- **测试与审查**：已新增查询、设置往返、GameWorld 转发和真实 Button 点击链测试代码；独立静态审查发现的嵌套 District 被误列为建筑的问题已修复并加入回归断言。以上均不等于 Unity 测试已运行。
- **WebGL 入口**：`MyriadCreation.EditorTools.WebGLBuild.Build` 只构建 `EditorBuildSettings` 已启用场景（当前 `Main`），关闭压缩以便普通静态服务器预览；批处理必须以 `-buildTarget WebGL` 启动，脚本不在 `-executeMethod` 内切换目标，避免域重载中断构建；不是另写网页替代游戏。
- **当前验证阻塞**：精确 Unity `6000.6.3f1` 与 WebGL 模块已真实启动，但批处理在脚本编译前因 0 个可用授权、`com.unity.editor.headless` 缺失而 `EXIT=198`，未出现 `COMPILE_OK`。本批没有 EditMode/PlayMode 结果、WebGL 产物、浏览器验证或网页预览；D168 仍是最近完整测试基线。
- **未收口欠账**：P11.7 的 `Save.World` 折进 `Simulation` 的 A2 最终形态仍按 D167 保留，不借本轮 UI 工作宣称完成。


## D170 多基因种族表型与结构化编年史主链（2026-12-05）

- **研究依据与边界**：多基因、等位效应、显性及基因×环境互作参考 Mackay & Anholt（2024，<https://www.nature.com/articles/s41576-024-00711-3>）、Boye 等（2024，<https://www.nature.com/articles/s41588-024-01776-w>）与 Herrera-Luis 等（2024，<https://www.nature.com/articles/s41576-024-00731-z>）；遗传多样性背景参考 Waples（2025，<https://onlinelibrary.wiley.com/doi/abs/10.1111/mec.17670>）。代谢与生活史只采用“经验近似、类群间可变化”的边界，参考 White & Marshall（2023，<https://journals.physiology.org/doi/abs/10.1152/physiol.00015.2023>）和 Brown 等（2022，<https://academic.oup.com/icb/article-abstract/62/5/1479/6651562>），没有把某一代谢指数写成所有物种的固定定律。
- **遗传单一真源**：运行时仍以 `GenomeInstance` 为唯一遗传真源。默认人类在原 16 位点后追加 32 个复合数量通路位点，共 48 位点；旧位点和等位索引不移动。新复合位点使用 decrease/reference/increase 三等等位、加性效应、部分显性偏差与环境敏感性，频率由族群内容决定创始人抽样，不覆盖既有角色基因组。
- **连续表型到既有决策**：表型按内容定义的理论最小/最大值归一化；环境效应按等位剂量计算。物种生理需 `inheritSpeciesPhysiology=true` 才继承到种族，未知物种不回退成人类。DNA 个体偏移与种族基线进入寿命、抗性、智武基本能力，再沿既有专精、有效能力、选将、统治者选择和继承链消费；没有新建平行婚姻、生育或选将系统。
- **旧档兼容**：`GenomeMigration.CurrentVersion=3`；6/16 位点旧数组保留前段，新位点补 reference。旧 `DnaData` 只经适配层进入同一确定性表型主链，不重抽旧角色。族群频率 DTO 深拷贝；`raceId=0` 的内容加载和默认键仓库均已接通。新角色初始化外观与外观标签，默认人族回退定义补齐基因组、物种和生理字段。
- **计算成本简化**：复合通路位点是可解释的模拟抽象，不对应现实命名基因，不用于医学预测；`0.001` 的复合位点每代突变参数不是现实单核苷酸突变率。默认族群频率是游戏内容初值，不宣称来自现实人群实测。营养环境只接受明确输入，未用健康等字段伪造个体营养摄入；压力沿用人物既有状态。
- **编年史语义**：字段设计借鉴 W3C PROV-O（实体/活动/代理与来源，<https://www.w3.org/TR/prov-o/>）、W3C/OGC OWL-Time（时间点/区间与精度，<https://www.w3.org/TR/owl-time/>）和 CIDOC CRM（事件、地点、参与者角色，<https://cidoc-crm.org/>），但继续复用现有 `Chronicle`，不引入第二套 Event Store 或庞大 CQRS。
- **schemaVersion 2**：记录事件 ID、起止绝对日、记录日、时间精度、地块/聚落位置、带实体种类和角色的参与者、原因记录、来源、可信度、修订链及公开字段。旧 `participants` 的既有调用语义保持 realmId，负值不再落成虚构参与者。500 条 FIFO、下一 entryId、修订同 eventId、来源与因果存档深拷贝均有实现。
- **事实与播报隔离**：`description` 是模拟事实，`publicDescription` 才是公开文本。查询适配器和修订过程不再回退到内部事实；只有缺少新字段的旧公开记录在迁移入口继承旧文本。UI 首绑不回放旧 500 条，之后每 0.2 秒增量读取 Core DTO，空公开文本不生成空播报但仍推进游标，低可信度加“据传”。
- **事件主线程与历法**：事件 ID、发生年在 `GameWorld.EnqueueEvent` 主线程统一填写；绝对日直接调用 `GameCalendar.AbsoluteDay`，删除 365 天硬编码回退。来源记录引用和 causeEventId 对应的既有 entryId 写入编年史；读档后从保留的 evt:N 记录恢复下一事件 ID 下界，避免重复。全局事件不把结构体默认 0 写成地点/参与者，地块事件从真实归属取得政权；`GameEvent` 使用 Unity 稳妥支持的结构体字段写法。
- **测试代码与独立检查**：新增 `PolygenicRaceIntegrationTests` 14 例、`ChronicleStructuredTests` 13 例，并扩展 GameWorld 只读接口安全测试。真实遗传源独立 .NET 编译及行为检查 `GENETICS_CORE_CHECK_OK assertions=177`；真实编年史/查询/持久化源独立检查 `CHRONICLE_CORE_CHECK_OK assertions=25`，其中覆盖新增入口不复用现存或已淘汰 entryId、修订参与者空种类/角色回退与去重。终审后 `git diff --check`、RaceDefs JSON、测试属性计数、关键文件大括号结构及新增 .meta GUID 唯一性检查均通过。这些不是 Unity Editor、Unity Test Runner 或整工程编译结果。
- **验证与发布边界**：本轮仍未获得真实 Unity `[BatchCompileCheck] COMPILE_OK`，未执行 Unity EditMode/PlayMode，未生成 WebGL，未完成浏览器验收或公开发布；D168 仍是最近完整 Unity 测试基线，D169 的授权阻塞记录不被覆盖。P11.7 的 `Save.World` 折进 `Simulation` 的 A2 最终形态继续保留为长期欠账。


## D171 固定自动档、游戏根目录与现实时间存档策略（2026-12-06）

- **栏位单一事实来源**：`SaveSlotRules` 在 `Save.Contracts` 中统一文件名与保留名规则；系统自动保存固定覆盖 `autosave.sav`，`autosave` 按大小写不敏感保留，手动入口不能占用。其他手动档不设置栏位数量上限，仅受合法文件名、文件系统和磁盘空间限制；F5 继续使用普通手动档 `quicksave`，不再占用自动档。
- **桌面存档位置**：Windows/Linux 播放器写可执行文件所在游戏根目录的 `Saves`，编辑器写 Unity 工程根目录 `Saves`，macOS 写包含 `.app` 的游戏文件夹 `Saves`。WebGL/移动等沙箱平台仍用 `persistentDataPath/Saves`；浏览器不能任意写宿主机游戏目录，不以替代网页或虚假路径掩盖这一限制。`MyriadCreation/Saves/` 已加入 `.gitignore`。macOS 若安装到只读的 `/Applications`，该目录策略仍需真实平台权限验收，本轮不静默改回用户目录、也不宣称已解决。
- **旧档非破坏迁移**：首次文件操作前从旧 `persistentDataPath/Saves` 复制 `.sav` 与 `.sav.bak`；新目录同名文件优先，源文件不删除，`.tmp` 不迁移。迁移先写随机临时文件再 rename，单文件失败只警告并保留旧档。原子写、临档回读、`.bak` 恢复与仅剩备份时的列表可见性继续沿用既有 SaveSystem，不新建第二套存档系统。
- **五档现实时间**：自动间隔只接受 3/5/10/20/30 分钟，默认 10；`SettingsModel` 负责 PlayerPrefs 往返、非法值回退、AllKeys 清理和重置，设置页提供对应下拉。`AutoSaveScheduler` 使用 `Time.unscaledDeltaTime`，只在 Playing、世界存在且主菜单不可见时累计；暂停/主菜单清零，档位变化重新计时，单帧超长卡顿最多触发一次，写盘失败后等待下一完整周期，避免逐帧重试。
- **手动保存与大量栏位 UI**：游戏中 Esc → 主菜单 →“保存世界”可输入任意合法手动档名；保存/加载共用同一 SaveSlots 契约与列表。自动档固定置顶且无删除按钮，Linux 上旧 `AutoSave.sav` 与 `autosave.sav` 同时存在时列表只显示一个逻辑自动档；其他档按缓存时间戳倒序，列表接入真正的垂直 `ScrollRect`，不是只用 Mask 裁切。同名手动档第一次点击只提示，第二次才按大小写不敏感语义确认覆盖；新档仍一键保存。保存成功才刷新列表；失败明确提示旧档保持不变并检查目录写权限/磁盘空间。设置页内容坐标改为顶部原点，并使用随窗口收缩的 `ScrollRect + RectMask2D`，低分辨率也能访问应用/重置/取消按钮。
- **结果真实性修正**：`IGameSession.TrySaveGame` 返回真实写盘结果，只有成功才复位计时并发出 `OnGameSaved`；F5/F9 不再无条件打印成功。`DeleteSave` 只有目标主档/备份确实存在且删除后均消失才返回 true。终审合并了 GameManager 新增自动存档 Update 与原有键盘暂停 Update 的重复方法，保存回调实时读取当前 GameSession，避免捕获过期会话。读档失败仍保留旧世界供玩家再次保存，但 MainMenu 状态明确 `timeScale=0`，避免旧世界在后台继续 tick；不采纳失败即销毁未保存进度的建议。
- **测试代码**：`SaveStorageLayoutTests` 8 例（目录、同/空/缺失路径、主档与备份冲突迁移、保留名、手动名数量、五档计时等），`SaveSystemAtomicWriteTests` 11 例（含仅剩备份删除与不存在时不得误报），`SaveLoadPanelPlayModeTests` 3 例（二次删除、自动档置顶+真实滚动、手动名/同名覆盖/保存结果），`SettingsModelTests` 16 例（含反射核对全部 Key 常量进入 AllKeys 且不重复），`SettingsPanelPlayModeTests` 2 例（含真实滚动与裁切），`AppSessionContractTests` 7 例（含 MainMenu 暂停保留世界）。原子写测试的目录穿越哨兵改为新 Saves 父目录；自动档 UI 测试使用临时目录和测试服务，不覆盖真实 autosave；真实目录 UI 测试使用每次运行唯一的 GUID 档名，避免覆盖已有同名测试档。
- **独立验证**：直接编译本轮真实 `SaveSlotRules`、`AutoSaveIntervalPolicy`、`AutoSaveScheduler`、`SaveStorageLayout` 源码，分别以 `UNITY_EDITOR`、`UNITY_STANDALONE`、`UNITY_STANDALONE_OSX`、`UNITY_WEBGL` 宏执行行为检查，结果依次为 `SAVE_POLICY_CORE_CHECK_OK assertions=656`、`656`、`655`、`655`；桌面多的一项是新旧目录必须不同。覆盖五档计时、非法 delta、手动名数量、保留名、路径分支、同/空/缺失路径、主档/备份/孤儿备份迁移、冲突不覆盖、源文件保留与临时文件清理。另对 20 个相关 C# 文件做结构与空白复检，1533 个 .meta GUID 无重复，20 个 asmdef 和 RaceDefs JSON 可解析，关键新增 GUID、测试属性计数、设置滚动绑定与同名覆盖断言通过。以上不是 Unity Editor 编译、Unity Test Runner 或整工程验证；当前工作区没有 .git 元数据，未把自定义空白检查写成 `git diff --check`。
- **仍未闭环**：本环境没有可用 Unity Editor，本轮未获得 `COMPILE_OK`，未执行 EditMode/PlayMode，未生成 WebGL，未完成浏览器验收或公开发布；D168 仍是最近完整 Unity 测试基线，D169 授权阻塞记录不被覆盖。P11.7 的 `Save.World` 折进 `Simulation` 的 A2 最终形态仍是长期欠账，Core ← World ← Simulation 与 UI 经 Contracts 读取的方向未借本轮改动改变。


## D172 P11.7 存档领域适配层折入 Simulation（2026-12-06）

- **最终程序集形态**：原 `Assets/Scripts/SaveWorld` 的 15 个存档实现文件连同 `.cs.meta` 迁入 `Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence`，目录 `.meta` GUID 同步保留；删除 `MyriadCreation.Save.World.asmdef` 及其 meta。App、Editor、EditMode、PlayMode 删除对 `MyriadCreation.Save.World` 的引用，继续经既有 `MyriadCreation.Simulation` 引用访问同一公开 API。
- **兼容边界**：命名空间仍为 `MyriadCreation.Infrastructure.Save`，SaveSystem、SaveData、各 Persistence 映射器与 DTO 字段均未改名或改形状；本次是程序集归属调整，不是存档格式升级，不新增兼容壳或第二套保存入口。`Save.Runtime` 仍只依赖 Core + Save.Contracts，Core 保持零项目引用，World 不反向依赖 Simulation，UI 不直接引用 Simulation。
- **欠账核销**：D167/D169/D170/D171 保留的“Save.World 折进 Simulation”P11.7 代码欠账由此关闭；历史记录不改写。该项不冒充真实 Unity 编译、全量测试或 WebGL 验收。
- **可复验门禁**：`verifier/v1/save-world-manifest.json` 固定迁移前 15 个文件与目录 GUID；`verify_a2.py` 检查文件落点、GUID、命名空间、19 个 asmdef、依赖方向与全 Assets GUID 唯一性，结果 `A2_VERIFY_OK files=15 asmdefs=19 guids=1532`、`A2_DIRECTION_OK`。
- **回归**：迁移后直接重新编译真实 SaveSlotRules、AutoSaveIntervalPolicy、AutoSaveScheduler、SaveStorageLayout，编辑器/通用桌面/macOS/WebGL 宏分别通过 656/656/655/655 项断言。所有命令、退出码与输出追加在 `verifier/runs/v1-runs.log`。
- **外部验证边界**：本项未获得新的 Unity `COMPILE_OK`，未执行 EditMode/PlayMode，未生成 WebGL 或完成浏览器验收；D168 仍是最近完整 Unity 测试基线。其余机制、数值、本地化与外部验证欠账不因 P11.7 核销而自动完成。


## D173 P6 营地实体仓储与聚落营建财富消费（2026-12-06）

- **营地容量单一真源**：继续使用 `CampData.supplies`，不新增第二套库存字段、不升级存档版本。`StorageCapacity` 由最小行囊/地窖容积 100 与“人口 × 既有口粮单位 × 180 储备日”的较大值推导；农业、狩猎和捕鱼只接收入库空闲容量。旧档若已超装，保留存量并停止新采集，随日常消费回落，不在首 tick 抹粮。
- **生态扣减与入库一致**：`EcosystemSystem.HarvestForPeople/HarvestFishForPeople` 增加带默认值的 `maxHarvest` 参数，既有调用保持原行为。实际接受的肉/鱼才从 `wildlife/fishStock` 扣减，装不下的可捕量留在地块；没有通过“先采集再 clamp”制造资源蒸发。
- **聚落财富消费**：复用 `SettlementTypologySystem` 既有升级主链。下一级营建支出由该级既有人口门槛的 10% 推导，Ⅰ→Ⅱ 为 50 财富；`CanLevelUp` 同时检查人口、建设、防御和财富，`PerformLevelUp` 内再次防绕过并只扣一次。财富不足时保留 `constructionProgress=100`，后续贸易留成到位即可升级，不新增货币、银行或平行市场。
- **范围校正**：P6 §2 已明确“不做逐人迁移/迁徙路线寻路”，当前人口守恒迁移是过载地块到邻近可承载地块，故不把迁徙路线寻路冒充成可直接施工欠账，也不新增与 Expedition/Army/Navy 平行的路径系统。完整市场价格与货币流通同属 P6 非目标。
- **测试与独立验证**：`SettlementLifecycleTests` 增加旧档超装、满仓停止采集、部分库容、鱼群守恒、财富不足不升级、财富足够扣款共 6 例，连同既有营地五年演化、迁移和贸易留成回归。直接编译真实 CampData/AgricultureYield/EcosystemSystem 得 `CAMP_STORAGE_CORE_CHECK_OK assertions=2215`；直接编译真实 SettlementTypologySystem 得 `SETTLEMENT_WEALTH_CORE_CHECK_OK assertions=18`。A2 架构方向复检通过，所有执行轨迹追加到 `verifier/runs/v1-runs.log`。
- **外部验证边界**：以上是独立 .NET 真实产品源码检查，不是 Unity Editor 编译或 Unity Test Runner。未获得新的 `COMPILE_OK`，未执行 EditMode/PlayMode，未生成 WebGL、完成浏览器验收或公开发布；D168 仍是最近完整 Unity 测试基线。


## D174 市场由人口与真实成交涌现（2026-12-06）

- **缺口复核**：D145 所述“市场只在生成期置位”在施工前仍属实；`AnchorGenerator` 是主要 `hasMarket=true` 来源，贸易到货只增加 `wealth`，没有运行时市场形成端。
- **形成条件**：新增 World 侧 `SettlementMarketEmergence.TryForm`，要求聚落未毁灭、人口不少于 50 且 `deliveredValue>0`。`EconomyManager.CreditSettlementTrade` 仍只按实际接收入库的货物价值结算，并在同一真实成交点调用市场形成规则；无成交、人口不足或废墟均不形成市场，不读年份、不掷随机数。
- **复用既有市场**：形成时同时设置 `hasMarket` 并调用 `GetOrCreateMarket`，不是只翻布尔值。已有市场实例与库存原样保留；旧档 `hasMarket=true` 但 `market=null` 时，在下一次真实成交修复缺失对象。未新增第二套价格、货币或库存系统，D145 的“开局初始开发度常量／采集基线”仍是独立欠账。
- **测试与独立验证**：`SettlementLifecycleTests` 增加人口与成交同时满足、人口不足、零成交、既有市场库存保留 4 例。直接编译真实 `SettlementMarket.cs` 并检查 EconomyManager 实际接线，结果 `MARKET_EMERGENCE_CORE_CHECK_OK assertions=16 wiring=1`；覆盖门槛、废墟、零成交、旧对象修复与库存保留。
- **外部验证边界**：本项没有真实 Unity `COMPILE_OK` 或 Test Runner 结果，未生成 WebGL、完成浏览器验收或公开发布；D168 仍是最近完整 Unity 测试基线。


## D175 30x 事件队列固定批次与监听器快照（2026-12-06）

- **缺口复核**：D143 的 30x 事件队列只有设计风险说明，没有压力回归。原 `ProcessEvents` 以 `while (_eventQueue.Count > 0)` 追赶队列，监听器回调中持续入队会让单 tick 无法结束；回调中注册/注销监听器还会使 `foreach` 枚举失效。
- **单一队列**：新增 `GameEventQueue` 作为 GameWorld 唯一待处理队列，不设置丢弃上限、不新建第二套 Event Store。`ProcessBatch` 固定调用开始时的积压量，当前批只处理这些事件；监听器或事件后果新入队的事件保留到下一批，事件 ID 与发生时间仍在 GameWorld 主线程入队时分配。
- **监听器快照**：每次 `ProcessEvents` 只复制一次监听器列表。本批回调可安全注册/注销，集合变化从下一批生效，避免每个事件分配数组和修改枚举器异常。并行生产者仍先进入既有 ConcurrentQueue，再由主线程汇入同一 GameEventQueue。
- **测试与独立验证**：`ChronicleStructuredTests` 新增 3 例：30 个高速步 × 1000 事件共 30000 条的压力测试，断言全部处理、Pending=0、编年史保留 500 条且 evt:29501–evt:30000 唯一；重入监听器后续事件下一批处理；回调注销自身安全且下一批不再接收。直接编译真实 GameEvent/GameEventQueue 并检查 GameWorld 接线，结果 `EVENT_QUEUE_CORE_CHECK_OK assertions=30104 burst=30000 chain_batches=30 wiring=1`，同时覆盖 FIFO、连续 30 批重入和空批。
- **边界**：独立检查耗时只作诊断，不设跨机器不可靠的毫秒硬门；本项不是 Unity Editor 编译或 Test Runner 结果。真实 Unity、EditMode/PlayMode、WebGL 与浏览器验收仍未完成，D168 仍是最近完整 Unity 测试基线。


## D176 游戏设置／局内规则分离与组织生产实体空间承载（2026-12-06）

- **设置边界**：全局“游戏设置”继续使用 `SettingsModel + PlayerPrefs`，按本游戏内容分为画面与场景表现、界面与世界信息、音频、新游戏与存档；建筑人物 10/20/25/30 只限制 UI 行数，不是人口或结构容量。新增“局内设置”只经 `IGameSession` 读写当前 `GameWorld.WorldRules`，包含聚落／区划各自独立的建筑与设施上限，范围 0–4096；不读写 PlayerPrefs，不回写新游戏默认值。
- **存档单一主链**：`SaveVersion` 升至 19。`WorldRuleSettings`、`OrganizationData` 列表以及设施的 `hostBlockId/districtBlockId` 进入既有 SaveSystem 与 HabitationSite 映射，不新建第二套世界存档。v18 及更早旧档缺少新字段时使用默认规则和空组织列表；新局初始化重置规则与组织，避免复用 GameWorld 时跨世界污染。
- **容量真实约束**：`SettlementStructureCapacity` 分别统计聚落与区划的建筑、设施；District 节点不计为建筑，嵌套区划不重复计数。达到上限只拒绝后续新增，调低上限不删除旧实体。外部聚落的父节点不能绕过归属检查；设施宿主必须真实存在，设施区划必须与宿主建筑一致。旧档恢复仍允许保留超容量或旧式无宿主设施。
- **组织与行会**：组织具有稳定 `organizationId/settlementSiteId/hostBlockId/hostFacilityId`。新组织与行会通过既有 `SettlementBlock + FacilityData` 创建空间承载；建筑或设施任一步失败不得遗留半个承载物或孤儿组织。承载物毁坏或聚落消失只使组织非活跃，不抹除身份；修复或真实读档恢复后由 `Reconcile` 重算活跃状态；每日模拟调度也会重算，不停留在读档时一次性修正。
- **农场与庄园**：共享 `ProductionEstateFactory` 同时生成真实建筑和设施，可挂入既有聚落—区划链，也可创建真实独立 `SettlementData` 并注册进现有世界聚落表。`AnchorGenerator` 已在既有额外村落候选中确定性地混合农场、庄园与普通村落，复用原锚点、人口、沿海状态、开发度和经济初始化，不增加锚点、不突破 `initialSettlementCount`；世界运行时入口必须解析真实锚点，不能产生 `tileIndex=-1` 的悬浮聚落。
- **既有下钻 UI**：主菜单增加“局内设置”，无世界时禁用。聚落查询 DTO 增加组织名称与活跃状态；有宿主建筑的设施由建筑行代表，避免重复显示，旧式无宿主设施按真实区划归组。继续沿用“聚落 → 区划 → 设施／建筑 → 人员／组织”，没有新增大厅、场景或平行人物／组织 UI。
- **测试源码**：新增规则规范化、容量独立、调低不删除、外部父节点／孤儿宿主拒绝、组织生命周期、创建原子性、农场／庄园双形态、局内面板真实滚动与应用、会话副本、v18 缺省迁移、存档组织往返和聚落查询去重等 EditMode/PlayMode 测试源码。它们尚不是 Unity Test Runner 已执行结果。
- **独立验证与回归**：直接编译真实产品源码的规则／承载检查通过 `WORLD_RULES_CARRIERS_CORE_CHECK_OK assertions=63 wiring=10`，其中直接执行真实 `AnchorGenerator`，验证农场／庄园／普通村落混合、唯一地块占用、完整承载和人口种子；A2 通过 `files=15 asmdefs=19 guids=1541` 与 Core←World←Simulation、UI Contracts、Save.Runtime 收窄检查。四平台存档策略 656/656/655/655、营地 2215、财富 18、市场 16、事件队列 30104 项断言均复跑通过。失败命令与源码路径修正同样追加到 `verifier/runs/v2-runs.log`；检查工程已补固定源码路径默认值，避免相对路径依赖工作目录。
- **外部验证边界**：本轮没有真实 Unity `COMPILE_OK`、EditMode/PlayMode、WebGL、浏览器或公开发布结果；D168 仍是最近完整 Unity 测试基线。独立 .NET 检查不得写成 Unity 通过，预览不得写成上线。


## D177 默认自然采集基线与人口—土地开发守恒（2026-12-06）

- **自然局与成熟沙盒分离**：`WorldSetupOptions.CreateDefault()` 启用 `startWithForagerCamps`，继续不预置政权、君主、军队或国教；`CreateStandard()` 保持关闭，继续使用成熟村镇及 D176 的独立农场／庄园生成。自然局的 AnchorGenerator 结果只作为选址与人口候选，不预置市场、港口、堡垒或成熟生产聚落。
- **复用既有栖居链**：`GameWorld.ConvertCandidatesToForagerCamps` 清除临时候选聚落，通过既有 `CampManager.EstablishCamp(CampType.Forager)` 在真实陆地锚点建立采集营地，不新增游群经济、地图单位或聚落 UI 平行体系。`CampType.Forager=5` 追加在旧枚举值之后，`Custom=99` 不变；营地名称、存档字符串与既有永久度→聚落演化链继续生效。
- **人口不双写**：AnchorGenerator 用 `GeneratedPopulationSeed(tileIndex, blockIndex)` 精确记录候选生成时追加的人口块，转入 `CampData.population` 前按记录移除；既有块和记录之后追加的块均不动。数量上限裁掉候选聚落／锚点时共用同一清理算法，记录成功消费后立即删除，重复转移不得误删后续人口；成熟与自然两种模式共用这一规则。公开 `GenerateSettlements()` 与完整地形生成调用同一私有路径，不能绕过采集基线、数量上限或人口清理。
- **开发度推导**：省中心、港口和额外聚落的初始开发不再按槽位随机填常量，而由实际人口与选址土地准备程度推导。成熟沙盒维持 1–50 的既有量级；自然采集候选限制在 0–1，并通过既有 `development/50` 映射为极低土地准备度。军事堡垒生成不在本轮人口开发推导扩展范围内。
- **真实植物采集**：采集营地的植物口粮来自 `EcosystemSystem.GatherPlantsForPeople`，普通营地仍读原农业劳动产出；狩猎、捕鱼和 `CampData.supplies` 实体容量继续共用。植物基础需求为 0.01/人/日，狩猎和捕鱼作为补充。产出同时受剩余植被与仓储接收量限制，只有实际入库食物才扣植被；植被耗尽后由月度生态演替恢复，采集调用不得按 NPP 当场重置。
- **测试源码**：新增默认／成熟预设分离、真实默认世界只生成 Forager 营地、锚点与地块占用、人口不双写、同地块多候选连续移除、数量裁减清理、采集营地长期补给与既有演化链、植被容量／仓储／耗尽恢复等 Unity EditMode 测试源码。它们尚未经 Unity Test Runner 执行，不计入 D168 的通过数。
- **verifier v3/v4**：新验收独立于 v1/v2，标准分别位于 `verifier/v3/ACCEPTANCE.md` 与 `verifier/v4/ACCEPTANCE.md`。直接编译真实 CampData/AgricultureYield/EcosystemSystem，执行 2200 日采集与月度生态恢复，结果 `FORAGER_CAMP_CORE_CHECK_OK assertions=2214`；v3 直接执行真实 AnchorGenerator 并检查自然局转换与人口清理接线，结果 `FORAGER_GENERATION_CORE_CHECK_OK assertions=42 wiring=7`。v4 独立验证既有块／生成块／后追加块、同地块多生成记录的索引修正、一次性消费、公开入口、预设清理和营地身份，结果 `FORAGER_GENERATION_REVIEW_CHECK_OK assertions=64 wiring=10`；v3 不吸收新增验收。v1/v2 历史验收分别复跑 2215、63+10 项；四平台存档 656/656/655/655、财富 18、市场 16、事件队列 30104 与 A2 均通过。验证工程路径／启动失败及修正命令全部追加到 `verifier/runs/`，不写成产品行为失败。
- **校准与外部验证边界**：本项只建立可运行的采集起点，不证明第一座城市落在 5000–7000 年；旧 `firstCity=109` 观测属于预置村镇历史基线，必须后续用新自然局长跑重新测量。真实 Unity `COMPILE_OK`、EditMode/PlayMode、WebGL、浏览器与公开发布仍未完成，D168 仍是最近完整 Unity 测试基线。


## D178 研究换项、文化学习与有效学识一致性（2026-12-06）

- **换项点数归属**：`InnovationTree.StartResearch` 在切换到不同革新时清零旧项目研究点，重复开始同一项目保留进度；研究点不再跨项目继承，也不因 UI 或命令重复提交而意外清零。D156 的 `researchRate × deltaDays` 日结批处理保持不变。
- **学习与文化进入真实日结**：`InnovationResearchSchedule` 继续读取 AI 的政权基础研究速率，并对当前项目应用既有 `GetEffectiveResearchRate`：备选前置按已掌握比例计算学习难度，无前置时为 1；当前研究领域或 `affinityTags` 与主文化匹配时应用 1.25 倍文化亲和。GameWorld 注册时传入真实 `cultures` 表，不新增第二套研究调度。
- **个人验证统一有效属性**：`ResearchPlanExecutor` 的实际验证进度改读 `CharacterData.GetEffectiveStats` 的有效学识，与既有突破概率和预估时长使用同一属性口径；特质修正不再只影响展示或部分判定。
- **旧月度模型退场**：删除零调用的 `MonthlyTickProgress`、私有死方法及 `InnovationProgressConfig.cs/.meta`。`InnovationProgress` 与存档 DTO 仅为旧档兼容保留，现行主链仍是实践池、政权研究点及个人发现→政权验证→固化路径，未另造平行进度互通体系。
- **测试源码**：新增换项清零／同项保留、90 日跳步下学习难度与主文化亲和、个人验证使用有效学识的 Unity EditMode 测试源码。文化测试构造两个备选前置掌握其一，学习难度为 0.7，基础速率 0.5、亲和 1.25、90 日期望研究点 39.375；个人测试用原始学识 50、学习修正 -40 得到有效学识 10，可区分新旧行为。上述测试尚未由真实 Unity Test Runner 执行。
- **verifier v5**：直接编译并执行真实 `InnovationTree`、`InnovationResearchSchedule` 等源码，覆盖换项、同项重启、90 日跳步、无文化回归、学习难度、文化亲和、有效学识接线和旧月度模型移除，最终结果 `RESEARCH_CONSISTENCY_CORE_CHECK_OK assertions=26 wiring=6`。首次运行因新增 `InnovationDef` 引用缺少 using、验证工程缺少 `CapabilityChannels.cs` 而编译失败，修正后复跑通过；失败与成功命令均追加到 `verifier/runs/v5-runs.log`，v1–v4 不吸收本版验收。
- **量纲与范围边界**：政权基础速率读取通常 0–1 的 `TileData.development`，不是 1–50 的 `SettlementData.development`；本轮不采用混用量纲得出的速率上限或衰减建议，不改基础速率常数。城市形成仍未新增革新门槛，需先核验内容与开国知识循环依赖；本项也不证明新自然局长周期城市校准。
- **独立复核**：研究 reviewer 对目标产品文件、新增 Unity 测试源码和 v5 轨迹复核后无新增阻断，确认文化空值安全、`deltaDays` 只乘一次、真实文化表注册、有效学识调用和旧月度模型无残留；该结论不扩展到真实 Unity 集成运行。
- **外部验证边界**：真实 Unity `COMPILE_OK`、EditMode/PlayMode、WebGL、浏览器与公开发布仍未完成，D168 仍是最近完整 Unity 测试基线；独立 .NET 真实源码检查不得写成 Unity 通过。


## D179 实体仓储、分类容量与税收守恒主链（2026-12-06）

- **真实开工与承载**：建筑内容表由 29 条扩为 36 条，新增粮仓升级、盐仓／盐库、货栈／货仓与金库／国库金库；仓储类别、每级容量、升级前置、材料与工期由 Buildings.json 进入 BuildingCatalog。真实世界开工同时核验政权国库和地块所属区域库材料，失败不创建施工记录；新仓储完工必须生成真实 Warehouse SettlementBlock 与 FacilityData，设施失败回滚节点。升级锁定并复用同一 blockId／facilityId，施工期间旧实体与旧容量继续存在，旧前置记录不能凭同节点 id 误拆新建筑。
- **施工持久化与失败语义**：ActiveBuilding 增加升级目标与完工节点身份，既有 SaveSystem 捕获／恢复 activeBuildings，存档版本保持 19，新字段按可选兼容处理。计划推进遇到记录缺失或真实实体完工失败返回明确失败，不再只扣工期却假报建筑完成。主 SaveSystem JSON 往返、缺材料 AI 不立项等 Unity 测试源码已补齐，但尚未由 Unity Test Runner 执行。
- **区域分类库存**：真实区域库按食物、盐、普通货物分别限制新增入库，容量由有效 Warehouse 设施、宿主 block、BuildingDef.storageKind／capacityPerTier 与等级派生；临时基线为食物 1000、普通货物 2000、盐 0。旧 TradeCenterDTO 缺省继续使用旧总容量，出现真实设施后切换分类模型；降容量和设施失效不删除既有超装库存。仓储不再套用肥力、市场发展或行政秩序等通用建筑效果。
- **聚落与区域读数同源**：SettlementMarket 是本地非国库实货总库存，TradeCenter 是另一区域分类库存，二者不直接互换库存或容量。SettlementEconomy 通过 World 层 `Func<SettlementBlock,float>` 接收 Simulation 按建筑定义给出的容量，不增加 World→Content／Simulation 依赖。多座食物／盐／普通货物宿主合计，国库、未完工、禁用、失效与毁损不计，区域临时基线不重复计入本地实体容量；真实宿主全部失效后不得回退旧公式复活容量，旧式无定义块树仍保留兼容读数。
- **国库实物与税收守恒**：TreasuryVault 部分接收入库，地方只扣除实际发运量，国家库拒收部分留地方，发运与实收之差为运输损耗，只按实际入库量记录税收。`realm.treasury` 仍是抽象货币支付余额唯一真源，vault 只存实物储备；删除零调用且会错误镜像两种资产的 ReconcileNationalCurrency。最后金库失效后实物容量按设计归零，不回退无限容量，也不删除既有实物。
- **拆除对账**：拆除后按剩余真实完成建筑重算 TileData.buildingLevels；仓储升级前置历史记录和已移除实体不能留下虚假等级。升级保留 blockId 的拆除必须同时匹配当前 buildingDefId。
- **独立验证**：v6 最终通过 `STORAGE_VERTICAL_SLICE_CORE_CHECK_OK assertions=167 wiring=9`；新增标准未覆盖旧版本，v7 独立通过 `STORAGE_READ_MODEL_CORE_CHECK_OK assertions=174 wiring=13`。首次旧记录误拆、JSON 字段解析、验收器路径、聚落容量测试把区域临时基线重复计入等失败均保留在 runs。历史回归复跑通过：事件队列 30104、市场 16、营地 2215、财富 18、规则承载 63+10、采集 2214、生成 42+7、生成复核 64+10、研究 26+6，四平台存档 656/656/655/655；A2 为 `files=15 asmdefs=19 guids=1543`，Core←World←Simulation 与 UI Contracts 方向保持。
- **审查与外部边界**：独立静态审查发现拆除等级残留和危险死代码后已修复；其余建议按实际版本与资产边界复核，未把新实体虚构为 v18 旧档数据，未将货币与实物强行并账，也未把超装时拒绝继续新增误判为缺陷。v7 最终只读复核确认容量回调无递归、失效不复活旧公式、无反向依赖、拆除身份与等级对账正确、新增 Unity 测试源码无确定性编译错误、日志可复现且危险货币镜像零残余调用，无新增阻断；大型聚落按宿主建字典仅为非阻断性能建议。真实 Unity COMPILE_OK、EditMode／PlayMode、WebGL、浏览器与公开发布仍未完成，D168 仍是最近完整 Unity 测试基线；独立 .NET 检查不是 Unity 通过。


## D180 年度／季节气候统一与长时段状态保护（2026-12-06）

- **共享年度基准**：新增 World 层 `AnnualClimateModel`，集中年度基础温度与主气候带分类；`PlanetTerrainGenerator` 原公共方法改为共享模型包装，生成、破碎化补算和地形重算不再各自复制公式。新增源码与 Unity 测试均带独立 .meta，A2 GUID 唯一性保持。
- **唯一气候入口**：全量、增量和换季继续统一经过 `PlanetClimateSimulator`。年度路径使用同一 `AtmosphericCirculation` 和当前 `GenConfig.ApplyToGCM`／全局温度偏移委托；`GameWorld.CalculateClimate` 只委托年度全量入口，删除 GameWorld 私有环流字段、第二套年度温度／降水公式和零调用 `DetermineBiome`，World 不新增 Simulation／Content 依赖。
- **时间尺度不变量**：年度重算按当前海陆、海岸、相对高程、坡度和环流结果更新年均温、年降水、气候带、Holdridge 群系、肥力、移动成本、NPP、年积温与年无霜期；海地块肥力为零，增量重算只应用标脏地块且不重置既有植被／野生动物。换季以当前年均温为环流输入，只更新空气／土壤湿度，不回写年度字段、群系、肥力或 NPP，关闭季节 tick 污染长时段状态的问题。
- **Unity 测试源码**：新增 4 例 EditMode 测试，覆盖四季年度字段不变、共享温度／分类／肥力／NPP、高程上升降温、未标脏哨兵隔离和生成器包装委托。测试纬度直接读取同一 WorldConfig，避免期望公式使用另一常量；这些测试尚未由真实 Unity Test Runner 执行。
- **verifier v8**：直接编译执行真实年度模型、环流、气候模拟器、Holdridge、BiomeAttributes、EcologyModel 与 GameCalendar，最终 `ANNUAL_CLIMATE_CORE_CHECK_OK assertions=1048 wiring=12`。首轮发现换季环流输入丢失全局温度偏移，已修为读取当前年均温；后续陆地高程用例误选海洋及测试纬度常量错误均按夹具问题修正，没有放宽产品断言。失败、shell 管道错误和成功结果全部保留在 `verifier/runs/v8-runs.log`，README 只追加 v8 索引。
- **历史回归**：A2 通过 `files=15 asmdefs=19 guids=1545`，方向保持 Core←World←Simulation、UI Contracts；自然生成 42+7、生成复核 64+10、采集营地 2215、事件队列 30104、仓储 v6 167+9、仓储 v7 174+13 均通过。事件队列首次因 `dotnet run` 下相对 EVENT_SRC 解析失败，改绝对路径后通过并保留失败。四平台存档策略复跑为 656/656/655/655。
- **复核与生成入口修正**：v8 独立 reviewer 无阻断项，指出 seed 公开入口尚未经过注入配置的 PlanetClimateSimulator，以及 GenerateAll 存在一次重复年度调用。现已在 `GenerateTerrain(seed)` 的下游政权／省份／聚落生成前调用统一 CalculateClimate，并移除 GenerateAll 在水文重算前的冗余调用；水力侵蚀改变高程后的最终重算保留。复核后 v8 再验为 `ANNUAL_CLIMATE_CORE_CHECK_OK assertions=1055 wiring=14`。构造函数的 seaLand 兼容参数暂保留，未虚构其新用途。
- **外部验证边界**：本项关闭的是双气候模型和季节覆写年度状态的代码欠账，不代表 S1 其他地形／河网欠账关闭，也不证明长周期城市校准。真实 Unity COMPILE_OK、EditMode／PlayMode、WebGL、浏览器与公开发布仍未完成，D168 仍是最近完整 Unity 测试基线；独立 .NET 检查不是 Unity 通过。


## D181 真实金属铸币与在途商队主存档（2026-12-06）

- **革新与发行分离**：革新 701 完成事件只调用 `CurrencySystem.UnlockCoinage` 解锁既有货币阶段，不直接加钱、不消耗储备。实际发行由 `TryMintCoin` 消耗国家 `TreasuryVault` 中真实 Metal 物产，按金属 baseValue 与 coinPurity 计算面值，经 `RealmTreasury.Add` 进入唯一抽象支付余额 `realm.treasury`；`mintedCoinInCirculation` 只记录累计发行面值，不是第二份余额，goldReserve／silverReserve 和实物 vault 没有被强行并账。
- **真实经济消费者**：`EconomyManager.ProcessCoinage` 接入既有经济日步，按 100 面值基础支付需求与每 tick 最多 10 单位金属的预算发行，达到需求后停止，不自动抽空全部储备。多种金属在同一实物预算内按单位金属面值降序、goodsId 稳定次序结算，避免低价值金属先耗尽预算；每次实际发行写入既有 TreasuryLedger 的 coinage 流水。EconomySchedule 将同一当前日传给日步和 EconomyDayTickedEvent。长周期批量天数下铸币与商队一样仍按 tick 近似，未伪造成逐日完全等价。
- **贬值语义**：移除从未使用的 amountMinted 假发行参数；DebaseCoin 只调整纯度与实际纯度差对应的通胀。后续铸币在单位面值金属含量下降时可从同一金属产生更多面值，但实物储备仍只扣一次。贬值政策入口、纸币发行与金银准备金生产链仍是独立欠账，本项不宣称全部货币制度完成。
- **在途状态入档**：新增显式 `CaravanSaveData`／`CaravanCargoSaveData`，复用既有 EconomyManager._caravans，不新增运输队列。主 SaveData v19 可选保存 caravans 与 nextCaravanId，覆盖货物、起讫区域、当前节点、移动进度、运输方式、速度、容量和滞留天数；读档在子系统与贸易中心恢复后回填同一 EconomyManager。重复 id 不重复占位，无效货物条目不生成幽灵库存，next id 推进到实体最大值之后，恢复实体不被之后的新发车上限裁剪。旧档 null 恢复空表。
- **Unity 测试源码**：新增并扩充 CurrencyStageTests，覆盖未解锁不发行、真实革新完成事件、金属／面值守恒、日步需求上限、多金属面值优先级和贬值发行；EconomyConservationTests 增加商队货物与滞留恢复，SaveSystemRoundTripTests 增加主存档商队全字段、next id 和铸币流通量往返。均尚未由真实 Unity Test Runner 执行。
- **verifier v9 与回归**：v9 直接编译真实货币、经济、商队、贸易和国库源码，最终 `COINAGE_CARAVAN_CORE_CHECK_OK assertions=81 wiring=12`。首轮修复 DTO 命名空间层级，第二轮修复 GoodsDef 值类型空判断，第三次失败为 System.Text.Json 夹具未启 IncludeFields，改夹具后通过；失败均保留在 runs，没有放宽产品断言。仓储 v6 `167+9`、v7 `174+13` 与 A2 `files=15 asmdefs=19 guids=1547` 复跑通过，README 只追加版本索引。
- **独立复核修正**：v9 reviewer 无阻断，指出最终气候后的肥力收尾、GenerateAll 注释、多金属预算顺序和恢复商队容量语义。三个下游生成入口现均在最终气候后重新夹取肥力；旧档商队货物不按之后的新装货容量静默截断，避免销毁在途库存。相关 v8 复验为 `1055+14`，v9 与仓储历史回归在当前人口 API 下复跑通过。
- **剩余边界**：在途货物保质期衰减、税收／国库流水持久化、纸币与贬值政策消费者不在本切片内。真实 Unity COMPILE_OK、EditMode／PlayMode、WebGL、浏览器和公开发布仍未完成，D168 仍是最近完整 Unity 测试基线；独立 .NET 检查不是 Unity 通过。


## D182 自然聚落生产、真实交换与人口守恒分工（2026-12-06）

- **不赠送城市条件**：默认自然局仍从真实采集营地开始，不在营地演化时直接设置固定市场、中心地职能、城市、政权、革新或人口。城市形成继续要求人口、开发、市场、中心地、非农比例、营建与 180 天口粮；本轮明确不增加城市革新门槛，政权形成后的开国知识授予顺序不变，避免“城市需要政权、政权需要城市”的循环依赖。
- **无政权基础生产不等于绕过门禁**：手工 `mill_wheat` 与 `mill_rice` 在真实 Recipes.json 中使用 `requiredInnovation=0`，青铜、冶炼等继续保留革新门禁。`requiredBuilding>0` 时，空调用回调不再被视为建筑已经满足；生产日步读取同地块 `BuildingSystem` 的真实完工 `ActiveBuilding`，未完工或缺失建筑不消耗原料。
- **区域—聚落实物配方物流**：`SettlementProduction.ProcessRegionalRecipe` 复用既有 `TradeCenter.inventory`、`SettlementMarket.inventory` 与 `TryCraftCore`，不新建平行生产或库存系统。缺失原料先完整预检，区域不足不部分扣取；成功转移后才消耗和产出。成品按区域实际接收量入库，区域消耗原料腾出的库容可用于部分交付，未接收成品留在本地并可在后续 tick 续传；区域＋聚落不镜像、不重复汇总。
- **交换与市场证据**：本地生产与商队到货共用 `RecordExchange + TryForm`。只有实际交付价值累计 `tradePower` 并参与固定市场判定，人口至少 50、未毁灭和正交付价值门槛保持不变；本地既有滞货续传只在真实入库时计一次。未采用“同区域所有聚落分享一次交付积分”的建议，避免复制交换证据。
- **非农分工与城市顺序**：既有聚落类型日步在市场、贸易／中心地职能和口粮剩余满足时，按实际 `deltaDays` 从既有农民块逐步拆出自由民，目标非农比例最高 12%，使用 `PopulationLedger.SplitToNewBlock` 保持总人口精确守恒。每个既有源块每轮最多处理一次，避免首块反复减半造成批量停滞。营地演化复用既有地理类型派生，未设防营地不免费获得木栅；城市可先形成，政权后形成。
- **Unity 测试源码与夹具**：新增真实 Recipes.json 磨面、满仓滞货续传、革新门禁和无政权自然城市 4 例 EditMode 测试源码；生产日步夹具使用真实 102 粮仓与完工 Warehouse 设施，建筑门禁测试明确无建筑不可炼铁。旧 NaturalEmergenceTests 的默认世界断言改为真实采集营地，直接考建国规则的测试使用无政权、非采集开局夹具，自然长跑仍保留默认采集起点。所有 Unity 测试均尚未由 Test Runner 执行。
- **verifier v10 与历史回归**：v10 直接编译执行真实人口、市场、区域库存、配方、生产日步和分工源码，最终 `NATURAL_SETTLEMENT_CORE_CHECK_OK assertions=63 wiring=18`，覆盖缺料不扣料、建筑与革新门禁、部分入库、滞货续传、实际交付、同地块完工建筑、多块人口转移和真实内容门禁。市场 `16+1`、营地 2215、生成 `42+7`、生成复核 `64+10`、年度气候 `1055+14`、铸币商队 `81+12`、仓储 `167+9`／`174+13`、四平台存档 `656/656/655/655` 均复跑通过；A2 为 `files=15 asmdefs=19 guids=1547`，方向保持 Core←World←Simulation。历史夹具补充 Core.Data 人口读取与市场字段的编译失败同样保留在 runs。
- **独立复核与未完成边界**：首轮 reviewer 发现建筑门禁绕过和农民块拆分问题后已修复；复核所述无限循环经实际条件核对为会提前退出的批量停滞，未伪称存在已复现死循环。修复后第二轮 reviewer 启动因账户配额耗尽失败，故只有主执行方行为回归结果，没有第二轮独立通过结论。7000 年观测继续 Explicit，尚未实际运行新自然局长跑，不更新 firstCity／firstRealm 基线；真实 Unity COMPILE_OK、EditMode／PlayMode、WebGL、浏览器与公开发布仍未完成，D168 仍是最近完整 Unity 测试基线。


## D183 在途商队真实保质期与单 tick 衰减归属（2026-12-06）

- **同一货架期口径**：`EconomyManager.ProcessCaravanShelfLife` 与区域 `ProcessShelfLife` 共用定义优先级：`shelfLifeDays>0` 时日损耗率为 `1/shelfLifeDays`，否则使用非负 `spoilagePerDay`；剩余量为 `before × Pow(max(0,1-Clamp01(lossPerDay)),days)`。0 天与负天数不衰减，批量 tick 使用实际天数；剩余低于 0.01 时移除并计为全部损失，返回值等于本批真实原量减剩余量。
- **每批货物每 tick 只衰减一次**：日步保持 `InitiateTrades → MoveCaravans → ProcessCaravanShelfLife(span) → … → ProcessShelfLife(span)`。移动和卸货仍按 tick 近似，保质天数按 `deltaDays`；刚交付货物已经离开商队，只参与区域库存衰减，仍在途货物只参与商队衰减。未采用“移动前先腐蚀、到货后再区域腐蚀”的方案，因为会对同一批新交付货物重复结算。
- **滞留、完全腐烂与贸易证据**：目的地满仓未接收入库的货物仍属在途并继续衰减。完全腐烂的空载商队在下一移动阶段安全移除，不向来源或目的地复制货物，不增加聚落财富、`tradePower`，也不触发固定市场形成。真实正交付仍在区域货架期结算前按实际入库价值记账，腐烂的事后库存损失不倒改已发生交易。
- **旧档与实体守恒**：继续复用 `EconomyManager._caravans` 和既有 `CaravanSaveData`／`CaravanCargoSaveData`，不增加每货物时间戳、不新增运输队列、不升 SaveVersion 19。Capture／Restore 后按当前 GoodsDef 继续衰减，恢复实体不按之后的新装货容量或新发车上限裁减。非保质期货物不变，损失与剩余量可守恒对账。
- **非法数值边界**：实际测试发现 NaN／Infinity 货物会污染损失统计。商队衰减入口现清理 NaN、Infinity 和负量，这些非法存量不计为真实货架损失，也不能成为后续交付财富；非法天数直接返回 0。正常有限货物的公式不变，区域库存的非法值全面治理不在本切片内。
- **Unity 测试源码**：`EconomyConservationTests` 新增旧商队 DTO 恢复后两天衰减与质量守恒、真实 DailyTick 到货两天只衰减一次两例测试；v11 另覆盖 fallback 损耗率、0／负天数、32 天完全腐烂、满仓滞留、仍在途不提前到货、空商队与无虚假市场证据。所有 Unity 测试源码尚未由真实 Test Runner 执行。
- **verifier v11 与历史回归**：最终实跑 `CARAVAN_SHELF_LIFE_CORE_CHECK_OK assertions=121 wiring=15`。v9 `COINAGE_CARAVAN_CORE_CHECK_OK assertions=81 wiring=12`、v6 `167+9`、v7 `174+13` 复跑通过；A2 为 `files=15 asmdefs=19 guids=1547`，Core←World←Simulation、UI Contracts 和 Save.Runtime 方向保持。命名空间、测试剩余率算式、非法数值、日步夹具、市场桩和满仓容量夹具等失败及修正均保留在 runs，没有把失败改写成首轮通过。
- **独立复核与剩余欠账**：独立 reviewer 启动因账户配额耗尽失败，没有独立无阻断结论。在途保质期代码欠账关闭，但税收／国库流水持久化、纸币发行、金银准备金生产链、贬值政策消费者及同区域多聚落目的地设计不随之关闭。真实 Unity COMPILE_OK、EditMode／PlayMode、自然局长跑、WebGL、浏览器与公开发布仍未完成，D168 仍是最近完整 Unity 测试基线。


## D184 货币与实物税流水主存档及跨局隔离（2026-12-06）

- **凭据不是第二真源**：`TreasuryLedger` 的货币收支继续服务 `GetRealmBudgetReport`，`TaxReceiptLedger` 的实物税凭据继续服务 UI／长跑断言；`realm.treasury`、`TreasuryVault`、地方 `TradeCenter.inventory` 的结算真源不变。流水只证明已发生交易，不从流水重算或修补余额。
- **显式 DTO**：新增 `TreasuryTransactionSaveData`（realmId、absoluteDay、amount、reason）和 `TaxReceiptSaveData`（realmId、absoluteDay、regionId、goodsId、delivered）。只读 struct 不直接依赖 Unity 对 readonly 字段的序列化能力，realmId 从运行时按政权分组的键显式带出。
- **稳定捕获与有界恢复**：两类 Capture 按 realmId 排序，同政权内部保持发生顺序，捕获不修改任何余额或库存。Restore 先清空静态表，再经既有 Record 恢复；每政权货币 2000、实物税 4000 的保留窗口不变，重复恢复替换而不复制。旧档 null 段恢复空表。
- **不二次结算**：恢复接口不接收 RealmData、金库或区域库存，不再次征税、铸币、支付、扣地方库存或入国家实物储备。独立验证以国库余额和 vault 实物哨兵确认 Capture／Restore 前后不变。
- **非法记录与跨局清理**：货币 NaN／Infinity／近零金额和非法政权不记录；实物税非法政权／地区／货物、NaN／Infinity、零或负交付不记录。`GameWorld.InitializeWorld` 现在同时清空 TreasuryLedger 和 TaxReceiptLedger，修复原新局只清货币流水、实物税可能跨局残留的问题；读档恢复也先清除前世界记录。
- **主 SaveSystem 接线**：SaveData v19 增加可选 `treasuryTransactions` 和 `taxReceipts`，不升版本。SaveSystem 在捕获商队时一并捕获两类流水，并在世界、贸易中心与商队恢复后覆盖静态历史；旧档缺段不会保留当前运行时的其他世界流水。
- **Unity 测试源码**：BudgetReportTests 新增两类凭据恢复、其他世界清理、旧档空表和不改变国库余额；SaveSystemRoundTripTests 在真实整世界往返中加入货币流水与实物税字段及恢复断言，相关 TearDown 清理两类静态表。所有新增或修改的 Unity 测试均尚未由 Test Runner 执行。
- **verifier v12 与回归**：真实编译 TreasuryLedger、TaxReceiptLedger、预算 DTO 和既有支付类型，最终 `LEDGER_PERSISTENCE_CORE_CHECK_OK assertions=157 wiring=21`，其中继承 v11 全部行为并新增 36 项流水断言。首次缺支付类型、第二次缺 UnityEngine.Object 夹具的失败均保留；以真实源码和最小夹具修正后通过。v11 `121+15`、v9 `81+12`、v6 `167+9`、v7 `174+13`、四平台存档 `656/656/655/655` 与 A2 `files=15 asmdefs=19 guids=1547` 复跑通过。
- **复核与剩余边界**：独立 reviewer 因账户配额不可用未再启动，不记为独立复审通过。本项关闭税收／国库流水持久化和新局隔离，不关闭纸币发行、金银准备金生产链、贬值政策消费者或其他经济欠账。真实 Unity COMPILE_OK、EditMode／PlayMode、自然局长跑、WebGL、浏览器与公开发布仍未完成，D168 仍是最近完整 Unity 测试基线。


## D185 真实金银准备金纸币、金银生产链与铸币减色法令（2026-12-10）

- **纸币主链**：革新 703 通过既有 OnInnovationCompletedHandler 将铸币政权推进到纸币阶段，解锁本身不创造余额或准备金。经济日步在国库不足时先执行 ProcessPaperMoney，再执行既有 ProcessCoinage；实际发行面值写入唯一 realm.treasury，并以 paper_issue 记录真实日期和面值。
- **实物准备金**：TryIssuePaperMoney 先使用既有准备金的未占用支持额度，再从 NationalVault 把金 60、银 61 移入锁定 goldReserve/silverReserve；锁定数量不再能被铸币、军需或其他金库支出重复消费。paperReserveValue 按实际 GoodsDef.baseValue 记录标准支持价值，最多支持三倍面值；paperMoneyInCirculation 仍只是累计发行面值，不是第二支付余额。
- **旧档与通胀**：新增 paperReserveValue/paperReserveValued 仍随 CurrencySystem 经 RealmDTO 进入 SaveVersion 19，不升版本。旧档金银字段只在首次估值时转换一次，币值查询和重复读档不得重复增加准备价值。通胀只按实际超发比例的增加量结算，准备率不变时不因拆分发行重复叠加；既有日步回落和 RealmSituation／ClassNeeds 消费者继续生效。
- **金银实物链**：新增有限非再生金矿 62、银矿 63 及 90 个群系资源组的稀有分布；refine_gold 使用淘金革新 2086，smelt_silver 使用青铜冶炼革新 201。配方仍由 RecipeCatalog／SettlementProduction 执行，精炼金银可经区域库存和既有实物税进入国家金库，不为纸币发行凭空赠送物产。
- **贬值真实入口**：DecreeDef 增加一次性 coinPurityReduction，完整 JSON 和最小回退目录加入 decree_debase_coinage，革新 701 为前置。ILawCommand.EnactDecree 先检查可贬损纯度，再执行通用成本、冷却和 ActiveDecree 事务，成功后调用 TryDebaseCoin 一次；失败、日步和读档不重复贬损。后续铸币按新纯度结算，通胀和货币稳定度沿用既有消费者。
- **测试与 verifier**：新增纸币、旧准备金、法令入口和革新门禁 Unity EditMode 测试源码，法律 JSON 数量更新为完整 3／回退 2，深拷贝探针覆盖新字段。verifier v13 实跑 `PAPER_CURRENCY_CORE_CHECK_OK assertions=258 wiring=36`；v12、v11、v9、v10、v7、v6、v5、SavePolicy 655 和 A2 复跑通过。首次夹具失败和 SAVE_SRC 路径失败均保留在 runs。
- **边界**：独立 reviewer 配额不可用，未形成独立复审结论；真实 Unity COMPILE_OK、EditMode／PlayMode、自然局长跑、WebGL、浏览器和发布验收未完成。纸币赎回、挤兑、汇率和完整物价货币模型不在本切片内；未提交、未推送、未公开发布。


## D186 配方生产同步事务与库存非法数量防护（2026-12-10）

- **合计原料口径**：RecipeCatalog.CanCraft 与 SettlementProduction 实际扣料均先按 goodsId 合计重复原料条目，合计不足不再分别复用同一笔库存放行。SettlementProduction 按原料首次出现顺序生成扣料计划，避免依赖 Dictionary 枚举顺序。
- **同步精确回滚**：区域转料与后续合成作为一条同步事务，失败时恢复本批涉及的聚落／区域库存原键值；聚落合成的扣料或产物入库失败同样恢复。回滚不再通过受剩余容量影响的反向 Add 完成，因此不会留下半批原料或因回滚入库失败损失货物。
- **交付守恒**：区域实际接受量非法或聚落对应扣减失败时，恢复交付前双方该产物数量；成功仍只按 accepted 扣本地并形成交付。区域满仓、部分接收和滞货续传继续使用既有单一库存链。
- **非法数量入口**：SettlementMarket.AddStock／TryTake 与 TradeCenter.AddGoodsReturningAccepted／RemoveGoods 拒绝 NaN、Infinity、负数量和非法计算结果，负扣减不得变成入库。公开 inventory 直接写入与其他系统的非法值治理不在本项全部关闭。
- **测试与 verifier**：RecipeTests、SettlementMarketTests、EconomyConservationTests 新增 Unity 测试源码。verifier v14 实跑 `PRODUCTION_TRANSACTION_CORE_CHECK_OK assertions=113 wiring=26`，继承 v10 全部 63＋18 并新增 50＋8；v10、v13、v11、v6、v7 与 A2（1547 GUID）复跑通过。二次门禁失败探针实际覆盖转料后回滚；未伪造正常单线程无法稳定触发的并发交付故障。
- **边界**：本项关闭 v10 留下的同步生产失败回滚残余，不宣称公开 Dictionary 或经济系统线程安全，不关闭同区域多聚落商队目的地、完整非法库存治理、农业初级产出或其他主计划欠账。独立 reviewer 未启动，真实 Unity COMPILE_OK、EditMode／PlayMode、自然局长跑、WebGL、浏览器与发布验收未完成；未提交、未推送、未公开发布。


## D187 农业 NPP 旧档语义、非法输入与气候缓存失效（2026-12-10）

- **区分旧档缺省和真实零值**：TileData 增加可选 nppInitialized，随既有 SaveData.tiles 主存档数组序列化，SaveVersion 保持 19。旧 JSON 缺省 false，旧档 npp=0 保留 0.5 中性回退，旧档正 NPP 不变；气候模型已计算的普通陆地 npp=0 不再回退产粮。
- **所有 NPP 生产者同口径**：PlanetClimateSimulator 全量／增量重算和 PlanetTerrainGenerator 直接生成写入 NPP 后均置 true；换季只更新湿度，不改 NPP 或初始化状态，未标脏地块保持原值和原标志。河流 0.65、海岸 0.45 的既有水土下限作为独立条件保留，非法 NPP 不得借此恢复产粮。
- **农业数值防护**：AgricultureYield 对劳动人口、肥力、NPP、开发度和最终结果检查有限性，非法 NPP、人口溢出、NaN／Infinity 不产生非法或负产量；既有农民／奴隶劳动、肥力阈值、区域小麦入库、口粮消费与饥荒公式不另建体系。
- **缓存与全部气候入口**：EconomyManager 新增 InvalidateCropYieldCache，下次生产完整重算并重置滚动游标。GameWorld 年度 CalculateClimate 直接调用；WorldMapSimulationSystem 全量与实际增量气候完成后经 ClimateRecalculated 回调调用，无气候脏块不误触发，避免肥力／NPP 已变而旧单产最长沿用 30 天。
- **测试与 verifier**：AgricultureYieldTests 新增 JsonUtility 旧 JSON 缺省与往返、真实零 NPP、河流海岸、非法输入及缓存失效 Unity 测试源码；AnnualClimateConsistencyTests 增加标志隔离和世界地图通知测试。verifier v15 最终实跑 `AGRICULTURE_CLIMATE_CORE_CHECK_OK assertions=105 wiring=7` 与 `AGRICULTURE_CACHE_CORE_CHECK_OK assertions=17 wiring=3`；v8 `1055+14`、v9 `81+12`、v13 `258+36`、v14 `113+26`、v10 `63+18`、营地 2215／2214、SavePolicy 655 与 A2（1547 GUID）复跑通过。首次缺 PROJECT_ROOT 的失败均保留。
- **边界**：农场／庄园设施、独立形态及农田／灌溉建筑参与产量，完整农具／革新／运输生产要素仍留后续。独立 reviewer 未启动；Unity 测试源码尚未由 Test Runner 执行，真实 Unity COMPILE_OK、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器与发布验收未完成；未提交、未推送、未公开发布。



## D188 农场／庄园双形态与真实农业建筑进入同一产量链（2026-12-10）

- **统一实体口径**：聚落内与独立农场／庄园都按目标地块上的真实 SettlementData／FacilityData 计数，不为独立身份另加第二份奖励。设施必须完工且未禁用／摧毁，宿主块存在、启用并与 Farm／Manor 类型匹配，废墟聚落和缺失宿主不计。
- **具体建筑而非类别等级**：EconomyManager 通过注入的真实 BuildingSystem.GetBuildingsAtTile 读取完工记录，仅农田 100、灌溉渠 101 提供生产建筑加成；未完工农田、粮仓、磨坊及 buildingLevels[0] 的类别最高 tier 均不能冒充具体生产资产。
- **有界资产倍率**：农场设施、庄园设施、农田和灌溉渠分别加成 0.25、0.20、0.40、0.30，总倍率限制为 1–2.5。倍率只放大既有劳动 × 肥力 × NPP × 开发度产出，不创造劳动、肥力、NPP、人口或库存；真实零 NPP、无农业劳动和低肥力仍不产粮，非法计数或倍率不产生 NaN／Infinity。
- **真实生产与缓存接线**：首次、滚动和失效后的 AgricultureYield 缓存都读取同一地块资产倍率，实际区域食物入库使用该结果。GameWorld 注入 BuildingSystem；独立农场／庄园只有成功注册真实实体后才使农业缓存失效，创建失败不改变世界或缓存。既有实体工厂、存档结构和 SaveVersion 19 不变。
- **测试与 verifier**：AgricultureYieldTests 新增双形态、真实设施／建筑、失效资产、倍率上限和生产前提 Unity 测试源码。verifier v16 实跑 `AGRICULTURE_ASSETS_CORE_CHECK_OK assertions=35 wiring=6`；v15 两项、v14、v13、v10、v9、v8、v6、v7、v11、v12、营地 2215／2214、SavePolicy 655 与 A2（1547 GUID）全部复跑通过。首次倍率夹具预期错误及旧验证桩接口编译失败均保留，修正后原行为断言不变。
- **边界**：本项只关闭农场／庄园设施、独立形态和农田／灌溉建筑未参与既有农业产量的问题；完整农具、全部革新、运输可达性、精细土壤与长周期数值平衡仍留后续。独立 reviewer 未启动，Unity 测试源码尚未由 Test Runner 执行，真实 Unity COMPILE_OK、自然局长跑、WebGL、浏览器与发布验收未完成；未提交、未推送、未公开发布。



## D189 同区域多聚落商队目的地确定归属（2026-12-10）

- **真实目的聚落**：Caravan 与既有 CaravanSaveData 增加可选 toSettlementId=-1，记录真实目的聚落 anchorId。新商队发货时绑定，Capture／Restore 继续复用 caravans 主存档段，SaveVersion 保持 19，不新增第二运输队列。
- **路线终点与稳定决胜**：目的地区域内优先选择路线最后节点上的聚落；无精确落点按空间距离，距离相同以 anchorId 决胜。聚落 Dictionary 插入顺序不再改变成交归属。旧 JSON 缺字段恢复为未绑定，再按当前真实路线确定性地补绑定。
- **失效目标不转记**：成交留成只读取已绑定且存在、非废墟、属于目的地区域的真实聚落。目标废墟、跨区或缺失时，不把财富、tradePower 或市场形成转记给同区其他聚落；区域库存交付、滞留与退回仍按既有规则执行。
- **实际交付才有证据**：目的地区域没有聚落仍可接收入库；满仓或零实际接受量不产生财富、贸易积累或市场。同区未绑定聚落不能因字典遍历窃取另一聚落的真实交付。
- **测试与 verifier**：SettlementLifecycleTests 新增多聚落顺序、路线终点、旧 JSON、失效目标和市场归属 Unity 测试源码；SaveSystemRoundTripTests 增加目的聚落主存档断言。verifier v17 实跑 `CARAVAN_DESTINATION_CORE_CHECK_OK assertions=295 wiring=40`，继承 258＋36 并新增 37＋4；v16 至 v6 相关回归、营地 2215／2214、SavePolicy 655 与 A2（1547 GUID）全部通过。首次验证桩命名空间编译失败及修正均保留。
- **边界**：本项只关闭同区域多聚落商队成交收益与市场归属不确定问题，不关闭完整路线寻路、农业运输可达性、农具、全部革新或长周期平衡。独立 reviewer 未启动，Unity 测试源码尚未由 Test Runner 执行，真实 Unity COMPILE_OK、自然局长跑、WebGL、浏览器与发布验收未完成；不声称公开发布。



## D190 实物农具与三项农业革新进入真实生产（2026-12-12）

- **实物农具主链**：Goods.json 与 GameWorld 缺省目录新增设备类铁农具 72；`forge_farm_tools` 复用既有配方生产主链，消耗铁 52 与加工木材 31，要求犁耕 921 和真实完工铁匠铺 200。革新 921 的 unlockRefs 指向配方键与货号 72，不新增工具点数、第二库存或第二生产队列。
- **区域共享覆盖**：AgricultureProductionFactors 与 AgricultureYield 共用农民／奴隶劳动口径，只统计本区域实际参与产出的地块劳动。每 50 名农民需要一套工具，区域库存统一形成 0–1 覆盖率，工具倍率最高 1.5；同一批库存不能在同区域多个地块分别满额重复使用。
- **实际使用才磨损**：工具按实际投入套数每年磨损 0.20，生产后从 TradeCenter.inventory[72] 真实扣除。零天数、无劳动、真实零 NPP、无工具或非法输入不产生产量或磨损；旧档没有新字段，SaveVersion 19 不变，无工具时保持 v16 行为。
- **革新实物边界**：轮作 102、犁耕 921 分别提供 0.10、0.15 知识加成；重犁 104 的 0.20 加成必须乘以真实工具覆盖率，只有革新标记而无农具时实物效果为零。革新读取既有 InnovationTree.HasInnovation，无政权地块不读取政权革新，但仍可使用真实区域农具。
- **测试与 verifier**：AgricultureYieldTests、RecipeGateTests、GoodsContentTests 与 InnovationUnlockRefTests 增加对应 Unity 测试源码。verifier v18 实跑 `AGRICULTURE_TOOLS_CORE_CHECK_OK assertions=72 wiring=12`，继承 v16 的 35＋6并新增 37＋6；v16 至 v6 相关回归、营地 2215／2214、SavePolicy 655 与 A2（1548 GUID）全部通过。七个历史工程首次因农业桩缺少 AgriculturalLabor 查询而编译失败，只补同口径零劳动桩后全部复跑通过，失败与成功均保留在 runs。
- **边界**：本项只关闭实物农具及轮作／犁耕／重犁三项革新未进入既有农业产量的问题，不关闭其余农业革新、运输可达性、完整路线寻路或长周期数值平衡。独立 reviewer 未启动，Unity 测试源码尚未由 Test Runner 执行，真实 Unity COMPILE_OK、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器与发布验收未完成；未提交、未推送、未公开发布。


## D191 真实商路寻路与旧路线修复（2026-12-12）

- **连续真实节点**：新商路复用既有 TradeRoute.nodeTileIndices，不再只写起点和终点。陆路采用八方向 A*，对角成本 1.4142135，两个正交侧格均可通行才允许对角移动；地形成本直接调用 BarrierSystem.CalculateBaseMovementCost，道路因此真实影响路径选择，而不是只提供显示加成。
- **真实水路**：保持旧 ClassifyRoute 的水运优先语义，以四方向 BFS 求出起讫陆地中心及中间连续可航行水体。中间节点复用 RiverNavigability.IsBoatPassable，经过海洋／海岸为 Sea，仅河道为 River；最近候选不可达不会阻断后续候选。
- **旧路线确定性修复**：EnsureTradeRoutes 先检查并修复旧二节点、端点错误、断裂或失效路径，复用原 fromRegionId／toRegionId 和路线表。修复成功时按旧／新节点比例映射 currentNodeIndex，保留 caravanId、cargo、toSettlementId 与 moveProgress；失败时写空节点和 currentEfficiency=0，后续日步可重试。
- **禁运与持久化边界**：Caravan.MoveTick 拒绝空路径、显式阻断、NaN／Infinity 或非正效率，空路径不得被当作到达。TradeCenterDTO 继续保存既有完整路径，SaveVersion 19 不变，不新增第二路线表、第二商队队列或第二库存。
- **测试与 verifier**：EconomyConservationTests 增加完整路径、障碍绕行、不可达、水路、旧路线修复和在途状态保护 Unity 测试源码。verifier v19 实跑 `TRADE_ROUTES_CORE_CHECK_OK assertions=106 wiring=16`，继承 v18 的 72＋12并新增 34＋4；17 个历史工程与 A2（1548 GUID）全部复跑通过。v19 的重复通航桩、缺字段和道路对照夹具失败，以及十个历史工程数学依赖编译失败均保留在 runs，修正后原行为断言不变。
- **边界**：本项只关闭商路缺少真实连续节点和旧路线跨地形的问题，不关闭农业运输可达性产量倍率、其余农业革新、长周期数值平衡、纸币赎回／挤兑或完整物价货币模型。独立 reviewer 未启动，Unity 测试源码尚未由 Test Runner 执行，真实 Unity COMPILE_OK、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器与发布验收未完成；未提交、未推送、未公开发布。


## D192 农业真实路径成本与运输可达性（2026-12-13）

- **逐段真实成本**：TradeRoutePathfinding.TryCalculatePathCost 复用真实连续路线逐段核算。陆路使用八方向、1.4142135 对角成本、双正交侧格通行约束和 BarrierSystem 地形／道路成本；水路按连续路径实际步数累计并包含上下船步。断裂、越界、不可通行、NaN／Infinity 或非正累计成本均拒绝，不按直线距离或 roadLevel 直接估算。
- **只衰减、不增产**：新增 AgricultureTransportAccessibility。区域中心成本为 0，倍率为 1；一次本地短途集运成本 1 已含在基础单产内，额外成本按 `1/(1+max(0,cost-1)/12)` 形成 0–1 可交付比例。倍率只约束既有劳动—土地—资产—工具—革新产量，不能创造劳动、肥力、NPP、人口、工具或库存；12 点尺度继续标记 TODO_M05，待自然局长跑校准。
- **同一农业与库存链**：EconomyManager 同时缓存单产和运输倍率，全量、滚动及失效后的刷新使用同一口径。不可达地块不向 TradeCenter.inventory[0] 交付，也不计入区域共享农具需求或造成磨损；路径恢复并失效缓存后可重新交付。营地 ComputeForLabor 的本地生产不支付区域运输倍率，不新增第二库存、运输队列或平行生产公式。
- **真实通行初始化**：GameWorld 年度气候和 WorldMapSimulationSystem 全量／实际增量气候重算后，均调用 BarrierSystem.CalculatePassability 并使农业缓存失效。SaveSystem 在全部旧地块与实体恢复完成后执行同一收尾，避免初始化早期覆盖旧档地形；SaveVersion 19 不变。
- **测试与 verifier**：AgricultureYieldTests 新增道路真实成本、不可达交付与农具守恒 Unity 测试源码。verifier v20 实跑 `AGRICULTURE_TRANSPORT_CORE_CHECK_OK assertions=147 wiring=23`，继承 v19 的 106＋16并新增 41＋7；18 个历史工程全部复跑通过，A2 为 `files=15 asmdefs=19 guids=1549`。首轮 12 项、第二轮 3 项历史验证桩编译失败及修正均保留在 runs，最终没有行为断言失败。
- **边界**：本项只关闭农业运输可达性、真实路径成本和气候／读档后的通行初始化，不关闭其余农业革新、长周期数值平衡、纸币赎回／挤兑、跨区域汇率或完整物价货币模型。独立 reviewer 未启动，Unity 测试源码尚未由 Test Runner 执行，真实 Unity COMPILE_OK、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器与发布验收未完成；本次收尾未进行新的提交或推送，未公开发布。


## D193 三圃制进入既有农业产量链（2026-12-13）

- **前置与单次增量**：三圃制 103 保持农业领域、轮作制 102 直接前置和 `capability:three_field_system` 内容定义。AgricultureProductionFactors 新增 0.15 土地管理增量并标记 TODO_M05；只有轮作与三圃都完成才结算一次，休耕／轮作／三圃连续演进不重复包装成三份独立全加成，孤立三圃标记不生效。
- **兼容调用**：InnovationMultiplier 新增可选 threeField 输入，原四参数调用和 D190 的轮作／犁耕／重犁结果不变。三圃与既有知识、工具覆盖在同一倍率中只结算一次，不新增第二革新状态或平行公式。
- **真实政权与库存链**：EconomyManager 读取当前地块 ownerRealmId 的 HasInnovation(103)，无政权、无革新树和其他政权不共享效果。三圃只放大既有劳动—土地—资产—工具产量，真实不毛、零天数和不可达地块仍不交付、不磨损；TradeCenter.inventory[0]、区域共享农具和真实运输口径不变，SaveVersion 19 不变。
- **测试与 verifier**：AgricultureYieldTests 新增轮作前置、孤立标记拒绝和组合倍率 Unity 测试源码。verifier v21 实跑 `THREE_FIELD_INNOVATION_CORE_CHECK_OK assertions=164 wiring=26`，继承 v20 的 147＋23并新增 17＋3；19 个历史工程与 A2（1549 GUID）全部复跑通过。首轮因验证桩全局共享革新而导致政权隔离失败，按 realmId 修正夹具后通过，失败与成功均留痕。
- **边界**：本项只关闭三圃制未进入既有农业产量的问题，不关闭马轭畜力、灌溉／梯田水土条件、化肥实物投入、作物／畜牧／磨坊等其他接线、长周期数值平衡或货币欠账。独立 reviewer 未启动，Unity 测试源码尚未由 Test Runner 执行，真实 Unity COMPILE_OK、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器与发布验收未完成；未提交、未推送、未公开发布。


## D194 实货役畜、马轭与传令马匹守恒（2026-12-13）

- **区域实货覆盖**：役畜只来自 TradeCenter.inventory 中既有马 20、牛 21、驴 24、骡 25、牦牛 26，非法数量不形成覆盖。同一区域按实际可交付农业劳动共享役畜队，不能逐地块复制满额效果；不新增畜力点数、第二库存或第二革新状态。
- **马轭真实前置**：马轭 105 保持农业领域、重犁 104 直接前置和 capability:horse_collar 内容定义。只有重犁与马轭均完成时，才按农具与役畜覆盖的较低者增加一次 0.25 增量，系数保留 TODO_M05。孤立马轭、无工具、无役畜、其他政权和无政权不获得该增量；原四／五参数 InnovationMultiplier 结果不变。
- **耐用要素边界**：本切片不额外消耗农业役畜，既有农具仍按实际使用磨损。装运、屠宰或其他支出只有实际扣减同一库存后才减少后续农业覆盖；零天数、真实不毛和不可达地块不交付。牲畜繁育、牧场生产与完整生命周期仍留后续。
- **传令马匹守恒**：TreasuryLedger 对骑马成本核验并扣除真实马 20。国库先核验货币、粮食和马匹再支出，缺马不留下部分扣款；区域库同样只在全部条件满足后扣货。UnitFunding 记录 horseGoodsId／horsesPaid，Equip 只按实际支付数量装备，不再按请求数量凭空生成马。
- **步行回退**：骑马支付失败后，GameWorld 改用 ForCourier(..., mounted: false) 重新完整结算，步行不含马且只计一人口粮；步行支付仍失败才令法令订单失败，不因缺马切断法令传播。货币唯一支付余额仍是 realm.treasury，SaveVersion 19 不变。
- **测试与 verifier**：AgricultureYieldTests 与 ProvisioningLedgerTests 新增共享役畜、马轭前置、缺马零部分支出、实际支付装备和步行成本 Unity 测试源码。verifier v22 实跑 `DRAFT_ANIMAL_ECONOMY_CORE_CHECK_OK assertions=231 wiring=35`，继承 v21 的 164＋26并新增 67＋9；20 个历史工程与 A2（1549 GUID）全部复跑通过。
- **失败留痕**：v22 首次对象初始化语法失败、孤立马轭夹具预期修正，以及 v21／v20 两项旧签名文本接线失败与兼容维护均保留在 runs；没有放宽产品前置或历史行为断言。
- **边界**：本项不关闭牲畜繁育、其他运输装备、灌溉／梯田、化肥、作物／畜牧／磨坊、长周期平衡或货币欠账。新增 Unity 测试源码尚未由 Test Runner 执行，独立 reviewer 未启动；真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器与发布验收未完成。本切片未提交、未推送、未公开发布。



## D195 灌溉渠系必须由真实水土与完工建筑共同承载（2026-12-13）

- **否决纯标记增产**：灌溉渠系 107 不再只凭革新或完工记录提供效果；既有灌溉渠 101 仍是唯一空间载体，所在地块必须有河流、足够降水或土壤墒情，且坡度适宜。海岸本身不冒充淡水，非法地形输入不形成加成。
- **同一水土判定**：AgricultureProductionFactors.CanSupportIrrigation 同时服务既有 CanBuildBuilding 和 EconomyManager 资产计数，直接建造、计划建造、旧档恢复和生产不各写一套条件。门槛为标记 TODO_M05 的可校准游戏参数，不伪装成学术常数。
- **不重复奖励**：灌溉继续只使用 D188 的完工建筑 0.30 资产增量，不再添加第二份革新倍率，也不直接改写 NPP。当前政权革新 107、完工建筑和水土条件缺一不可，未完工建筑和无水旧渠不计。
- **缓存一致性**：农业建筑完工和拆除都使既有农业缓存失效，避免资产变化后沿用旧倍率；气候、读档、设施和真实运输的既有失效路径不变。
- **验证与兼容**：verifier v23 实跑 `262+41`，21 个历史工程与 A2（1549 GUID）全部复跑通过。轻量验证桩接口、SAVE_SRC 漏参、河流零 NPP 夹具及五项无条件灌溉旧夹具的失败和修正均留痕；没有放宽产品水土条件或旧守恒断言。
- **边界**：本项不包含地下水抽取、渠系网络输水、水量消耗、盐碱化和维护劳力，不关闭梯田、化肥、其他农业条目、长周期平衡或货币欠账。Unity 测试源码未由 Test Runner 执行，独立 reviewer 未启动，真实 Unity／WebGL／浏览器／发布验收未完成；未提交、未推送、未公开发布。


## D196 梯田必须由真实坡地、水源、完工农田与政权革新共同承载（2026-12-16）

- **复用既有空间实体**：梯田革新 2213 接入既有完工农田建筑 100，不新增独立梯田建筑、第二库存或第二生产链。内容定义保持农业领域、era 1、researchCost 180、刀耕火种 100 直接前置与 capability:terracing。
- **真实地形与水源**：AgricultureProductionFactors.CanSupportTerracing 只接受存在且为陆地、坡度有限且处于 2–25 度的地块，并要求河流、足够降水或土壤墒情之一；平地、过陡地、非法输入、非陆地和仅凭海岸身份均不生效。水源判定与 D195 渠系共用，坡带和效果系数保留 TODO_M05。
- **同一资产倍率**：每座合格完工农田保留原 0.40 增量，再增加一次 0.20 梯田增量；当前 ownerRealmId 必须真实完成 2213，无革新服务、无政权、其他政权、未完工农田和无水旧档均不获得梯田效果。AssetMultiplier 以可选第五参数接收计数，旧四参数调用结果不变，总倍率仍封顶 2.5，不直接改写 NPP。
- **原生产与缓存链**：梯田效果继续经过农业缓存、工具／役畜与革新倍率、真实路径运输和 TradeCenter.inventory[0] 入库；缓存失效后，平地或水源消失只移除梯田增量，普通农田仍保留。SaveVersion 19 不变。
- **验证与兼容**：verifier v24 实跑 `TERRACING_CORE_CHECK_OK assertions=295 wiring=46`，继承 v23 的 262＋41并新增 33＋5；Debug／Release、22 个历史工程与 A2（1549 GUID）全部通过。首轮七项旧工程因轻量 AgricultureYield 桩缺可选第五参数而编译失败，只同步桩签名并保持原行为，失败与复跑均留痕。
- **边界**：本项不包含梯田建材、施工劳力、维护、坍塌、水量消耗或盐碱化，不关闭化肥、其他农业条目、牲畜全生命周期、长周期平衡或货币欠账。Unity 测试源码未由真实 Test Runner 执行，独立 reviewer 未启动；真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器与发布验收未完成。本切片未提交、未推送、未公开发布。


## D197 化学肥料必须经实货生产、区域共享与实际交付消耗（2026-12-16）

- **真实内容链**：新增化肥 144 与磷矿 145；磷矿为不可再生 Mineral 资源，要求革新 2006，发现／开发后经既有 TileResource 生产进入区域库存。GameWorld 无内容目录回退注册同一货物与资源。配方 process_chemical_fertilizer 消耗磷矿 1.0、石灰 0.25，经真实窑炉 203 和革新 2006 产出化肥 1.0，2006 增加具体 Recipe unlockRefs，轮作 102 前置不变。
- **区域实货投入**：每农民每日满剂量 0.0005，区域按当前政权完成 2006 且实际可交付的农业劳动共享库存，覆盖率为 0–1；满覆盖只增加一次 0.50 增量。无库存、无革新、无政权、其他政权和非法输入均不生效，参数保留 TODO_M05。
- **实际接收才消耗**：每地块化肥消耗按 accepted／attemptedCropYield 缩放，部分接收只扣对应比例；零天数、无劳动、不可达、真实不毛和满仓零接收不扣肥，多地块合计不超过当日初始库存。化肥不直接改写 NPP，不新增第二库存或农业队列，SaveVersion 19 不变。
- **配方事务与缺陷修复**：真实 RecipeCatalog 从随包 JSON 加载配方，SettlementProduction 执行革新、窑炉、原料、容量与扣料事务。修复两处对值类型 RecipeIngredient 的无效 null 判断；该问题由 v25 首次真实编译暴露，不是用静态检查替代编译。
- **验证与回归**：verifier v25 实跑 `CHEMICAL_FERTILIZER_CORE_CHECK_OK assertions=352 wiring=58`，继承 v24 的 295＋46并新增 57＋12；Debug／Release、23 个历史工程与 A2（1549 GUID）全部通过。首次值类型编译失败和第二轮等价接线文本失败均留痕，未放宽产品条件或历史行为断言。
- **边界**：本项仅采用磷矿＋石灰的矿物肥料游戏抽象，不包含具体氮磷钾比例、硫酸／合成氨、有机肥、土壤养分池、施肥 AI、环境污染或盐碱化，不关闭其他农业条目、牲畜全生命周期、长周期平衡或货币欠账。Unity 测试源码未由真实 Test Runner 执行，独立 reviewer 未启动；真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器与发布验收未完成。本切片未提交、未推送、未公开发布。



## D198 水力磨粉必须由稳定配方、完工磨坊与真实河流共同承载（2026-12-16）

- **修复同产物替代配方执行**：SettlementProduction 新增按稳定 recipeId 的带门禁合成与区域物流入口，选中的 GoodsRecipe 对象贯穿门禁、扣料、产出和回滚，不再进入事务后按 outputGoodsId 重取首条。旧产物 id 重载保持首条配方选择，旧三参无门禁调用不变。
- **稳定优先级而非字典偶序**：GoodsRecipe 新增缺省 priority=0 与 requiresRiver=false。SettlementProductionRuntime 以稳定插入排序让高优先级配方先执行，同优先级保持 RecipeCatalog 目录顺序；每条稳定配方每日最多执行一次，同产物不再重复跑首条。
- **配方键解锁隔离**：有稳定 recipeId 的配方按 Recipe／key 查询 unlockRefs，旧动态配方才回退货号。革新 106 保留轮轴 807 前置，新增 watermill_wheat／watermill_rice 两条具体配方引用；mill_wheat／mill_rice 继续保持无革新、无建筑、无河流的无政权基础生产，不被同货号水磨引用锁死。
- **真实水磨生产链**：两条水磨配方各消耗既有小麦或稻谷 1.0，产出面粉或米 2.0，priority=10，要求当前政权革新 106、同地块完工磨坊 103 和真实河流。每批 2 份产出是待自然局长跑校准的游戏抽象，不是历史出粉率。水磨先于手工消耗实货；原料仅一批时只跑水磨，两批时两者各跑一次，交付继续按区域实际接收和货物 baseValue 记录。
- **建造与旧档同一河流边界**：BuildingSystem.CanSupportWaterMill 只接受存在、陆地且 isRiver=true 的地块，海岸、降水或墒情不能冒充河流。既有 CanBuildBuilding 拒绝无河流磨坊；运行时缺革新、完工建筑或河流不新增水磨投入／产出。旧档建筑记录不删除，河流恢复后可重新生产，无内容目录回退磨坊同样保留革新 106。SaveVersion 19 不变。
- **验证与回归**：verifier v26 直接编译运行真实 GoodsRecipe、RecipeCatalog、SettlementProduction、SettlementProductionRuntime、BuildingSystem 及继承源码，实跑 `WATER_MILLING_CORE_CHECK_OK assertions=415 wiring=67`，继承 v25 的 352＋58并新增 63＋9；Debug／Release、24 个历史工程与 A2（1549 GUID）全部通过。验证桩命名空间、专项 out 变量赋值和 v14 旧核心调用文本失败及修正均留痕，未放宽产品门禁或历史库存断言。
- **边界**：本项不包含水轮流量、落差、季节径流、磨坊维护、劳力分配、传动零件或实测出粉率，不关闭其他作物／畜牧消费者、牲畜全生命周期、长周期平衡或货币欠账。Unity 测试源码未由真实 Test Runner 执行，独立 reviewer 未启动；真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器与发布验收未完成。本切片未提交、未推送、未公开发布。



## D199 牛羊牧场必须由真实建筑、区域饲料与同一实货库存承载（2026-12-18）

- **真实空间承载**：新增农业建筑牧场 107，随包内容和无内容目录回退均为 tier 1、建造成本 120、原木 30×20、工期 15 天、革新 2215。牧场管理保留牲畜驯养 919 前置，并新增 Building／107 unlockRef。既有 CanBuildBuilding、ActiveBuilding、施工完工、捕获／恢复和拆除路径继续承担空间实体；非陆地不能建造或提供管理容量，不新增 Pasture 设施类型或抽象畜群账本。
- **物种与政权门禁**：首切片仅牛 21、羊 22参与繁育和牧场屠宰，分别要求当前地块政权完成牛驯化 971／羊驯化 970与牧场管理 2215。无政权、其他政权、缺革新、未完工和非陆地牧场均不提供容量；马、骡等其他活畜不被默认纳入繁育。每座合格牧场对每种已支持牲畜提供 100 头管理容量，超出既有存栏保留但不参与本次管理。
- **真实饲料与生命周期**：EconomyManager 在人口 ProcessConsumption 之后调用 ProcessLivestock，牧场只能消费同区剩余小麦 0。牛、羊按管理存栏与实际 days 共享同一饲料覆盖，合计消耗不超过可用库存；管理存栏结算自然死亡和缺料死亡，至少两头且有饲料覆盖才繁育。新生不超过牧场余量，并以 AddGoodsReturningAccepted 的实际接收量入库；零／非法天数、非法库存和无合格牧场不形成产出。活畜保质期字段仍未被冒充为全区域生命周期。
- **原子屠宰**：LivestockProduction.TrySlaughter 同时核对物种档案及 GoodsDef 的 isLiving、canBeSlaughtered、slaughterGoodsId，实际扣除牛羊并向同区入库肉类。每头产肉 1.0 是 TODO_M05 游戏抽象，不是历史实测屠宰率；容量不足或校验失败直接恢复两侧原数量与原键存在状态。EconomyManager 公共入口另要求同区当前调用政权拥有合格牧场，其他政权不能借用。
- **区域装运守恒**：TransportUnit.TryLoadAnimalFromRegion 只接受 PackAnimalGoods 已映射货物，先扣同一 TradeCenter.inventory，再按实际数量加入单位 animals；库存不足、非驮畜和非法数量原子失败，不在单位 cargo 复制第二份牲畜。既有 TryConvertCargoToAnimal 仍只转换单位 cargo，马匹装备、农业役畜和税收继续读取各自既有真源。
- **验证与回归**：verifier v27 直接编译运行真实 LivestockProduction、BuildingSystem、EconomyManager、TradeCenter、TransportUnit、PackAnimalGoods 与继承源码，Debug／Release 均实跑 `LIVESTOCK_PRODUCTION_CORE_CHECK_OK assertions=508 wiring=79`，继承 v26 的 415＋67并新增 93＋12；全部 32 个历史工程与 A2（1551 GUID）通过。首轮桩默认授权造成的建造假阳性、18 项旧工程接口编译失败、2 项旧工程环境变量漏参、两项 36→37 内容计数和一项既有零交付守卫文本同步均留痕，未放宽产品门禁或历史行为断言。
- **边界**：容量、饲料、出生、死亡和屠宰系数均标为 TODO_M05，待自然局长跑校准。本项不包含年龄／性别、妊娠、奶毛、生皮、草地 NPP 啃食、疫病、冬季干草、屠宰场、其他物种繁育、单位卸载、运输 AI 或自动屠宰决策，不关闭长周期平衡和货币欠账。新增 Unity 测试源码未由真实 Test Runner 执行，独立 reviewer 未启动；真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器与发布验收未完成。本切片未提交、未推送、未公开发布。

## D200 驮畜双向装卸必须由同一实货库存与整批容量事务承载（2026-12-18）

- **稳定反向映射**：PackAnimalGoods 新增 PackAnimalKind→goodsId，与既有正向表逐项互逆：马 20、牛 21、骆驼 23、驴 24、骡 25、牦牛 26、驯鹿 27、羊驼 28。Exotic、非法枚举、羊 22和其他未映射货物不生成货号或动物，既有 TryConvertCargoToAnimal 语义不变。
- **单位到区域真实卸载**：TransportUnit.TryUnloadAnimalToRegion 按物种和正整数数量核对单位实际 animals，再通过反向映射写入同一 TradeCenter.inventory。成功只增加目标区域对应实货并移除等量同种单位动物，不写单位 cargo；混种列表中其他动物及其相对顺序保持不变，装载→部分卸载→再装载不复制牲畜。
- **整批容量与原子恢复**：卸载先读取目标货物实际剩余容量，总容量和 useFacilityStorage 分类容量均可约束；数量不足、空区域、空动物列表、非法数量、NaN／Infinity 容量及目标货号非法库存均在变更前拒绝。入库后复核实际接收量，非整批接收时恢复原数量及键原本是否存在，成功后才移除单位动物。区域装载另补 animals 空列表前置校验，避免先扣库存再失败。
- **既有支付与存档兼容**：马匹国库／区域库实货支付、缺马原子失败、来源回退、步行重试及 Equip 按实际支付数量装备均未改变。本项不添加通用驮畜支付字段，避免国库、区域库和装备入口只接一半；单位 animals 继续走既有 TransportUnitSaveData 整数数组，无新增字段，SaveVersion 19 不变。
- **验证与计数校正**：verifier v28 直接编译运行真实 PackAnimalGoods、TransportUnit、TradeCenter、UnitProvisioning、TreasuryLedger 及继承源码，Debug／Release 均实跑 `PACK_ANIMAL_TRANSFER_CORE_CHECK_OK assertions=609 wiring=84`，继承 v27 的 508＋79并新增 101＋5；A2 保持 15 个 asmdef 目标文件、19 个程序集定义和 1551 个 GUID。当前磁盘实际 33 个历史工程全部执行通过；首轮全量运行 300 秒超时、两项旧工程文件路径参数错误、五项补跑及最终 33 项复跑均留痕。首次 33 项全过但汇总因旧预期 32 返回 1，修正计数门禁后通过。旧 v27 最终日志实际只有 31 个项目段却汇总为 32，旧记录保留，本轮以实际 33 项为准，不回写伪造旧证据。
- **边界**：本项只关闭双向装卸守恒，不包含通用驮畜采购／支付、多物种补给清单、车辆／船只实货支付、装卸 UI、运输 AI 或其他牲畜生命周期。新增 Unity 测试源码未由真实 Test Runner 执行，独立 reviewer 未启动；真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器与发布验收未完成。本切片未提交、未推送、未公开发布。

## D201 通用驮畜补给必须由实际付款事实与同一实货库存承载（2026-12-19）

- **单批次请求与旧马兼容**：UnitProvisioningCost 新增 packAnimalGoodsId／packAnimals，只表示一个通用物种批次；旧 horses 与通用批次同时为正、负数、羊 22、Exotic、非法货号和其他未映射货物均拒绝。ForCourier 继续显式使用旧 horses 批次，零动物请求不产生动物支付事实，不实现多物种清单。
- **实际支付字段互斥**：UnitFunding 新增 packAnimalGoodsId／packAnimalsPaid，通用请求只写通用字段，旧请求继续只写 horseGoodsId／horsesPaid。通用马 20 也只形成一份实际支付事实，避免 Equip 经新旧字段重复添加。新字段沿用既有 TransportUnitSaveData 引用，不新增平行 DTO 或单位 cargo 牲畜账本，旧档缺省为 0／InvalidGoodsId，SaveVersion 19 不变。
- **国库原子支付**：TryPayNational 在支出前同时核验 realm.treasury、真实粮食和所选驮畜库存，缺驮畜不得留下已扣货币或粮食；核验成功后才从同一 TreasuryVault 扣除对应货号并记录实际支付数量。货币仍以 realm.treasury 为唯一可支付余额，vault 货币储备不参与付款。
- **区域与来源回退**：CanPayFromRegional 全量核验所选真实驮畜库存及 NaN／Infinity，SpendRegional 仅在全量可付后扣减。NationalTreasury、CityTreasury、ProvinceTreasury、Personal／Household 既有国库↔区域回退不变，funding.source 回写真实付款方；国库成功、区域直付及个人／家族区域回退三个成功分支都记录 packAnimalsPaid。
- **装备只认实际支付**：UnitProvisioning.Equip 不使用 cost.packAnimals 凭空生成动物，只把 funding.packAnimalGoodsId 经 PackAnimalGoods 映射后按 packAnimalsPaid 添加。旧 horsesPaid 路径保留，非法实际货号不装备，请求三只但支付零／一只时只能装备零／一只。
- **验证与历史接线修正**：verifier v31 直接编译运行真实支付、库存、装备、映射及 v28 继承源码，Debug／Release 均实跑 `PACK_ANIMAL_PROVISIONING_CORE_CHECK_OK assertions=679 wiring=91`，继承 609＋84并新增 70＋7；当前实际 33 个历史工程与 A2（1551 GUID）全部通过。首次命令漏传 PROJECT_ROOT／SAVE_SRC导致源码路径失败；首轮历史回归有 14 项因旧 csproj 未纳入真实 PackAnimalGoods／PackAnimalKind 而编译失败，补齐同一真实源码引用后 33 项全过，未添加替代映射桩或放宽历史断言。
- **边界**：本项只关闭单物种通用驮畜付款与装备守恒，不包含多物种补给清单、车辆／船只实货支付、采购 AI、装卸 UI 或自动补给决策。六项新增 Unity 测试源码未由真实 Test Runner 执行，独立 reviewer 未启动；真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器与发布验收未完成。本切片未提交、未推送、未公开发布。

## D202 多物种驮畜补给必须由一次请求内的实际支付清单承载（2026-12-20，WIP／未验收）

- **清单嵌入既有结构**：UnitProvisioningCost 增加多物种请求清单（货号＋正整数数量），UnitFunding 增加实际支付清单；与旧 horses、D201 单物种批次三者互斥，一次请求只能一种。不新增平行支付账本、单位牲畜副本、独立 DTO 文件或 SaveVersion 19 变更。
- **原子支付与装备**：国库与区域库先核验全部物种与钱粮再支出任一项，任一缺货／数量非法不得部分扣除；国库、区域直付、个人／家族回退三个成功分支写同一实际清单并回写 funding.source；Equip 只按实际清单经 PackAnimalGoods 装备。
- **验证**：verifier v32 直接编译真实产品源码，Debug／Release 均 `PACK_ANIMAL_MANIFEST_CORE_CHECK_OK assertions=749 wiring=99`（继承 v31 的 679＋91）；35 项历史工程与 A2（1551 GUID）通过。**该切片仅为 WIP 提交（1ed2f96c），无独立复核、无真实 Unity COMPILE_OK／EditMode／PlayMode／存档／WebGL 验收，未写验收决策**。

## D203 命名由语义概念目录、语言词库与姓名格式语法共同承载（2026-12-26，核心验证通过／未验收）

- **语义概念目录是命名空间的唯一真源**：新增 `StreamingAssets/Base/Language/SemanticConcepts.json` 与静态 `SemanticConceptCatalog`（`ContentRegistry.Initialize/Reset` 接线，Mods 同名文件按 conceptId 覆盖）。概念带 `semanticField`、`parentId`（7 个顶层语义场、层级无环）、中文 `gloss`、`anchorKind/anchorId`（`goods` → `Goods.json` `goodsId`；`terrain` → `PlaceNameGenerator` 10 个地貌键）与 `nameScopes`/`nameWeight`。
- **命名空间不过于繁荣，但不止人名聚落**：131 个概念里只有 63 个进入 `person`/`dynasty`/`settlement`/`polity`/`goods` 五域白名单（goods 53、settlement 20、person 11、polity 7、dynasty 3）；硬规则「进入命名空间 ⇔ 有模拟锚点 + 声明 nameScopes + 权重 1..10」，不具名者权重为 0。62 条物产全部有锚点（53 可具名 + 9 仅锚定：奴隶、化学肥料、7 种矿石），10 个地貌键全部可具名；动作、质量、亲属称谓、社会角色等纯概念只有词汇、不具名。之所以不给所有 62 条物产放行：奴隶与化肥没有命名消费者且语义上不宜作专名，矿石只是冶炼原料。
- **词库把概念绑到语言词形**：`Language/<语言>/Lexicon.csv`（`conceptId,form,wordClass`）由 `ContentDefinitionIndex.PackLexicon` 载入 `LanguageDef.lexicon`；Laethis 35 条（10 地貌、4 水系、3 家畜、3 金属、2 纺织/食物/材料、5 质量、2 社会、4 亲属）。词库可收普通词，但只有命名空间内概念的词形能被姓名格式当取词来源（`NameGrammar.ValidateSource/ValidateSlotValue` 明确拒绝 `quality.great` 等）。
- **姓名格式＝槽位模板，不是每文明硬编码**：`NameFormats.json` 由 `ContentDefinitionIndex.LoadNameFormats` 载入 `LanguageDef.nameFormats`。槽位角色词表 given/family/patronymic/matronymic/generation/clan/nisba/epithet/dynasty；取词来源 `pool:given|family|city`、`lexicon:<conceptId>`、`kin:father.given|mother.given|father.family|mother.family|self.family|parent.clan`；槽位带 required/separator/gender/maxCount。`NameGrammar`（纯函数，同 seed 同结果）做结构匹配（允许可选槽缺席与 maxCount 有界重复）、拼装、格式校验、来源校验、合法组合校验（顺序、必填、性别、词池归属、词汇归属、亲属值一致、避讳字、同辈重名、名≠姓）与 `Generate`。Laethis 只 ship 2 个主格式（`laethis.person.male` / `.female` = given + family「Vaelic Velsor」）；罗马 tria nomina、阿拉伯 nasab 链、俄语父称、西班牙双姓、汉语姓前+避讳、王朝 clan 继承均为 v33 与 EditMode 测试里的合成格式，不作为内容发布。
- **本研究依据**：先查前沿与综述——Ramscar 等 2025 *Nature Communications*（姓名系统是组合式编码，受「编码大量身份」与「可习得可用」两约束）、罗马 tria nomina（praenomen/nomen/cognomen + filiation/tribus）、阿拉伯 ism/kunya/nasab/nisba/laqab、俄语名+父称+姓、冰岛父名制与《Personal Names Act》、西葡双姓与顺序规则、汉语姓+名字/号/字辈/避讳、韩语行列字、日语氏姓+1875 苗字义务、埃塞俄比亚名+父名链、蒙古父名属格+ovog、泰米尔父名首字母、希伯来 ben/bat；语义侧用 Trier 语义场、Berlin 民俗分类 5 层、Concepticon 概念集与 ICOS 2024 人类学名类型学。15 条证据与 URL 落在 `docs/plan-v3/research/NAMING_SEMANTICS_FACTS.md`，设计落在 `docs/plan-v3/NAMING_SEMANTICS_SYSTEM.md`，并登记进 `docs/README.md` 与总纲 P3.6。
- **验证与边界**：verifier v33 直接编译真实 `SemanticConcept*`、`LexemeDef`、`NameFormat*`、`LanguageDef`、`NameGrammar*` 等源码，Debug／Release 均 `NAMING_GRAMMAR_AND_SEMANTICS_CORE_CHECK_OK assertions=2153 wiring=107`（继承 v32 的 749＋99）；33 项历史核心工程 + v28 + v31 + v32 全过；A2 `files=15 asmdefs=19 guids=1564`（13 个新资产 meta）。本切片不改任何既有命名输出：`CharacterManager`/`AnchorGenerator` 仍走旧路径，`nameWeight` 无消费者，物产命名、音系/词形派生（俄语 -ович/-овна、蒙古属格、泰米尔首字母）与 UI 均未做。无独立复核、无真实 Unity COMPILE_OK／EditMode／PlayMode／存档／WebGL 验收。

## D204 命名系统接入人物名与聚落名消费者（2026-12-26，核心验证通过／未验收）

- **人物名走语言格式**：`CharacterManager.GenerateName(cultureId, type)` 由 `static` 改为实例方法；解析 文化包 → `data.languageId` → `ContentResolvers.Languages` → `PersonNaming.GenerateNamePart(language, type, NamingSeed, NamingDay, _nextCharacterId)`（type 0 男名／1 女名／2 姓）。`GameWorld.Core.InitializeSubsystems` 在 `_characterManager.Realms = realms;` 之后注入 `NamingSeed = randomSeed`、`NamingDay = currentDay`；随机由 `DeterministicRandom.Create(seed, day, entityId*131 + type*17 + 7)` 派生，同世界种子、同一天、同一实体必得同名，不同实体不再同名。语言无人名格式、组合不合法或取不到该段时回退旧路径 `ContentQueries.GetRandomName(value, type)`；旧路径在 rng 为空时用 `new Random(0)` 导致所有角色同名的缺陷因此不再是主路径。
- **不硬造不存在的亲属名**：`PersonNaming.TryGenerate` 在 `NameGrammar.GenerateParts` 校验失败时清空 given/family 并返回 false（首次验证失败 ASSERT 2183 即暴露了外泄半成品的问题），例如俄式父称格式在无父名上下文时返回空串交回旧词池，不生成缺父称的残名；`NameGrammar.Generate` 改为委托 `GenerateParts`，签名与输出不变，`NameGrammarResult.GetValue(role)` 让消费者按槽位取 `given`/`family`。
- **聚落名 = 地貌词干 + 聚落后缀（可回退纪念名）**：`PlaceNameGenerator` 新增 `FindTerrainWord`（语义目录已载入且该地貌概念在 `settlement` 域可具名时取 `language.lexicon` 词形，否则回退旧 `terrainWords`）、`FindLexiconForm`、`PickTerrainSemantic`（按 `SemanticConcepts.json` 的 `nameWeight` 加权，要求 `CanCombine` 且有词形）与 `GenerateFromLanguage(lang, suffixSemantic, rng)`；`Generate` 改走 `FindTerrainWord`，cliff/port 等既有组合规则不变。`GameWorld.Simulation` 的 `CreateCity` 以 `"city"`＋`DeterministicRandom.Create(randomSeed, currentDay, num*31 + 1)` 优先，空则 `FounderCity`（建城者纪念名），再空落 `新市镇`；`CreateWildernessSettlement` 以 `"home"`＋`num*31 + 2` 同构，空时不覆盖默认 `新拓居地`。`nameWeight` 由此第一次有真实消费者（plain 6 比 desert 2 更常作词干，sea 只属 `polity` 域、永不作聚落词干）。
- **Laethis 聚落后缀词与语源**：`Language.json` 补 `placeSuffixes`：city→hold、port→port、fort→wick、region→mark、home→stead，取自既有 `CityNames.csv`（Vaelport、Cinderhold、Thornstead、Bramwick、Pelford、Rynhaven）与古英语地名要素：stede「地方」、wic「聚落」、mearc「边界、边区」、hald「避难处」（Halstead）、port（拉丁 portus 借词）；证据补记于 `docs/plan-v3/research/NAMING_SEMANTICS_FACTS.md` §16。
- **验证与边界**：verifier v34 直接编译真实 `PersonNaming.cs`、`PlaceNameGenerator.cs`、`DeterministicRandom.cs` 及 v33 全部源码，Debug／Release 均 `NAMING_CONSUMERS_CORE_CHECK_OK assertions=3652 wiring=120`（继承 v33 的 2153＋107，新增 1499＋13）；33 项历史核心工程 + v28/v31/v32/v33 共 37 项全过；A2 `files=15 asmdefs=19 guids=1565`（+1 个 `PersonNaming.cs.meta`）。首次运行漏传环境变量、`TryGenerate` 失败时外泄半成品两处失败均留痕于 `verifier/runs/v34-runs.log`。不迁移既有存档里的旧名；`CharacterData.fullName` 仍是 `firstName + " " + lastName`，姓前格式未表达；`AnchorGenerator` 仍硬编码；`EpithetCatalog`、`goods` 域物产命名、音系/词形派生、其他语言词库与 Mod 覆盖样例均未做。无独立复核、无真实 Unity COMPILE_OK／EditMode／PlayMode／存档往返／WebGL 验收。

## D205 姓名类型学：复合语素来源、真实内容锚点与古今文明样本（2026-12-27，核心验证通过／未验收）

- **先修缺口：复合语素名无法表达**：D203/D204 的 `given` 槽只能取单一来源的一个值，双词干名（Æþel+ræd、Theo+doros）、神名句子式/祈愿式（Nabû-iddin、Bogdan、Yeho-natan）、行辈字+复合名（王仁智勇）都拼不出来。`NameSlotDef.source` 新增复合语法 `compound:<src1>+<src2>[+<src3>[+<src4>]]`：2–4 段、段间直接相接、不可嵌套；`NameGrammar.SplitCompound` 拆分并报错，`ValidateSource` 递归校验各段，`PickValue` 逐段取词后拼接（任一段为空即整体失败），`ValidateSlotValue` 以 `CompoundMatches` 递归枚举切分点复核「值 = 各段合法取值按序相接」，顺序颠倒、半段、带尾巴一律拒绝。避讳校验从 `given` 扩到 `generation` 槽（行辈字同属个人名；同辈重名仍只约束 given）。
- **语义锚点扩容只挂真实内容实体**：`anchorKind` 从 goods/terrain 扩到 `epithet`（`Epithets.json` 的 `id`，81 条，EpithetSystem 会真实赋予统治者）、`title`（`Titles.json` 的 `titleId`，15 条）、`trait`（`Traits.json` 的 `traitId`，108 条）、`religion`（`Religions.json` 的 `religionId`，45 条），由 verifier 逐条核验 id 存在。据此把 8 个既有概念（`quality.justice/great/glory/freedom`、`society.roles.king`、`action.guard/fight/build`）挂锚并新设 18 个概念：品质 12（courage/mercy/patience/fortune/love/peace/holiness/beauty/protection/wisdom/poetry/piety，锚对应 `epithet_brave`…）、图腾兽 2（`nature.animal.wolf/lion` → epithet_wolf/lion）、称号 2（`society.roles.emperor/khagan` → title_emperor/khagan）、神名要素 1（`society.belief.divine` → religion:100，分类节点 `society.belief` 不可具名）、祈使动词 1（`action.give` → trait `generous_2` 好施）。目录 131→150、可命名 63→89（仍被「不够 60%」断言钉住：890 < 900）、person 域 11→37；Laethis 词库 35 条一字未增——其中 `quality.great(Mor)/glory(Glor)/freedom(Frith)/society.roles.king(Rik)` 在挂锚后直接成为可作语素的真内容（`Glor`+`Rik` →「GlorRik」实测）。
- **为何选这些锚点**：姓名类型学（research 文档 §17，带 URL 与置信度）把姓名分成单名 / 复合双词干 / 神名句子式与祈愿式 / 多成分制与父名制 / 历法日名 / 绰号→姓等类型，对应所需的命名要素正是「品质（勇敢、公正、幸运…）」「身份（王、可汗、皇帝）」「神性（神）」「祈使（给予、护佑、征伐）」「图腾兽（狼、狮）」；这些在模拟里分别真实存在于词缀系统（统治者被赋予的 epithet）、头衔系统（titleId）、人物性格特质（generous_2）、宗教系统（religionId）。**不造神名**：`FaithSystem` 运行时的 `deities`/`chiefDeity` 字段在 `Religions.json` 45 条里没有任何内容（内容缺损，已登记），故 `society.belief.divine` 只锚到宗教粒度，不编造具体神名。
- **样本库（验证层，不伪造文明内容）**：verifier v35 的 `NamingTypologyChecks` 为 17 组文明/时期、19 个样本构造合成语言（复用真实语义目录的锚定概念作 lexicon）：阿卡德（2 段/3 段神名句）、古埃及（神+秩序）、古希腊（男女双词干）、希伯来（神名句+ben 父名）、日耳曼（Æþelræd）、凯尔特（战+王，Cingetorix）、斯拉夫（Bogdan）、伊朗（Bagabuxša）、古罗马（tria nomina+可选 epithet 名 Felix）、阿拉伯（ism+ibn+nisba）、汉语（姓+行辈字+复合名，避讳命中行辈字即拒）、蒙古（父名属格 -iin）、埃塞俄比亚（本名+父名）、泰米尔（父名首字母出前）、纳瓦特尔（历法日符单名）、阿坎（日名单名）、诺斯（本名+绰号）。每个样本断言：格式合法 → 角色序列吻合 → 期望名过校验 → 组合串一致 → 生成器同 seed 复现 → 篡改末槽被拒。
- **验证与边界**：v35 直接编译真实 `NameGrammar.cs` 等源码，Debug／Release `NAMING_TYPOLOGY_CORE_CHECK_OK assertions=4109 wiring=125`。v33 断言 2153→2376、v34 3652→3875（内容计数 131/63/53/20/11/7/3 改为 150/89/53/20/37/11/16，新增四种锚点存在性断言，原「outside naming space」负例改用仍未挂锚的 `quality.fate` 并补 `quality.glory`/`society.roles.king` 两个正例）；33 项历史核心工程 + v28/v31/v32/v33/v34 + A2（1565 GUID）全过。**未做**：affix/派生后缀机制（-iin、-sson/-dóttir、-ides、-ović、Kosename 缩短；蒙古 `-iin` 与泰米尔首字母在样本里借用后一槽位 separator 承载，是权宜）、人物名与聚落名未改走 compound（Laethis 内容/主格式不变）、宗教神祇名单仍缺、`EpithetCatalog` 仍零引用、`goods` 域仍无命名消费者；无独立复核、无真实 Unity COMPILE_OK／EditMode／PlayMode／WebGL 验收。

## D206 头衔↔名字双向桥、派生后缀与神祇名单缺口（2026-12-27，核心验证通过／未验收）

- **纠正 D205：头衔不是语义概念**：用户指出皇帝/可汗等本身就是头衔，且「头衔可以变成名字、名字也可以变成头衔」，把 `title_emperor/khagan` 挂进语义目录等于硬造「皇帝概念」，不符合通用系统只取各文明要素的定位。D206 删除 `society.roles.emperor`、`society.roles.khagan` 两个概念，`society.roles.king` 撤销 `title` 锚点回归纯概念；`anchorKind = title` 整类撤销，v33–v36 断言目录中不存在任何 title 锚点。语义目录 150→148 概念、可命名 89→86（仍 < 60%：860 < 888）、`person` 37→34、`polity` 11→8、`dynasty` 16→13；锚点 21 epithet / 1 trait / 1 religion / 62 goods / 10 terrain 不变。
- **头衔→名字（语言层承担）**：新增 `TitleFormDef`（`titleId` + `word`）；`LanguageDef` 增 `titleForms` 与 `titlePattern`；`NameGrammar` 新增取词来源 `title:<titleId>`（`ValidateSource` 要求语言给出该头衔非空词形，`PickValue` 返回词形，`ValidateSlotValue` 要求取值等于词形）。Laethis `Language.json` 增 `titleForms: [{title_king, Rik}]` 与 `titlePattern: "{title} {base}"`。凯尔特类型学样本的 `rix` 改由 `title:title_king` 供词（`compound:lexicon:action.fight+title:title_king` → Cingetorix）——头衔词形进入双词干名，不再是语义表里的「王概念」。
- **名字→头衔 / 称谓数据驱动**：`Titles.json` 15 条各增 `titleName`（王、皇帝、大汗、可汗、巴西琉斯、公爵…），`TitleDef`/`TitleDefinition` 加字段，`TitleManager.LoadFromContent` 透传。新增 `Simulation.Generation/TitleNaming`（+`.meta`）：`FindTitleWord(language, titleId)` 与 `ComposeRulerTitle(baseName, titleId, canonicalWord, language)`——语言有词形用词形（无模式时默认 `{base} {title}`）、语言声明 `titlePattern` 以它为准、否则退回通用称谓词 + `{base}之{title}`。`RealmTitleEvolution.GetRulerTitleDisplay` 删除按 titleId 硬编码「王/皇帝/可汗/大汗」的 `TitleWord` switch：头衔取 `TitleCatalog.Highest(TitleDerivedCategory.Landed)` 的 `titleId` 与 `titleName`，语言经 `ContentRegistry.Cultures` → `data.languageId` → `ContentResolvers.Languages` 解析（与 `CharacterManager` 同一路径）；无文化/语言上下文时仍输出「拉希斯人之王」，既有 `RealmTitleEvolutionTests` 期望不变。
- **先修/补齐缺口：派生后缀**：`NameSlotDef.suffix`（默认空）——取值 = 基值 + 后缀，随值保存/显示（`GenerateParts.values`、`Compose` 一致）；校验先剥离后缀再按该槽的 `source` 逐项校验基值（缺后缀、后缀对而基名不符均拒）；`ValidateFormat` 拒绝 >12 字符或含空白的后缀。样本随之从「借 separator 权宜」改为真机制：蒙古 `patronymic(suffix "iin")` →「Tsakhiagiin Elbegdorj」、泰米尔 `patronymic(suffix ".")` →「K. Duraisamy」；新增俄语男/女（`-ovich`/`-ovna`：Ivan Antonovich Petrov / Olga Antonovna Petrova）、冰岛男/女（`-sson`/`-sdóttir`：Bjorn Eriksson / Astrid Eriksdóttir；结构近似，真实冰岛语用属格 `Eiríks-`，已在 research §19.1 标注置信度中）、赫梯（地名槽 `pool:city` + `ili`：Hattus→Hattusili，结构示意非赫梯学定论）、希腊父称形容词（`kin:father.given` + `ides`：Perikles Xanthippides）、日本（源頼朝，姓+名连写）、朝鲜（金敏俊，姓 + 语义语素复合名）；另有 Laethis 词库词加后缀（`quality.great` Mor + `ric` → Morric）验证后缀对 `lexicon:` 源同样生效。类型学样本 19→28、文明组 17→22。
- **宗教神祇名单缺口已补（内容先于语义）**：`ReligionDef` 增 `chiefDeity`（string）与 `deities`（`List<Deity>`）；`GameWorld.Core` 初始化 faith 运行态（nodeType=1）时复制进 `FaithSystem.chiefDeity/deities`（字段早在运行态存在但全仓无赋值）。`Religions.json` 7 个根 religion（nodeType 0）与 23 个 faith 节点全部声明两字段：基督教各系（含合性论诸教会与东方亚述教会）→ 雅威；伊斯兰三派 → 安拉；儒教 → 昊天上帝；道教（黄老道）→ 太上老君；祆教正统/马兹达克派 → 阿胡拉·马兹达（symbol 圣火）、祖尔万派 → 祖尔万；摩尼教 → 明尊；佛教三系（内容自带「无神论/非神论」）与原始崇拜（mana 非人格化）/民间信仰（isFolkDefault 底层）**刻意留空**，verifier 断言其 `deities` 为空数组。共 24 条有主神（7 根 + 17 faith）、`deities[0].name == chiefDeity` 且带 domain；依据与 URL 见 research §19.3。神名要素 `society.belief.divine` 锚点未改（仍 religion:100），神名进入姓名语法不在本切片。
- **验证与历史同步**：verifier 新增 v36（`TitleAffixDeityCoreCheck`，继承 v35 全部检查 + `TitleAffixDeityChecks`），Debug／Release 均 `TITLE_AFFIX_DEITY_CORE_CHECK_OK assertions=4339 wiring=138`。v33 2376→2347、v34 3875→3846、v35 4109→4083（内容计数 150/89/53/20/37/11/16 → 148/86/53/20/34/8/13、title 锚点断言改负面、`lexicon:society.roles.king` 正例改负例、v35 的 compound 示例改 `title:title_king`、蒙古/泰米尔/凯尔特样本改走 suffix/title、`SemanticConceptDef`/`SemanticConcepts.json` 接线文本断言更新）。全部 40 个验证工程（33 项历史核心工程 + v28/v31/v32/v33/v34/v35/v36）Debug 实跑通过，Release 跑 v33–v36 通过；A2 `A2_VERIFY_OK files=15 asmdefs=19 guids=1567`（+`TitleFormDef.cs.meta`、`TitleNaming.cs.meta`）。Unity 侧 `NamingGrammarTests` 17→20 项（+`SuffixSource_AppendsDerivationAndValidatesBase`、`TitleSource_UsesLanguageTitleFormsAsNameElement`、`TitleNaming_ComposesRulerTitleFromLanguageForms`；`CompoundSource_…` 改用 `title:title_king` 并断言 `lexicon:society.roles.king` 被拒）。验证轨迹与失败修正（v33/v34/v35 缺 `TitleFormDef.cs` 编译项、v35 蒙古样本分隔符、v36 Titles.json 路径、俄语姓池混入女姓、非 faith 层 nodeType 断言语义）记录于 `verifier/runs/v36-runs.log`。
- **边界**：未做 Kosename 截短/改写派生（需截取而非追加）、变格基形、性别化姓氏词尾；未把神名接进姓名语法（theophoric 来源 `deity:` 类，需先把宗教/文化上下文接进 `NameGrammarContext`）；未补完整神祇群/节日；Laethis 主格式仍未改走 compound（新增 `titleForms` 仅 `title_king→Rik`，其余 14 个头衔无词形）；其他语言仍只有 Laethis；`AnchorGenerator` 仍硬编码；无独立复核、无真实 Unity COMPILE_OK／EditMode／PlayMode、无整世界存档往返、无 WebGL／浏览器／发布验收。D202–D205 仍为未验收状态。

## D207 姓名格式原型库（样本→抽象格式）与神职/神格语义替代神名（2026-12-27，核心验证通过／未验收）

- **用户要求与定位**：① D205/D206 的文明姓名名单只是样本库，系统要的是从中抽象出的**格式**，供自生成与架空复用；② 宗教不要直接用神名，神祇库须接**神职/神格**语义，并先盘点现有宗教系统；③ 多查并复核之前查过的资料；④ 与此前排队项按宪章原则同步推进、数据驱动、无硬编码文明 switch、命名空间仍 < 60%。
- **A. 姓名格式原型库**：新增 `Content.Modding/NameFormatArchetypeDef.cs`（`archetypeId`/`scope`/`gender`/`slots[]`，槽位字段 role/required/maxCount/suffixAllowed/sourceKinds/poolNames/kinArgs/compoundMinSegments/compoundMaxSegments/compoundSegmentKinds/requiredConcepts/forbiddenConcepts）与静态 `NameFormatArchetypeCatalog.cs`（`Initialize/Reset/Count/All/TryGet/Contains/Matches(def,format)/Matches(id,format)/FindMatching`，`Initialize` 在 `ContentRegistry.Initialize` 中紧随 `SemanticConceptCatalog.Initialize`，Mods 同名文件按 `archetypeId` 覆盖，`Reset()` 同步重置）；内容 `StreamingAssets/Base/Language/NameFormatArchetypes.json` 14 条 person 原型：mononym、dithematic、theophoric、given_patronymic、patronymic_given、given_patronymic_family、nasab_nisba、given_family、family_given、family_compound_given、family_generation_compound、given_family_epithet、given_nickname、given_family_two。`NameFormatDef` 增 `archetypeId`；`NameGrammar.ValidateFormat` 末尾在原型目录已加载且 `archetypeId` 非空时校验「存在 + `Matches`」；`ContentRegistry` 新增 `WarnNameFormatArchetypes()`（遍历 `Languages/nameFormats` 告警不匹配，加载期日志计数）；Laethis `NameFormats.json` 两个主格式标 `"archetypeId": "person.given_family"`。
- **B. 神职/神格语义 + 宗教数据改造**：盘点结论——`FaithSystem.type`（`FaithType` 7 值）全仓从未被内容赋值、`Deity.domain` 无消费者、`ReligionDef.worldview` 是 10 种自由文本、`SaintDef.domain` 为自由字符串、`Doctrines.json` 61 选项 7 pillar（ethics 18/doctrine 16/customs 9/institution 6/ritual 5/experience 4/material 3）。语义目录新增分类 `society.belief.office`（不具名）+ 18 子概念 `society.belief.office.{creator,sovereign,lawgiver,judge,savior,wisdom,light,time,fate,storm,sun,sea,war,fertility,death,healing,craft,fire}`（不具名、无锚点、不进命名空间），`society.belief.divine` gloss 改注「神祇身份由神格概念承担」；总数 148→167，可命名仍 86（86×10 < 167×6），域计数与锚点分布不变。`Deity` 改为仅 `officeConceptId` + `importance`（删 name/domain/symbol/festivals）；`ReligionDef` 删 `chiefDeity`，增 `faithType`（`FaithType` 枚举字段）、`chiefDeityOffice`、`deities`；`FaithType` 末尾增 `Dualistic`；`FaithSystem.chiefDeity` → `chiefDeityOffice`；`GameWorld.Core` faith 初始化写 `faithSystem.type = value.faithType ? value.faithType : faithSystem.type; faithSystem.chiefDeityOffice = value.chiefDeityOffice ?? "";` 并保留 `deities.AddRange`。`Religions.json` 30 条 nodeType 0/1 条目全部改为 `faithType`(int)+`chiefDeityOffice`+`deities:[{officeConceptId,importance}]`（nodeType 2/3/4 清除旧字段）：基督教各系 Monotheistic creator1.0+savior0.8；伊斯兰三派+哈瓦利吉 Monotheistic creator1.0+sovereign0.8+lawgiver0.6；佛教三系系别 Atheistic 空；华夏祭祀/儒教 Henotheistic sovereign1.0；道教 Polytheistic creator1.0+savior0.8；祆教正统/马兹达克 Dualistic wisdom1.0+light0.8（正统派另 +creator0.6）；祖尔万派 Dualistic time1.0+fate0.6；摩尼教 Dualistic light1.0+sovereign0.7；原始崇拜 Animistic 空；民间信仰 Polytheistic 空。24 条有主神格、6 条空。
- **C. 复核依据（research §20）**：阿胡拉·马兹达 = Lord Wisdom/Wise Lord 且为创世主（Iranica AṦA、哥廷根大学伊朗学页、Dhalla）；祖尔万 = 时间神（Iranica ZURVAN），但「独立祖尔万教派」证据学界有争议（Iranica ZURVANISM）——内容中 503 为既有 school 节点，神格 time+fate 并标注定性存疑；昊天上帝 = 郊祀至上神/天命主宰（中国宗教学术网、青松观 PDF、山东大学 PDF）；明尊 light+sovereign（沿用 Iranica Manicheism ii + ZURVANISM 条）；神格分类词汇依据 Thompson 母题索引神祇分类（Wikipedia 整理）、Gettysburg「Deity Types」读本、Cambridge 论文。太上老君/基督教/伊斯兰/佛教非神论沿用 D206 依据，未发现反证。
- **D. 验证器**：新增 `verifier/v37/NamingArchetypeOfficeCoreCheck`（v36 桩 + `NameFormatArchetypeDef.cs`/`NameFormatArchetypeCatalog.cs`/`FaithType.cs` 编译项）。v37 每个类型学样本调用 `RunTypologySample` 时前置断言 archetypeId 非空+存在+`Matches`，并记录每条原型至少被 1 样本命中；新增西班牙双家姓样本（29 个，`person.given_family_two`）；宗教段改为神格断言（字段集合仅 `officeConceptId`+`importance`、`deities[0].officeConceptId == chiefDeityOffice`、`faithType` 枚举逐条匹配、神名「雅威/安拉/太上老君/阿胡拉·马兹达/明尊」不得出现在 0/1 条目的 name/domain/chiefDeityOffice/deities/faithType 字段与旧字段名）；新增 `ArchetypeAndOfficeChecks()`（14 原型结构合法性+全部被命中、Laethis 符合、负例、18 神格概念、167/86/34、接线源码断言）。Main 输出 `NAMING_ARCHETYPE_OFFICE_CORE_CHECK_OK assertions=5344 wiring=147`。v33–v36 同步：语义计数 148→167、csproj 增原型两源码（v33–v36），v36 再加 `FaithType.cs` 且宗教段替换为神格版（v36 现 4886＋140）。
- **E. 验证与历史同步**：v37 Debug `5344＋147`；v33 2498＋107、v34 3997＋120、v35 4234＋125、v36 4886＋140；41 个工程（33 历史 + v28/v31–v37）Debug 全过；A2 `files=15 asmdefs=19 guids=1570`（+`NameFormatArchetypeDef.cs.meta`、`NameFormatArchetypeCatalog.cs.meta`、`NameFormatArchetypes.json.meta`）；Unity EditMode 源码 `NamingGrammarTests` 20→21 项（TearDown/LoadLaethis 同步 init/reset 原型目录，新增 `FormatArchetypes_MatchLaethisFormatsAndRejectMismatches`：顺序错位、未知 id、神名祈愿式缺 divine、双词干禁后缀、单名式允许后缀）。失败与修正轨迹（v37 缺 `FaithType.cs` 编译项、`ContentPaths` 缺 `using MyriadCreation.Core`、Assert `out` 变量、运行时需 export 环境变量、Religions.json 历史文本中的「昊天上帝/祖尔万」致断言过严改为字段级、根节点 505 不在 faith 层字典）记于 `verifier/runs/v37-runs.log`。
- **边界**：`SaintDef.domain` 仍为自由字符串未改；`FaithSystem` 运行态无神格消费者（`chiefDeityOffice` 仅接线存储）；神格/神名未进入姓名语法（`deity:` 类来源未做）；未补圣徒列表、节日、神祇群；未做 Kosename、变格基形、其他语言与其余头衔词形、`AnchorGenerator`、`goods` 域物产命名；无独立复核、无真实 Unity COMPILE_OK／EditMode／PlayMode／存档往返／WebGL／发布验收。D202–D206 仍为未验收状态。

## D208 样本库修正、姓名格式普适化与神格/神职/主保对象三分（2026-12-27，核心验证通过／未验收）

- **用户要求**：① 修正所有样本库已知错误（旧误写宗教名并不存在，正确的是道教）；② 样本库保留，但系统要的是从中抽象出来、具有普适性的格式；③ 神格与神职不是一回事，神职须大幅细化（战神/军神/战争之神是不同概念）；④ 纳入主保对象（如盗贼之主保）；⑤ 把未做的地方整体规划，后续按宪章继续做；不懂的先查前沿学术资料、复核此前查过的东西。
- **A. 样本库修正**：`Religions.json` 403 宗教名误写已正名为「道教」，school →「天师道（正一盟威之道）」，founder →「张道陵」，去掉「黄老道」标签。v37 类型学样本 4 处修正：古埃及 `Atenmaat`→真实神名式 **Amenhotep**（Amen+hotep）；阿拉伯 nisba `Hāšim`→形容词 **Hāšimī**；「纳瓦特尔/玛雅」→「纳瓦特尔（阿兹特克）」；新增古诺斯母名式 **Loki Laufeyjarson**（Laufey+jarson，类型学样本 29→30）。历史文档中的同一误写一并正名为「道教」（verifier 的负向断言保留原词）。
- **B. 格式原型普适化**：`NameFormatArchetypes.json` 14 条改为按结构命名（`person.mononym`、`compound_given`、`theophoric`、`given_patronymic`、`patronymic_given`、`given_patronymic_family`、`given_lineage_nisba`、`given_family`、`family_given`、`family_generation_given`、`given_family_epithet`、`given_nickname`、`given_double_family`、新增 `given_matronymic`）；旧文化绑定 id（dithematic/nasab_nisba/family_compound_given/given_family_two）全部移除；槽位来源放宽（given 可接 composite/compound，family 可承自父母，patronymic 可接复合名，另有 suffixAllowed 等）。样本只是实例，Laethis 仍标 `person.given_family`。
- **C. 神格/神职/主保三分**：`SemanticConcepts.json` 167→293（可命名仍 86，86×10 < 293×6；锚点与域计数不变）。`society.belief.nature`（神格，4 类 48 叶：cosmic 9/astral 13/earth 9/life 17）；`society.belief.office`（神职，5 类 60 叶：cosmic 10/warfare 10/celestial 13/life 15/society 12），其中战争领域拆为 `war_itself`（战争之神：战争本体拟人化）、`war_god`（战神：主宰战事胜负）、`army_god`（军神：军队军人守护），另有 victory/strategy/valor/terror/slaughter/duel/border，其余补 sustainer/destroyer/messenger/scribe/guardian、childbirth/agriculture/livestock/hunting/psychopomp/underworld_judge/marriage/hearth/door、craft/smith/trade/wealth/knowledge/writing/poetry/music/city_guardian/local_land/mountain/road；`society.belief.patronage`（主保对象 25 叶：thieves/travelers/merchants/sailors/fishermen/scholars/craftsmen/farmers/soldiers/healers/lovers/children/women_childbirth/dead/prisoners/lost_causes/gamblers/miners/hunters/musicians/poets/messengers/exiles/household/city）。旧混用 id `office.{wisdom,light,time,fate,storm,sun,sea,war,fertility,death,healing,craft,fire}` 全部退役。
- **D. 数据模型与内容**：`Deity` 改为 `{officeConceptId, natureConceptId, patronageConceptId, importance}`（神职/神格/主保三字段 + 权重）；`ReligionDef`/`FaithSystem`/`GameWorld.Core` 注释与复制同步；`Religions.json` 30 条 nodeType 0/1 条目全部改写（24 条有主神职、佛教 4 条 + 原始崇拜 600 空、民间信仰 601 无单一主神但 6 条带主保：城隍—city、妈祖—sailors、财神—merchants、土地—farmers、文昌—scholars、灶君—household）。
- **E. 学术依据（research §21）**：神格/神职区分引罗马 indigitamenta 与 Di indigetes 的职能神研究（德里大学《Ancient Roman Religion》读本、西语维基）、中国民间信仰官僚模式（武雅士《神、鬼与祖先》，社科院 PDF）与城隍双重职能、道教神谱的职能分工（青松观 PDF）；战争三分引 Ares/Athena 对比（HistoryExtra）、Enyo（vectree/mitologicus，诗人以 Enyo 代指 war 本身）、罗马 Mars/Bellona/Victoria/Virtus/Nerio、List of war deities（Montu/Sekhmet/Nergal/Ninurta/等）；主保引天主教圣人主保列表（Dismas—盗贼、Nicholas—水手/商人/孩童/悔改盗贼、Christopher—行旅、George—士兵等）、Hermes（RIT 论文/World History Encyclopedia：商人/盗贼/行旅/信使/亡魂引路）、Hephaestus/Athena 等与东亚妈祖/文昌/关帝/城隍/土地/灶君。置信度与 URL 见 research §21。
- **F. 验证器**：新增 `verifier/v38/SemanticOfficeRefineCoreCheck`（继承 v37 全部检查 + `SemanticOfficeRefinementChecks`）；v33–v35 语义计数 167→293；v36/v37 宗教检查段改为 D208 字段级断言；v37 原型检查改为 14 新 id + 旧 id 移除 + 放宽来源断言 + 30 样本；v38 检查 nature 52/office 65/patronage 25、293 总数、86 可命名不变、war 三 gloss 分立、25 主保对象、道教正名、6 条 patronage、原型普适性与 EditMode 源码断言。通过：v38 Debug/Release 7814＋150；v33 3612＋107；v34 5111＋120；v35 5348＋125；v36 6336＋140；v37 6902＋147（均 Debug/Release）；可定位到的 14 个 verifier 工程（v23–v28、v31–v38）Debug 全过；A2 `files=15 asmdefs=19 guids=1570`。轨迹见 `verifier/runs/v38-runs.log`、`verifier/v38/ACCEPTANCE.md`。
- **G. 规划**：新增 `docs/plan-v3/SEMANTICS_ROADMAP.md`，按 D209 神职/神格进入姓名语法（宗教上下文→theophoric）→ D210 家庭上下文/派生姓名/姓前显示 → D211 非人物消费者（AnchorGenerator/物产命名）→ D212 其余语言/头衔/Mod/存档 → D213 Unity 真实验收与独立复核排序。
- **边界**：神职/神格尚未进入姓名语法（`office:`/`nature:` 来源未做，列入 D209）；`SaintDef.domain` 仍为自由字符串；未改 `Doctrines.json`；未补完整神祇群/节日/圣徒；无真实 Unity COMPILE_OK/EditMode/PlayMode；无独立复核。

## D209 神职/神格进入姓名语法：宗教上下文与 office:/nature: 神名语素（2026-12-27，核心验证通过／未验收）

- **目标**：按 `SEMANTICS_ROADMAP.md` D209，把 D208 细化出的神职/神格语义接进真正的姓名消费者，使神名祈愿式不再只用泛化的 `society.belief.divine`，同时不发明具体神名、不扩张命名空间。
- **A. 宗教上下文**：`NameGrammarContext` 增 `religionId`（信仰 id，默认 -1）、`primaryOfficeConceptId`、`primaryNatureConceptId`、`patronageConceptId`（D209）；`PersonNaming.ApplyFaithContext` 写入四字段；`PersonNaming.GenerateNamePart` 新增带 `NameGrammarContext` 重载（旧 5 参重载保持兼容，纯神名式语言在无上下文时返回空由调用方回退旧池）；`CharacterManager` 增 `System.Func<int, FaithSystem> FaithResolver` 与 `BuildNameContext(faithId)`，从 `FaithSystem.chiefDeityOffice` 与匹配的 `Deity` 取主神神格/主保；`GenerateName(cultureId, type, faithId = -1)` 让主要出生/建国/配偶/宫廷调用点传入 faithId；`GameWorld.Core` 在创建角色管理器后注入 `_characterManager.FaithResolver = GetFaithSystem`。
- **B. office:/nature: 来源**：`NameGrammar` 新增 `office:<conceptId>`、`nature:<conceptId>` 两种来源。规则：① 只允许出现在 `compound:` 段内，单独作槽位来源被拒；② 必须是 `society.belief.office.*` / `society.belief.nature.*` 的叶子概念，分类节点、D208 已退役混合 id、普通概念均被拒；③ 生成/校验时须与 `NameGrammarContext.primaryOfficeConceptId/primaryNatureConceptId` 一致，无上下文不得凭空生成神名；④ 词形来自语言 `Lexicon.csv`（不要求 `IsNameable`），这些概念仍不进入语义命名空间（86 可命名不变，293×0.6 > 86×1）。
- **C. 词库与原型**：Laethis `Lexicon.csv` 35→41 行，增 6 个神职/神格词形（creator=Ael、light=Lux、war_god=Bell、wisdom=Vid、healing=Med、fortune=Fel）；`NameFormatArchetypes.json` 所有 `compoundSegmentKinds` 纳入 `office`/`nature`（原型数仍 14）；`NameFormatArchetypeCatalog` 将 office/nature 视为神性语素：`person.theophoric` 的 `requiredConcepts: society.belief.divine` 由其满足，`person.compound_given` 的 `forbiddenConcepts: society.belief.divine` 同样禁止；带神性复合 given 的 `given_patronymic` 等格式可命中。
- **D. 学术依据（research §22）**：神名式姓名=神名/称号/divine element + 祈愿/动词/属性语素，可前置或后置；LGPN 希腊神名式（神名从不后置，-genes/-dotos/-doros/-philos/-kles/-phanes，另有中性 theos 型）；Cambridge《Babylonian Male Names》（DN-iddin 可替换诸神，通常取家乡主神，受地方习俗/职业/神阶影响）；希伯来 Yeho-/El；埃及 Amenhotep、巴比伦 Nabû-kudurri-uṣur 长句名。系统不存神名，因此以 office/nature 概念充当神性语素，由宗教上下文（主神神职/神格）决定选用，符合“家乡主神”观察且无硬编码专名。
- **E. 验证器**：新增 `verifier/v39/ReligionNamingCoreCheck`（继承 v38 全部检查 + `ReligionContextNamingChecks`）：41 行词库、6 个神职/神格词形、86 可命名不变、office/nature 来源正负例（仅 compound、叶子、前缀、缺词形）、theophoric/compound_given 原型判定、上下文匹配/缺失/错误神职拒绝、真实 `Religions.json` 100（creator+light）驱动样本 AelGlor/LuxMor、given_patronymic 兼容、PersonNaming 上下文重载、CharacterManager/GameWorld/NameGrammarContext 接线、EditMode 测试源码断言。v33–v38 同步 Laethis 词库 41 行、`GenerateName` 新签名与带上下文调用文本断言。通过：v39 Debug/Release 7903＋157；v33 3630＋107、v34 5129＋120、v35 5366＋125、v36 6354＋140、v37 6920＋147、v38 7832＋150（Debug/Release）；可定位的 15 个 verifier 工程 Debug 全过；A2 `files=15 asmdefs=19 guids=1570`；EditMode `NamingGrammarTests` 增 `ReligionContext_GatesOfficeAndNatureTheophoricMorphemes`。轨迹见 `verifier/runs/v39-runs.log`、`verifier/v39/ACCEPTANCE.md`。
- **边界**：未改 `SaintDef`（无主保字段）；`patronage` 仅作为上下文携带，尚无姓名/称号消费者；未让神职/神格作非 compound 槽位来源（按设计只允许神性复合）；未补完整神祇群/节日/圣徒；未做 D210（家庭上下文/派生/姓前显示）；无真实 Unity COMPILE_OK/EditMode/PlayMode；无独立复核。

## D210 家庭上下文、派生姓名与姓前显示（2026-12-27，核心验证通过／未验收）

- **目标**：按 `SEMANTICS_ROADMAP.md` D210，让父称/母称格式拿到真实亲属值，补齐无规则硬编码的派生姓名（替代形/属格基形、昵称）与 `CharacterData.fullName` 的姓前式显示。
- **A. 家庭上下文**：`PersonNaming.ApplyFamilyContext` 写入 `fatherGiven/motherGiven/fatherFamily/motherFamily/selfFamily/siblingGivenNames`（去重、跳空）；`CharacterManager` 新增 `GenerateName(cultureId, type, faithId, fatherId, motherId, selfFamily, fallbackName)` 与 `BuildNameContext(faithId, fatherId, motherId, selfFamily)`，`Procreate` 出生时给名、姓都传真实父母与同辈已用名；新生儿姓氏可走语言格式（如父称姓），失败回退父亲姓；旧 `pool:family` 通过 `selfFamily` 继续继承父姓。旧三参 `GenerateName` 与旧 `BuildNameContext(faithId)` 保留不动，建国/初始统治者调用点不受影响。`PersonNaming.GenerateNamePart` 遇同辈重名/避讳/宗教上下文不满足按同一确定性 rng 最多重试 8 次，稳定失败才返回空交回旧词池。
- **B. 派生方式**：`NameSlotDef.derivation`（字符串枚举，`NameDerivations`：`none`/`suffix`/`root`/`truncate`）；空串或 `none` 且有 `suffix` 时按旧行为视作 `suffix`。`suffix` 接后缀（缺 suffix 报错）；`root` 去词尾变格——来源值命中某词位 `alternateForms` 时还原为词库基形，否则原样；`truncate` 取该词位 `alternateForms` 中的替代/昵称形（多个按 rng 选，无替代形则生成失败，不在代码里硬切）；`root`/`truncate` 不允许用于 `compound:` 整体。生成与校验共用 `ApplyDerivation`/`DeriveCoreOutputs`。
- **C. 词位替代形**：`LexemeDef.alternateForms`（`List<string>`，新四参构造；旧三参/旧三列 CSV 仍有效）；`ContentDefinitionIndex.PackLexicon` 解析 `Lexicon.csv` 第 4 列 `alternateForms`（`|` 分隔）。Laethis 词库仅增表头列名，41 条正文不变；替代形（俄语 Саша、冰岛 Jóns 等）由语言按词法登记，不写死昵称表。
- **D. 姓前式显示**：`PersonNaming.GetDisplayStyle` 按语言主格式判 `family` 槽是否在 `given` 槽前并取 `format.separator`；`CharacterManager.CreateCharacter` 写入 `CharacterData.nameFamilyFirst/nameDisplaySeparator`；`CharacterData.fullName` 据此拼「姓+分隔+名」，不改 `firstName/lastName` 存储，旧存档缺省仍「名 姓」。
- **E. 学术依据（research §23）**：冰岛国家登记处/Ísland.is 属格父称（Jón→Jóns+son→Jónsson）；Cornell/Elon.io 俄语父称（-ович/-овна）与正式顺序；Wiktionary/Slavic name suffixes 的 Саша 型非规则昵称；IFLA/Liverpool/UCSD 的汉语姓前式。
- **F. 验证器**：新增 `verifier/v40/FamilyDerivationCoreCheck`（继承 v39 + `FamilyDerivationChecks`）：词位替代形、truncate 生成/校验/拒绝基形/多形确定性/无替代形失败、root 还原与拒绝未还原形、未知派生/缺后缀/compound 派生被拒、家庭上下文写入与父称样本、同辈重名重试耗尽、4 个新类型学样本（样本 32→36）、显示风格（汉语姓前、拉丁名姓）、源码接线（LexemeDef/ContentDefinitionIndex/NameSlotDef/NameGrammar/PersonNaming/CharacterData/CharacterManager/EditMode 测试/Lexicon 表头 41 行）。通过：v40 Debug/Release 8002＋165；v33–v39 Debug/Release 全过（3630＋107 / 5129＋120 / 5366＋125 / 6354＋140 / 6920＋147 / 7832＋150 / 7903＋157）；16 个 verifier 工程 Debug 全过；A2 `files=15 asmdefs=19 guids=1570`；EditMode `NamingGrammarTests` 新增 3 个 D210 测试。轨迹见 `verifier/runs/v40-runs.log`、`verifier/v40/ACCEPTANCE.md`。
- **边界**：命名避讳字仍无真实内容来源（`LanguageDef`/文化暂无避讳表，只能由调用方显式写 `tabooCharacters`）；无词位替代形时的规则型截短（非规则昵称）不做；俄语 -ович 前辅音交替、性别化姓氏词尾（Petrov/Petrova）未自动派生；未改 `AnchorGenerator`/物产命名/其余语言；未做真实 Unity COMPILE_OK/EditMode/PlayMode/存档/WebGL 与独立复核。

## D211 非人物命名消费者：AnchorGenerator 去硬编码与 goods 物产命名（2026-12-27，核心验证通过／未验收）

- **目标**：按 `SEMANTICS_ROADMAP.md` D211，清掉聚落生成器内的硬编码中文名，把 `goods` 53 个可命名概念接上真实命名消费者，并保持宪章原则 6（数据驱动、无文明硬编码 switch）。
- **A. AnchorGenerator 去硬编码**：删除 `GenerateName(TileData, SiteMode, SettlementForm)` 及「山/海/原/润/干/丰/寨/营/城/村」字面量；新增注入委托 `public Func<TileData, SiteMode, SettlementForm, string> NameResolver`，`CreatePair` 优先调用，解析器缺失或返回空时退回中性占位名 `settlement_<anchorId>`；生产聚落不再对中文「村」后缀截尾拼「农场/庄园」，保留原聚落名。`GameWorld.Generation.GenerateSettlements` 创建 `AnchorGenerator` 后注入 `GenerateInitialSettlementName`。
- **B. 生成期聚落命名**：`GameWorld.Generation.GenerateInitialSettlementName` 以 `NameGrammar.Generate(NamingScopes.Settlement, language, ctx, rng, out errors)` 走 settlement 格式；`ctx.placeSuffixSemantic` 按 `FortifiedOutpost→fort`、`SettlementForm.City`（海岸→port，否则 city）、其余→home；rng 由 `DeterministicRandom.Create(randomSeed, 0, tile.tileIndex*31 + (int)mode*7 + (int)type)` 派生；生成期尚未分配文化，语言取 `ContentResolvers.Languages.All` 中 `languageId` 字典序最小者（稳定可复现），无语言则返回空由 AnchorGenerator 占位。
- **C. NameGrammar 非人物来源**：新增 `scope:<命名域>`（校验目录域与语言词形；生成时按 `SemanticConceptCatalog.GetByScope` + `nameWeight` 加权抽词并验证词形属于该域）、`goods:primary|origin`（从上下文 `goodsConceptId/goodsOrigin` 取值；primary 须为 goods 命名空间可名概念并核对语言词形）、`place:primary|<后缀键>`（读 `LanguageDef.placeSuffixes`，`primary` 用上下文 `placeSuffixSemantic`）；新增 `NameGrammar.Generate(scope, language, ctx, rng, out errors)` 与 `FindFormat`；`NameSlotRoles` 增 `item`（数组 9→10）。
- **D. 物产命名真实消费者**：新增 `Simulation.Generation/GoodsNaming.cs`（+`.meta`）：`IsNameableGoodsConcept` 检查 `goods` 命名空间；`Generate(language, goodsConceptId, rng, out errors, origin = null)` 构造上下文后走 `NameGrammar.Generate(NamingScopes.Goods, ...)`，错误返回空串；`CreateRng` 委托 `DeterministicRandom.Create`。`DynamicGoodsRegistry.TryCreateAlloy` 增可选参数 `LanguageDef language = null, string semanticConceptId = null, string originName = null`：`nameOverride` 为空且提供语言+概念时调 `GoodsNaming.Generate`，否则保留旧 `铜-锡合金/合成物` 默认名（既有测试与调用兼容）。
- **E. 内容与原型**：Laethis `Lexicon.csv` 41→84 条（补 43 个缺失 goods 概念词形：装备/食材/材料/金属/纺织/动物/作物）；`NameFormats.json` 增 `laethis.settlement.generic`（`scope:settlement` + `place:primary`）与 `laethis.goods.generic`（`goods:primary` + 可选 `goods:origin`），Laethis 格式 2→4；`NameFormatArchetypes.json` 增 `settlement.lexeme_suffix` 与 `goods.lexeme_origin`（14→16），槽位来源种类扩入 `scope`/`goods`/`place`（按数据驱动匹配）；`NameFormatArchetypeCatalog.LoadFile(path, isMod)` 在 Mod 覆盖同名原型时 `Debug.LogWarning("[NameFormatArchetypeCatalog] Mod 覆盖原型 ...")`。
- **F. 测试与验证器**：新增 `verifier/v41/NonPersonNamingCoreCheck`（继承 v40 + `NonPersonNamingChecks`）：16 原型、goods/settlement 格式与原型匹配、53 个 goods 概念逐个无错生成且带 origin `Karnhold` 精确等于 `name + " Karnhold"`、非 goods 拒绝、gold=`Aur`/`Aur X`、settlement `home→stead` / `city→hold` / 同 rng 确定 / 未知后缀报错、AnchorGenerator 旧字面量与 GenerateName 移除及委托/GameWorld/GoodsNaming/DynamicGoodsRegistry/Mod 告警/EditMode 源码接线断言。v33–v40 同步：词库 84、格式 4、原型 16、旧 person 专用循环按 scope 跳过非人物条目；v33 csproj 补 `PlaceNameGenerator.cs` 并补 `Language.json.placeSuffixes` 读取。EditMode `NamingGrammarTests` 增 `GoodsNaming_AllGoodsConcepts_GenerateValidNames_WithOptionalOrigin` 与 `SettlementFormat_GeneratesViaSemanticScopeAndPlaceSuffix`。
- **G. 验证与边界**：v41 Debug/Release `NON_PERSON_NAMING_CORE_CHECK_OK assertions=8280 wiring=166`；v33–v40 Debug/Release 全过（v33 3763＋107、v34 5262＋120、v35 5499＋125、v36 6487＋140、v37 7055＋147、v38 7967＋150、v39 8038＋157、v40 8137＋165）；16 个 verifier 工程 Debug 全过；A2 `files=15 asmdefs=19 guids=1571`；EditMode/PlayMode、整世界存档、WebGL 与独立复核未做。生成期语言仍取默认最小 id，未按文化归属；`DynamicGoodsRegistry` 仅显式传语言+概念时走新消费者；未做 D212（其余语言、其余 14 个头衔词形、Mod 语义合并、旧档名字迁移）。



## D212 头衔词形补全、Mod 语义合并与旧档姓名迁移（2026-12-27，核心验证通过／未验收；含同日修订）

- **目标**：按 `SEMANTICS_ROADMAP.md` D212，补全 15 个头衔词形、补 Mod 语义合并样例与旧存档姓名迁移策略，并保持宪章原则 5（不预造无消费者抽象）与原则 6（数据驱动、无文明硬编码 switch）。
- **修订（用户反馈）**：初次提交曾新增两个虚构语言包 `Palimar`/`Solenne`；用户明确否决「虚构内置语言包」，要求内置语只允许现实语言且数据基本完整。修订后已从工作树与 2.0 分支移除这两个语言包及全部相关 meta，基础内容只保留核心设定语言 `Laethis`；后续若加入内置现实语言包，必须使用现实语言资料并具备较完整的数据集（词库、姓名池、格式、地名后缀、头衔词形等），不得以虚构语言冒充内置语言。v42 断言 `Base/Language` 当前只有 `Laethis` 一个目录。
- **A. 15 个头衔词形**：`Titles.json` 的 15 个既有 `titleId` 在 `Laethis/Language.json.titleForms` 中全部补齐（15 条、同语言内唯一、无空白，`titlePattern` 保留 `{title}`/`{base}`）。保留 `title_king=Rik`，并补 `title_duke=Duk`、`title_emperor=Ardrik`、`title_vassal_king=Nedrik`、`title_khagan=Khaan`、`title_khan=Klan`、`title_basileus=Vasil`、`title_marquis=Markis`、`title_count=Komes`、`title_baron=Baron`、`title_zhuhou=Fyrst`、`title_qingdafu=Hersir`、`title_prefect=Stath`、`title_magistrate=Reeve`、`title_gov_general=Vogt`。不新增 `title` 语义锚点或皇帝/可汗语义概念，不改 `TitleNaming` 逻辑。
- **B. 旧存档姓名迁移**：`CharacterSaveData` 增 `nameFamilyFirst`（默认 false）与 `nameDisplaySeparator`（默认 `" "`），在 `FromCharacter` 捕获、`ToCharacter` 恢复；旧档缺字段按默认「名 姓」显示，已有 `firstName/lastName` 原样保留、不重命名、不按新语言/新语义目录回写；旧中文占位名、旧池名、D211 占位聚落名均不改写。新增 `docs/plan-v3/NAME_SAVE_MIGRATION.md`。
- **C. Mod 语义合并样例与文档**：新增 `docs/plan-v3/examples/mods/Language/SemanticConcepts.json`（按 `conceptId` 覆盖 `quality.great` + 追加无锚点 `quality.serenity`）与 `docs/plan-v3/MOD_SEMANTICS_MERGE.md`（Base→Mods 覆盖追加、命名空间白名单不可绕过、无删除/tombstone、Mod 不改写已存姓名）；示例只放 docs，不改变 `StreamingAssets` 默认内容。
- **D. 学术依据（research §24）**：W3C《Personal names around the world》与 Wikipedia 姓名顺序条目区分 given–family、family–given 与无分隔书写，支持系统按语言格式声明顺序而不硬编码；内置语言政策记录为「不虚构内置语言包，若做须用现实语言较完整数据」，属于产品约定。
- **E. 验证器与测试**：`verifier/v42/TitleModSaveCoreCheck`（继承 v41 + `TitleModSaveChecks`）：当前基础只有 Laethis 一个语言目录、84 词位/4 格式/15 头衔、三语言全 goods 概念可生成（仅 Laethis）、home 后缀、人名消费者与显示风格、标题拼装（`Rik X`/`Duk X`/缺词形回退 `王 X`）、临时 Base+Mods 实跑语义合并（293→294、86 可命名不变）、`CharacterSaveData` 字段源码断言、迁移/Mod/语言政策文档断言、EditMode 测试源码断言。v35–v41 同步把「Laethis 无 `title_duke` 词形」负例改为未知 id `title_missing_form`，并把 `titleForms.Count == 1` 改 `== 15`。EditMode `NamingGrammarTests` 增 `AllTitleForms_CompleteForBaseLanguage` 与 `ModSemanticOverlay_MergesByConceptId`。
- **F. 验证与边界**：v42 Debug/Release `TITLE_MOD_SAVE_CORE_CHECK_OK assertions=8722 wiring=168`；v33–v41 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1571`（删除虚构语言包后回到 1571）。仍未做真实 Unity COMPILE_OK/EditMode/PlayMode、整世界存档往返、WebGL 与独立复核；Mod 合并只有覆盖/追加、无删除语法；未来现实语言包需另批做完整数据并绑定文化；D213 收口。

## D214 语言学系统自动化/可模组化内部引擎（2026-12-27，核心验证通过／未验收）

- **目标**：按用户手写第①项与宪章原则 5/6，把分散在内容加载、语言查找与各命名门面的语言选择收束为统一的内部引擎，并让 Mod 语言目录能按模块增量合并。
- **A. 模块化合并**：新增 `LanguageMergeUtility.MergeInto(target, overlay)`。同 `languageId` 的后续目录（Mods）不再整包 `Set` 覆盖：`lexicon` 按 `conceptId`、`nameFormats` 按 `formatId`、`titleForms` 按 `titleId`、`placeSuffixes`/`terrainWords` 按 `semantic` 覆盖（保持原位置）或追加；`sampleWords` 与男/女/姓/城名池去重追加；空标量不覆盖，`titlePattern` 仅非空覆盖。`ContentDefinitionIndex.LoadLanguage` 在 `target.TryGet(def.languageId, out existing)` 时调用合并，再 `Set` 仅用于新语言。无删除语法。
- **B. 语言引擎**：新增 `Simulation.Generation/LanguageEngine.cs`（+`.meta`）与 `LanguageProfile`：`Initialize(IEnumerable<LanguageDef>)` 重置并编译全部语言；`Compile` 校验格式（`NameGrammar.ValidateFormat`）、重复 formatId、词库重复/空 conceptId、头衔词形重复/titleId、是否有有效格式；`IsUsable` 只取决于至少一个合法格式；默认语言取「可用语言中 languageId 字典序最小」，无可用则取最小 id 占位。暴露 `ResolveLanguageOrFallback`、`ResolveLanguageForCulture(cultureId, lookup, out usedFallback)`（文化查询由调用方注入，不引 CultureData）、`Generate`、`TryGeneratePerson`、`GenerateSettlement`、`GenerateGoods`（失败且默认可名时用默认语言重试一次）、`ComposeTitle`、`IsUsable`、`GetProfile`。生成仍委托既有 `NameGrammar`/`PersonNaming`/`GoodsNaming`/`TitleNaming`，不改变确定性种子链。
- **C. 内容与消费者接线**：`ContentRegistry.Initialize` 在 `SemanticConceptCatalog`/`NameFormatArchetypeCatalog` 与旧原型告警之后调用 `LanguageEngine.Initialize(Languages.Values)`，逐条 `Debug.LogWarning` 问题，`Reset` 时 `LanguageEngine.Reset()`；`CharacterManager` 普通 `GenerateName` 与家庭重载保留旧精确 `TryGet` 行，在文化语言缺失时走 `LanguageEngine.TryResolveOrFallback`；`RealmTitleEvolution.ResolveLanguage` 精确查找失败后走引擎回退；`GameWorld.Generation.ResolveInitialNamingLanguage` 优先 `LanguageEngine.DefaultLanguage`，引擎未初始化保留旧扫描兜底。`DynamicGoodsRegistry` 旧可选 `GoodsNaming` 调用不变。
- **D. 边界与未做**：未新增内置现实语言包；`ConvertCandidatesToForagerCamps` 旧中文「采集营地」拼接未动（列入后续兵种/命名清理候选）；`DynamicGoodsRegistry` 尚未统一经引擎；Mod 合并无删除语法；未做 D215 兵种系统、D216 TRPG 掷点；真实 Unity/PlayMode/整世界存档/WebGL/独立复核仍属 D213。
- **E. 验证器与测试**：新增 `verifier/v43/LanguageEngineCoreCheck`（Debug/Release `LANGUAGE_ENGINE_CORE_CHECK_OK assertions=69 wiring=18`）：真实 Laethis 84 词位/4 格式/15 头衔/5 后缀零问题；画像/默认语言/精确与回退解析/文化绑定；聚落/人物/物产/头衔/通用域确定性生成；损坏语言诊断（无有效格式、词库与头衔重复）与四类生成回退；Mod 覆盖/追加逐项计数与合并后生成；接线与无文明硬编码断言；EditMode 新用例源码断言。`NamingGrammarTests` 增 `LanguageEngine_CompilesProfilesAndResolvesFallbacks`、`LanguageMerge_ModOverlayKeepsBaseAndUpsertsById`，TearDown 清理引擎；新增两个脚本 `.meta`。v33–v42 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1573`。轨迹见 `verifier/runs/v43-runs.log`、`verifier/v43/ACCEPTANCE.md`。
- **F. 后续同步**：用户手写第②③项（兵种系统改进、文化/规划/事件 TRPG 掷点与人物属性/技能区间概率）写入 `docs/plan-v3/P12_LANGUAGE_UNIT_TRPG_ROADMAP.md` 与 `SYSTEM_MASTER_PLAN`，尚未实施；下一批先读码确认 D215 范围，再落 D216 掷点核心。

## D216 规划大系统 TRPG 检定/拼点核心（2026-12-27，核心验证通过／未验收）

- **目标与用户澄清**：按手写第③项，优先完成 TRPG 拼点核心；主要是**角色之间的拼点**，服务整个规划大系统（科研、研究、学习、计谋等），支持单项检定与多局/多人拼点；人物属性与技能提供点数抽取区间与区间概率。文化演化与事件队列后续复用同一引擎；D215 顺延。
- **A. 纯核心（`Simulation.Planning`，无场景依赖）**：
  - `TabletopDice.cs`：`TabletopDiceExpression` 解析 `NdM±K`（`d20` 等价 `1d20`，1–100 枚、2–1000 面），`BuildDistribution` 逐点精确卷积；`TabletopDistribution` 提供 `ProbabilityOf/Between/Below`。
  - `TabletopCheckRules.cs`：可配置通用规则（默认 1d20；属性 50 基准每 10 点 ±1；技能 0–100 每 10 点 +1；总修正夹取 [-10,10]；差值 ≥10 大成功，-5..-1 部分成功；默认拼点先胜 2 局）。
  - `TabletopCheck.cs`：`TabletopCheckProfile` 保留属性/技能/情境修正分解与点数范围/均值；`TabletopCheckEngine` 输出 `critical_success/success/partial_success/failure` 四段可达区间与精确概率；`isSuccess` 仅成功与大成功；`PlanCheckSkills` 集中已知技能 id。
  - `TabletopContest.cs`：2 人到多方单轮与先胜 N 局系列赛；平局整轮重掷；精确计算每方严格胜率、平局率、归一胜率与系列赛胜率；状态 DP 使用 radix=winsNeeded+1 避免终局编码碰撞；`Resolve` 记录每轮掷骰、平局、已决局与胜者。
  - `CharacterCheckProfiles.cs`：七维取 `CharacterData.GetEffectiveStats`（含特质/心疾），技能取 `skills[skillId]`；另支持 `Overall/Rule/Command` 合成能力与纯数值画像。
- **B. 统一入口与计划存档**：`PlanCheckSystem`（`+ .meta`，`GameWorld.PlanChecks` 懒加载）以 `(world.randomSeed, world.currentDay, stable FNV-1a checkId, checkIndex)` 派生 RNG，提供单项检定/角色拼点/概率查询与 `LastSingleCheck/LastContest`。`Plan`/`PlanSaveData` 增并持久化 `lastCheckId/lastCheckBand/lastCheckTotal/lastCheckTarget/lastCheckSuccessProbability/lastContestWinnerId/lastContestRounds/lastContestWinProbability`；`PlanSystem` Capture/Restore 映射，旧档缺字段取默认值。
- **C. 真实消费者接线**：
  - 科研突破 `ResearchPlanSystem.TryDailyBreakthrough`：去除 `UnityEngine.Random.value`，改 1d1000 单项检定。`targetBucket = clamp(round(CalculateBreakthroughChance*1000), 1, 1000)` 保持旧每日突破概率；难度 `1001 - targetBucket + profile.modifier` 抵消画像修正；研究技能 100 时旧公式 ×1.5；成功后 `RecordSingleCheck(plan, check)`。
  - 学习 `ResearchPlanSystem.Learn`：`Scholarship + study` 单项检定，难度 `7 + 2*(targetLevel-1) + costTier`（`researchCost` 100/500/2000 分四档 0–3）；失败不掌握。
  - 密谋 `IntriguePlanSystem.Execute`：军队戒备仍先判 `guarded`；否则发起人 `Conspiracy + intrigue` 对目标 `Conspiracy + counter_intrigue` 做三局两胜拼点。胜 `intrigue_success` 完成；败 `intrigue_exposed` 失败，发起人 `ModifyNotoriety(15f)`，写编年史；`RecordContest(plan, contest, plotter.characterId)` 记录发起方系列赛胜率。
- **D. 边界与未做**：文化演化/事件队列未接线；默认规则尚未内容 JSON 化；D215 兵种未开始；`IntriguePlanTests` 旧确定论断言改为终局断言（未在 Unity 实跑）；真实 Unity COMPILE_OK/EditMode/PlayMode、整世界存档往返、WebGL、独立复核仍属 D213。
- **E. 验证器与测试**：新增 `verifier/v44/TabletopPlanCheck`（Debug/Release `TABLETOP_PLAN_CHECK_OK assertions=100 wiring=9`），覆盖骰式解析/精确分布/四段区间概率/属性技能夹取/对称-不等-三方概率/系列赛 DP/确定性/快照/接线；EditMode 新增 `TabletopPlanCheckTests`，`IntriguePlanTests.Execute_UnguardedTargetCompletes` 改为终局断言；新增六个脚本与测试 `.meta`。v33–v44 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1580`。轨迹见 `verifier/runs/v44-runs.log`、`verifier/v44/ACCEPTANCE.md`。
- **F. 后续**：D215 兵种系统按路线图先做读码缺口表；文化/事件接入时直接调用 `PlanCheckSystem` 并复用确定性种子规则。

## D216b 规划/事件 CK3 风格选项检定层（2026-12-28，核心验证通过／未验收）

- **用户澄清**：密谋/谋划谋略属于规划大系统，不是战争/兵种系统专属；所有事件凡涉及相对方能力鉴定都可能需要统一 TRPG 检定/拼点；但不全是纯拼点，还包含 CK3 式事件选项（条件可见/禁用、AI 权重、选择前预览、成功/失败/部分成功分支）；D215 兵种系统是另一条独立事项。
- **A. 选项核心（`Simulation.Planning/TabletopChoice.cs`）**：`TabletopChoiceResolution`（`Deterministic/SingleCheck/Contest`）、`TabletopChoiceRequirementKind`（`AttributeAtLeast/AttributeBelow/SkillAtLeast/SkillBelow`，`hideWhenFailed` 隐藏，否则禁用并显示 `failureText`）、`TabletopChoiceActorSnapshot`（属性/技能纯数据快照）、`TabletopChoiceBranch`（`outcome/resultCode/resultSummary/effectId/effectAmount`）、`TabletopChoiceOption`（标签/描述/语气/AI 权重、单检属性/技能/难度/情境修正/骰式覆盖、拼点目标属性/技能/修正/先胜局数、结果分支、确定性码）、`TabletopChoicePreview`（双方画像、单检四段区间概率、拼点系列赛概率与 `successProbability`）、`TabletopChoiceEvaluation`（`isVisible/isEnabled/disabledReason/effectiveAiWeight/preview`）、`TabletopChoiceResolutionResult`、`TabletopChoiceEngine`（`BuildPreview/EvaluateOption(s)/ChooseWeighted/Resolve`）。分支缺失规则：大成功/部分成功优先精确分支，其次成功，最后失败；`ChooseWeighted` 只在可见可用项按权重取，全部 0/负权重时均匀退化；禁用/隐藏分别返回 `option_disabled/option_hidden`。
- **B. 统一入口与计划存档**：`PlanCheckSystem` 增 `BuildActorSnapshot(actorId/targetId)`、`EvaluateChoices`、`ResolveChoice(..., optionId, choiceId, checkIndex)`、`ResolveChoiceByAi(..., forcedOptionId)`（强制=玩家点击，不标 `chosenByAi`）、`RecordChoice`，并保留 `LastChoice`；底层单检/拼点仍写 `LastSingleCheck/LastContest` 与既有快照。`Plan/PlanSaveData/PlanSystem` 增并持久化 `lastChoiceId/lastChoiceOptionId/lastChoiceResultCode`，旧档默认值。RNG 仍由 world seed+day+稳定 choice/option id+index 派生，同输入复现。
- **C. 真实消费者**：`IntriguePlanSystem.Execute` 改为构造单个 `plot.resolve`（标签「收网」）选项走 `ResolveChoiceByAi`：单检/拼点由选项统一结算，内部仍为 `Conspiracy+intrigue` vs `Conspiracy+counter_intrigue` 三局两胜；成功 `intrigue_success` 完成，失败 `intrigue_exposed` 失败并 `ModifyNotoriety(15f)`；`RecordChoice` 写计划快照。密谋仍由 `PlanSystem` 的 `PlanType.Intrigue` 调度，归属规划大系统；战争/兵种不参与。
- **D. 边界与未做**：事件队列/文化演化尚未接具体选项表；未造事件库；D215 兵种仍未开始；真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做。
- **E. 验证器与测试**：新增 `verifier/v45/OptionChoiceCoreCheck`（Debug/Release `OPTION_CHOICE_CORE_CHECK_OK assertions=47 wiring=4`），覆盖条件可见/禁用/隐藏、AI 权重、单检/拼点预览、分支回落、确定性码、强制/AI 选择、无可用项/未知项错误、选项快照与接线；v44 同步 `TabletopChoice` 编译与密谋选项接线断言后仍 `TABLETOP_PLAN_CHECK_OK assertions=100 wiring=9`；EditMode `TabletopPlanCheckTests` 增 2 个选项测试；v33–v45 Debug/Release 全过，A2 `files=15 asmdefs=19 guids=1581`；轨迹 `verifier/runs/v45-runs.log`、`verifier/v45/ACCEPTANCE.md`。

## D217/D218 知识分层与事件选项框架（2026-12-28，核心验证通过／未验收）

- **用户要求与资料结论**：事件与事件选项要按游戏设计好好规划；可借鉴《十字军之王3》但**不照搬其缺陷**（刷屏、无意义假选择、强制中断、隐藏信息 AI 作弊、目标错配、一次性事件污染池子、硬编码文化）；“地图知识”过于笼统，人物除正式关系/纽带外还应有“认识的人”（类比《鬼谷八荒》人脉），政权人物知识是政权所有且只与特定头衔/官职挂接；事件和选项需复用统一 TRPG/选项层，而兵种 D215 是另一条独立事项。
- **A. 知识四层（D217）**：
  - 正式关系/纽带：既有 `CharacterRelation`/`CharacterBond` 不改语义，继续负责好感/信任/恐惧/吸引力与绑定效果，不是“认识”的替代。
  - 个人认识：新增 `State/CharacterAcquaintance.cs`（`otherCharacterId/firstMetDay/lastMetDay/meetCount/source`）与 `CharacterData.acquaintances`；`EnsureAcquaintance/KnowsCharacter`；`CharacterAcquaintanceSystem.Meet` 双向写入、拒自己/死者、`MeetCourt` 仅君主个人认识配偶/在任官职/行政区划持有者；关系写入自动补认识；`CharacterLocationService.GetAcquaintedAtSettlement`、`SettlementPeopleQueryAdapter.GetAcquaintedCharactersAtAnchor`、`WorldReadModel/GameWorld` 同名入口；`CharacterSaveData` 五段并行数组，旧档空段兼容。
  - 政权人物知识：`KnownCharacterInfo.viaTitle`、`CharacterSaveData` 桥接与 `Save/EntitySaveData.KnownCharacterSaveData.viaTitle`；新增 `RealmCharacterKnowledge`（`LinkMonarch/LinkConsort/LinkOffice/LinkAdminDivision/SyncRealm/SyncAll`，来源 `title:monarch/consort/office/admin`）。初始君主/配偶改回头衔挂接；显贵与初始宫廷侍从**不再自动写入**政权人物知识；`OfficeSystem.FillVacancies` 与 `AssignAdminHolders` 写入头衔挂接并让君主个人认识；`SaveSystem` 恢复后 `SyncAll` 补齐，旧档传闻/事件/外交条目保留。
  - 地理地图知识：`MapKnowledge` 改四层位图 `Reach=1/Route=2/Settlement=4/Political=8`；旧 `MarkKnown/IsKnown/KnownCount` 固定 Reach 兼容，新 API 支持分层；`SeedOwnership` 自有地 `Reach|Settlement|Political`、邻地仅 `Reach`；存档 `bitsBase64` 仍存旧 Reach，`RealmKnowledgeSaveData.layers` 存其余层，旧档只恢复 Reach。
- **B. 事件/选项框架（D218）**：
  - `Simulation.Events/EventDefinition.cs`：`EventScopeType/EventTargetPolicy/EventConditionSubject/EventConditionKind/EventEffectKind/EventEffectSubject`、条件/效果/选项定义（选项可直接 `ToChoiceOption()` 映射 `TabletopChoiceOption`）、`EventDefinition.Validate/FindOption`。
  - `EventDirector.cs`：纯规则状态机，条件评估（特质/属性/技能/压力/恶名/威望/金/官职/君主/存活/认识目标/国库/目标存在且可 `negate`）、权重、冷却/一次标记、待决队列（上限 12/政权 3，高优先级替换最低，重复去重）、过期只移出待决不自动结算、选项评估委托 `TabletopChoiceEngine`、按 `resultCode`/`*` 收集效果、历史 64 条、Capture/Restore。
  - `EventCatalog.cs`：加载 Base 与 Mods `Events/Events.json`，Mod 按 id 覆盖，坏定义只告警跳过；`ContentRegistry` 初始化/重置。
  - `StreamingAssets/Base/Events/Events.json`：4 个种子事件（`court.petition` 4 选项含单检/拼点/门槛禁用/确定性；`realm.treasury_crisis` 3 选项含国库/稳定；`court.scholar_offer` 3 选项且目标学识≥35；`court.rumor` 3 选项且目标为君主认识的人、压力≥35）。
  - 世界接线：`GameWorld.ChoiceEvents` 每日调度 `choice_events.daily`（priority 31），每政权至少间隔 30 日，确定性 RNG 盐 `realmId*31+811` 按权重抽事件；`PickChoiceEventTarget` 按目标策略选取；玩家/AI 均走 `PlanCheckSystem.ResolveChoice/ResolveChoiceByAi`；通用效果 `Notoriety/Stress/Prestige/Gold/OpinionActorToTarget/Acquaintance/RealmKnowledge/Chronicle/RealmTreasury/RealmStability`，编年史走 `GetChronicle().Add`。`SaveData.choiceEvents` 持久化待决/冷却/一次标记/历史/下一实例号。
- **C. 文档与测试**：新增设计文档 `docs/plan-v3/D217_KNOWLEDGE_AND_EVENTS_DESIGN.md`（含 CK3 缺陷对照表、知识四层表、事件生命周期、效果白名单、边界）；新增 EditMode `KnowledgeAndEventTests.cs`（认识与正式关系分离、地图知识分层往返、EventDirector 选项与冷却）及 8 个脚本/2 个内容资产 `.meta`。
- **D. 验证与边界**：新增 `verifier/v46/KnowledgeEventCoreCheck`（Debug/Release `KNOWLEDGE_EVENT_CORE_CHECK_OK assertions=79 wiring=9`）；v33–v45 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v46-runs.log`、`verifier/v46/ACCEPTANCE.md`。事件 UI 收件箱面板、完整事件内容库、事件链/前置关系、跨政权外交目标未做；D215 兵种仍独立待办；真实 Unity/EditMode/PlayMode/整世界存档/WebGL/独立复核仍未做。

## D219 事件链、记忆旗标与待决收件箱视图（2026-12-28，核心验证通过／未验收）

- **目标**：用户说“继续事件”；D218 后缺的是事件因果链（结果影响后续）与 UI 收件箱只读视图，且不把事件变成脚本引擎或核心操作唯一入口。
- **A. 记忆旗标**：`EventConditionKind.MemoryFlagPresent=16 / MemoryFlagAbsent=17`，`EventEffectKind.SetMemoryFlag=10`（`detail`=旗标名，`subject` 决定 Actor/Target/Realm 作用域）；`EventActorFacts.memoryFlags` 与 `EventRealmFacts.memoryFlags`；`EventDirector.SetMemoryFlag/HasMemoryFlag/GetMemoryFlags` 键 `realmId|characterId|flag`（`characterId<0` 为政权级），`Clear()` 清空，`EventSystemSaveData.memoryFlags` 入档；旗标不写进 `CharacterData`，只供事件条件读取。
- **B. 延迟后续事件**：`EventDefinition.scheduledOnly`（true 不进每日随机候选池）；`EventEffectKind.ScheduleEvent=11`（`detail`=后续事件 id、`amount`=延迟天数≥0，`Validate` 校验 detail/负延迟）；`ScheduledChoiceEvent` DTO；`EventDirector.Schedule`（同事件+政权+角色去重、`MaxScheduled=64`）、`CollectDueScheduled`、`Reschedule`、`Scheduled/ScheduledCount`；`EventSystemSaveData.scheduled` 入档；`EventCatalog.ValidateReferences` 在 Base+Mods 加载后校验后续事件 id，缺失只告警。
- **C. 世界接线**：`GameWorld.ChoiceEvents` 每日先取出到期安排 `TryEnqueueScheduledChoiceEvent`，用到期日事实重建并 `TryEnqueue`；队列满（全局/单政权）调用 `Reschedule(day+1)` 顺延不静默丢失，条件不满足（目标死亡/旗标缺失）按规则丢弃；随机候选跳过 `scheduledOnly`；`BuildEventActorFacts/BuildEventRealmFacts` 注入记忆旗标；`ApplyChoiceEventEffects` 支持 `SetMemoryFlag` 与 `ScheduleEvent`（后续目标策略为 None 则清目标，否则继承原目标）。
- **D. 收件箱视图**：新增 `ChoiceEventInboxItem`（实例元数据+`List<TabletopChoiceEvaluation>`）；`GameWorld.GetPendingChoiceEventInbox(realmId=-1)`（优先级降序/创建日/实例号稳定排序）、`GetRecentChoiceEventHistory(realmId,max=20)`（倒序过滤）、`GetScheduledChoiceEvents(realmId=-1)`（只读安排）。
- **E. 内容与测试**：`Events.json` 扩至 6 个事件：`court.petition` 亲自听讼成功/全胜写 `petition_settled` 并在 45 日后安排 `court.petition_aftermath`；失败写 `petition_failed` 并在 20 日后安排 `court.petition_rupture`；两条后续均 `scheduledOnly=true`、`oncePerRealm=true`；成功余波含嘉许/复核/不过问三选项，失败余波含重审单检/压制/归咎三选项。`KnowledgeAndEventTests` 增 `EventMemoryAndScheduledChain_AreScopedAndPersisted`；设计文档 `docs/plan-v3/D219_EVENT_CHAINS_AND_INBOX.md`。
- **F. 验证与边界**：新增 `verifier/v47/EventChainInboxCheck`（Debug/Release `EVENT_CHAIN_INBOX_CHECK_OK assertions=104 wiring=11`）；v33–v46 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v47-runs.log`、`verifier/v47/ACCEPTANCE.md`。真实 UI 控件绘制、跨政权/外交目标事件、多目标/并行事件链合并、旗标过期清理、Unity 编译/EditMode/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D220 跨政权/外交事件目标与目标政权事实（2026-12-28，核心验证通过／未验收）

- **目标**：继续事件系统，补 D218/D219 之前缺的跨政权事件：事件可把他国执政者作为目标，可按目标政权事实判断条件/执行效果，并随待决/延迟安排/存档保留目标政权归属。
- **A. 定义扩展**：`EventTargetPolicy.ForeignRuler=7`（他国执政者）；`EventConditionSubject.TargetRealm=3`（目标政权国库/记忆旗标条件）；`EventEffectSubject.TargetRealm=3`（目标政权国库/稳定/记忆旗标/知识效果）。
- **B. 运行态**：`EventConditionEvaluator` 增可选 `targetRealm` 参数，`RealmTreasuryAtLeast` 与 `MemoryFlagPresent/Absent` 按 `TargetRealm` 选择目标政权事实；`EvaluateWeight/TryEnqueue` 增可选 `targetRealm`；`PendingChoiceEvent.targetRealmId`、`ScheduledChoiceEvent.targetRealmId`、`EventResolutionOutcome.targetRealmId` 入队推导/结算透传/延迟安排与顺延保留/捕获恢复往返；`Schedule` 增可选 `targetRealmId`。
- **C. 世界接线**：`PickChoiceEventTarget` 增 `ForeignRuler`（非本国、君主存活的他国政权 id 排序后按当日确定性 RNG 选取；无他国则权重 0）；`ResolveTargetRealm` 为目标人物解析其政权；构建目标人物事实与目标政权事实（记忆旗标按目标政权注入）；候选循环传 `targetRealmFacts`；到期延迟事件按 `targetRealmId` 重建目标政权事实；`ApplyChoiceEventEffects` 按 `EventEffectSubject.TargetRealm` 选择目标政权：`RealmTreasury/RealmStability` 作用目标政权，`SetMemoryFlag` 写目标政权级旗标，`RealmKnowledge` 将发起者记入目标政权（viaTitle 空），`ScheduleEvent` 透传目标政权 id。
- **D. 内容**：新增 `diplomacy.envoy_visit`（外邦使者来访，targetPolicy=7；条件 IsRuler/TargetExists/本国国库≥80；选项：盛情款待社会环境单检、以礼相赠（目标政权国库+20/本国国库-25/跨政权知识）、谈判条件（社会拼点，成功本国国库+25/跨政权知识）、拒见来使）；`Events.json` 共 7 个事件。
- **E. 文档/测试/验证**：设计文档 `docs/plan-v3/D220_FOREIGN_REALM_EVENTS.md`；`KnowledgeAndEventTests` 增 `ForeignRealmTargets_UseTargetRealmFacts`；新增 `verifier/v48/ForeignRealmEventCheck`（Debug/Release `FOREIGN_REALM_EVENT_CHECK_OK assertions=123 wiring=13`）；v33–v47 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v48-runs.log`、`verifier/v48/ACCEPTANCE.md`。未做外交关系/邻接筛选、多目标同时结算、多国组织事件、UI 控件绘制；真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D221 外交关系联动、邻国/敌国目标与邻接缓存（2026-12-28，核心验证通过／未验收）

- **目标**：继续事件系统，把 D220 未做的外交关系/邻接连到既有 `DiplomacyManager` 与地块邻接，避免事件系统与外交系统两张皮。
- **A. 目标与邻接**：`EventTargetPolicy.NeighborRuler=8`（地块四邻接政权君主）、`HostileRuler=9`（交战政权君主）；`PickForeignRuler` 合流排序/存活/非自身过滤与当日 RNG。`GameWorld.ChoiceEvents` 每日 `EnsureChoiceEventNeighbors(day)` 扫描全图陆地地块右/下邻双向写邻接表并缓存，`ResetChoiceEventRuntime` 清空。
- **B. 关系事实与条件/效果**：`EventRealmFacts` 增 `relationToActor/hasDiplomaticRelations/isAtWar/isNeighbor`；`BuildEventRealmFacts(realm, actorRealm=null)` 在目标政权视角读取 `DiplomacyManager.GetRelation/AreAtWar` 与邻接缓存；`EventConditionKind.TargetRealmRelationAtLeast=18/Below=19/AtWar=20/HasDiplomacy=21/IsNeighbor=22`；`EventEffectKind.DiplomacyRelation=12/DiplomacyTrust=13` 调 `ModifyRelation/ModifyTrust`（仅不同 `targetRealmId` 且管理器存在）。
- **C. 内容**：`diplomacy.envoy_visit` 各选项补外交关系/信任变化；新增 `diplomacy.border_incident`（邻国目标，邻接+关系<25，四选项含联合巡查单检/抗议/退让/当廷对质拼点），`Events.json` 共 8 事件。
- **D. 文档/测试/验证**：设计文档 `docs/plan-v3/D221_DIPLOMATIC_EVENT_LINKAGE.md`；`KnowledgeAndEventTests` 增 `TargetRealmDiplomaticFacts_DriveRelationAndWarConditions`；新增 `verifier/v49/DiplomaticRealmEventCheck`（Debug/Release `DIPLOMATIC_REALM_EVENT_CHECK_OK assertions=138 wiring=17`）；v48 接线断言同步新 `BuildEventRealmFacts(targetRealm, realm)` 后仍 `FOREIGN_REALM_EVENT_CHECK_OK assertions=123 wiring=13`；v33–v49 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v49-runs.log`、`verifier/v49/ACCEPTANCE.md`。多目标同时结算、多国组织事件、UI 控件绘制、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D222 事件多目标参与者与 AllTargets 逐目标结算（2026-12-28，核心验证通过／未验收）

- **目标**：继续事件系统，完成 D220/D221 列为未做的「多目标同时结算」：事件可一次选取多名目标，效果可对全部目标逐一执行。
- **A. 定义与选取**：`EventDefinition.maxTargets`（默认 1，允许 0..8，0 兼容旧内容单目标；`Validate` 拒绝负/>8）；世界层 `CollectChoiceEventTargets` 枚举合法候选（排序、按人物 id 去重，他国/邻国/敌国共用 `CollectForeignRulers`），`PickChoiceEventTargets` 用当日确定性 RNG 做无放回 Fisher-Yates 抽样取前 N；单目标 `PickChoiceEventTarget` 与 `PickForeignRuler` 保留兼容。
- **B. 运行态**：`PendingChoiceEvent/EventResolutionOutcome/ChoiceEventInboxItem` 增 `targetCharacterIds/targetRealmIds`（首项镜像主目标）；`EventDirector.TryEnqueueMulti` 截断、去重、跳过死亡、目标政权 id 取对应下标事实/回退人物政权，条件/权重仍读主目标；`TryEnqueue` 原签名包装；`Capture/Restore` 经 `ClonePending` 保留清单。
- **C. 效果**：`EventEffectSubject.AllTargets=4`；世界层 `ApplyChoiceEventEffects` 人物类效果遍历去重目标人物、政权类效果遍历去重目标政权，`Chronicle/ScheduleEvent` 只执行一次；旧主体行为不变。
- **D. 内容**：新增 `diplomacy.regional_consultation`（`NeighborRuler`、`maxTargets=3`；共同立约单检、逐一遣使、以利相诱；效果用 `AllTargets` 改多国关系/信任），`Events.json` 共 9 事件。
- **E. 文档/测试/验证**：设计文档 `docs/plan-v3/D222_MULTI_TARGET_EVENTS.md`；`KnowledgeAndEventTests` 增 `MultiTargetEvent_ClampsDeduplicatesAndPersistsTargets`；新增 `verifier/v50/MultiTargetEventCheck`（Debug/Release `MULTI_TARGET_EVENT_CHECK_OK assertions=157 wiring=20`）；v46–v49 仍过；v33–v50 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v50-runs.log`、`verifier/v50/ACCEPTANCE.md`。多目标条件/多人分别检定、多目标延迟链、多国组织事件、UI 控件绘制、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D223 多目标条件与多目标延迟链（2026-12-28，核心验证通过／未验收）

- **目标**：补齐 D222 多目标事件的两个缺口：目标数量门槛条件，以及多目标事件触发延迟后续时的目标清单退化。
- **A. 目标数量条件**：`EventConditionKind.TargetCountAtLeast=23`；`EventConditionEvaluator.EvaluateAll/Evaluate/EvaluateRaw` 与 `EventDirector.EvaluateWeight` 增末尾可选 `IList<EventActorFacts> allTargets=null`，有清单按清单数、无清单按主目标存活 0/1 计；`TryEnqueueMulti` 与世界层候选评估传实际选中目标清单。
- **B. 多目标延迟链**：`ScheduledChoiceEvent` 增 `targetCharacterIds/targetRealmIds`；`Schedule` 原签名包装 `ScheduleMulti`（按人物 id 去重、最多 8 个、目标政权同下标、首项镜像主字段）；`Reschedule` 与 `Capture/Restore` 经 `CloneScheduled` 保留清单；世界层 `ScheduleEvent` 向后续事件传播全部目标（后续目标策略 None 清空），`TryEnqueueScheduledChoiceEvent` 按清单逐目标重建事实后 `TryEnqueueMulti`。
- **C. 内容**：`diplomacy.regional_consultation` 条件增 `{ kind: 23, threshold: 2 }`（至少两名邻国）。
- **D. 文档/测试/验证**：设计文档 `docs/plan-v3/D223_MULTI_TARGET_CHAINS.md`；`KnowledgeAndEventTests` 增 `TargetCountCondition_AndMultiTargetSchedule_PersistRoundTrip`；新增 `verifier/v51/MultiTargetChainCheck`（Debug/Release `MULTI_TARGET_CHAIN_CHECK_OK assertions=182 wiring=23`）；v46–v50 仍通过；v33–v51 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v51-runs.log`、`verifier/v51/ACCEPTANCE.md`。每目标分别检定、多国组织、旗标过期、UI 控件、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D224 限时记忆旗标与过期清理（2026-12-28，核心验证通过／未验收）

- **目标**：补齐 D219 记忆旗标缺少生命周期与过期清理的缺口，让事件条件能表达「近期发生过」并自动失效。
- **A. 运行态**：`EventDirector._memoryFlags` 改 `Dictionary<string,int>`（0 永久、>0 到期日）；`SetMemoryFlag(..., expiresDay=0)` 旧 3 参永久兼容、重复写入覆盖到期日并返回 false；`HasMemoryFlag/GetMemoryFlags` 增可选 `currentDay` 按日过滤；新增 `GetMemoryFlagExpiry` 与 `ExpireMemoryFlags(day)`（只清 `day > expiresDay` 的限时旗标）。
- **B. 接线与存档**：`TickChoiceEvents` 每日 `ExpireMemoryFlags(absoluteDay)`；`SetMemoryFlag` 效果 `amount>0` 视为持续天数，计算 `expiresDay = absoluteDay + round(amount)`；`EventSystemSaveData` 保留 `memoryFlags` 全键列表并新增 `memoryFlagExpiries`（key/expiresDay），旧档缺记录按永久恢复。
- **C. 内容**：`diplomacy.border_incident` 条件增 `MemoryFlagAbsent(Realm, border_incident_settled)`，`joint_patrol` 成功写 `SetMemoryFlag(Realm, border_incident_settled, 420)`，限时抑制长于 300 日冷却 120 日。
- **D. 文档/测试/验证**：设计文档 `docs/plan-v3/D224_TIMED_MEMORY_FLAGS.md`；`KnowledgeAndEventTests` 增 `TimedMemoryFlag_ExpiresAndPersistsWithExpiry`；新增 `verifier/v52/TimedFlagEventCheck`（Debug/Release `TIMED_FLAG_EVENT_CHECK_OK assertions=210 wiring=26`）；v46–v51 仍通过；v33–v52 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v52-runs.log`、`verifier/v52/ACCEPTANCE.md`。每目标分别检定、多国组织事件、旗标手动移除 API、UI 控件、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D225 选项逐目标独立检定（2026-12-28，核心验证通过／未验收）

- **目标**：补齐多目标事件中「一次选项只有一个总结果」的缺口：逐目标选项让每名目标各自掷点、各自进入成功/失败/部分成功分支。
- **A. 定义与导演层**：`EventOptionDefinition.perTargetResolution`（默认 false，`Validate` 要求必须有目标策略）；新增 `EventTargetResolutionOutcome`（目标人物/政权、resultCode、outcome、effects）；`EventResolutionOutcome` 增 `perTargetResolution/targetOutcomes`；`EventDirector.ResolvePerTarget(instanceId, choices, day)` 校验目标数量一致、全部已结算、同一逐目标选项（错误码 `target_choice_count_mismatch/choice_not_resolved/option_not_found/option_not_per_target/option_mismatch` 等，失败不移出待决队列），成功时顶层镜像首目标、顶层 `effects` 仅收首目标结果匹配的全局效果（`Chronicle/ScheduleEvent/Actor/Realm`），每目标 `effects` 收各自结果匹配的目标类效果（`Target/TargetRealm/AllTargets`），`MatchesResultCode` 支持空/`*`/相等；旧 `Resolve` 路径不变。
- **B. 世界层**：玩家路径对逐目标选项按 `"event."+instanceId+".t"+t` 逐目标调用 `ResolveChoice` 生成独立确定性检定后 `FinalizePerTargetChoiceEvent`；AI 选中逐目标选项后递归复用玩家逐目标路径；`ApplyPerTargetChoiceEventEffects` 先按主目标执行一次顶层全局效果，再逐目标执行目标效果（`AllTargets` 按 `IsRealmScopedChoiceEffect` 映射为 `TargetRealm/Target`），沿用 `appliedCharacters/appliedRealms` 去重。
- **C. 内容**：`diplomacy.regional_consultation` 的 `draft_pact` 增 `"perTargetResolution": true`，每邻国独立检定、独立分支。
- **D. 文档/测试/验证**：设计文档 `docs/plan-v3/D225_PER_TARGET_RESOLUTION.md`；`KnowledgeAndEventTests` 增 `PerTargetResolution_AllocatesGlobalAndTargetEffectsByResult`；新增 `verifier/v53/PerTargetEventCheck`（Debug/Release `PER_TARGET_EVENT_CHECK_OK assertions=232 wiring=29`）；v46–v52 仍通过；v33–v53 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v53-runs.log`、`verifier/v53/ACCEPTANCE.md`。选项预览仍只按主目标一组概率、顶层全局效果取决于首目标结果、多国组织事件、UI 控件、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D226 逐目标选项预览（2026-12-28，核心验证通过／未验收）

- **目标**：D225 逐目标独立检定已能分别掷点，但选择前评估仍只给主目标一组概率；本批为逐目标选项补每目标可用性/禁用原因/AI 权重/概率预览，供 UI 展示与后续逐目标 AI 选项目标复用。
- **A. 选项层与规划系统**：新增 `TabletopChoiceTargetEvaluation`（targetCharacterId/targetRealmId/isVisible/isEnabled/disabledReason/effectiveAiWeight/preview）；`TabletopChoiceEvaluation` 增 `perTargetResolution` 与 `targetPreviews`（默认 false/空，仅增量）；`PlanCheckSystem.EvaluateChoiceForTargets(actorId, targetIds, targetRealmIds, options, optionId)` 逐目标复用 `EvaluateChoices` 复制同一选项评估，目标政权同下标配对，空列表返回空，未知选项标 `option_not_found`。
- **B. 世界层**：`GameWorld.EvaluatePendingChoiceEventOptions` 仍先按主目标评估（兼容旧 UI/AI），对 `perTargetResolution=true` 的选项按 `optionId` 对齐写入 `perTargetResolution` 并调用 `EvaluateChoiceForTargets` 填 `targetPreviews`（目标清单取待决实例 `targetCharacterIds/targetRealmIds`，空回退主目标）；`GetPendingChoiceEventInbox` 的 `ChoiceEventInboxItem.options` 自动携带逐目标预览。
- **C. 文档/测试/验证**：设计文档 `docs/plan-v3/D226_PER_TARGET_PREVIEW.md`；`KnowledgeAndEventTests` 增 `PerTargetPreview_EvaluatesEachTargetIndependently`；新增 `verifier/v54/PerTargetPreviewCheck`（Debug/Release `PER_TARGET_PREVIEW_CHECK_OK assertions=57 wiring=8`）；v45 仍 `47/4`；v33–v54 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v54-runs.log`、`verifier/v54/ACCEPTANCE.md`。逐目标 AI 选择仍按主目标预览选选项；逐目标 UI 控件、多国组织事件、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D227 盟友目标策略与同盟事件（2026-12-28，核心验证通过／未验收）

- **目标**：把既有外交 `Alliance` 接入事件目标选择与条件系统，让盟友能成为事件对象并能按「是否同盟」触发事件。
- **A. 定义与条件**：新增 `EventTargetPolicy.AllyRuler=10`、`EventConditionKind.TargetRealmAllied=24`、`EventRealmFacts.isAlliedWithActor`；`EventConditionEvaluator` 读取 TargetRealm 事实，缺失不成立，支持 `negate`。
- **B. 世界层**：`BuildEventRealmFacts` 调 `DiplomacyManager.GetAlliancesOfRealm(actorRealm.realmId)`，对 `isActive && !IsExpired(CurrentDay)` 的同盟判断对方政权并置 `isAlliedWithActor`；`CollectChoiceEventTargets` 新增 `AllyRuler` 分支枚举有效同盟对方政权、去重后交 `CollectForeignRulers` 确定性解析执政者。
- **C. 内容**：`Events.json` 新增 `diplomacy.alliance_council`（共 10 事件）：`targetPolicy=AllyRuler`、`maxTargets=3`、条件 `TargetRealmAllied`/`TargetRealmRelationAtLeast`/`IsRuler`/`TargetExists`，选项 `renew_oath`（社交单检）、`exchange_gifts`（国库换关系/信任）、`decline_council`，多目标效果用 `AllTargets`。
- **D. 文档/测试/验证**：设计文档 `docs/plan-v3/D227_ALLIANCE_EVENTS.md`；`KnowledgeAndEventTests` 增 `AllyCondition_RequiresAlliedRealmAndTargetPolicyIsAllyRuler`；新增 `verifier/v55/AlliedRealmEventCheck`（Debug/Release `ALLIED_REALM_EVENT_CHECK_OK assertions=244 wiring=32`）；v46–v54 仍通过；v33–v55 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v55-runs.log`、`verifier/v55/ACCEPTANCE.md`。独立多国组织/议会成员模型、事件 UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D228 事件外交动作效果：建立使馆与缔结同盟（2026-12-28，核心验证通过／未验收）

- **目标**：补 D217 未做中「事件触发的深度联动」的低风险外交动作：事件效果能通过既有 `DiplomacyManager` 建立外交关系或缔结同盟，而不是只改数值。
- **A. 效果与执行**：新增 `EventEffectKind.DiplomacyEmbassy=14`（调 `DiplomacyManager.EstablishEmbassy`）与 `EventEffectKind.DiplomacyAlliance=15`（调 `DiplomacyManager.ProposeAlliance(..., AllianceType.DefensiveAlliance)`）；两者加入 `IsRealmScopedChoiceEffect`，按 `TargetRealm` 归属；`ApplySingleChoiceEventEffect` 仅在外交管理器存在且双方政权 id 合法不同时调用。
- **B. 内容**：`Events.json` 新增 `diplomacy.embassy_mission`（遣使通好：未建交且非战争，互设使馆/设馆赠礼/婉言送客）与 `diplomacy.pact_negotiation`（同盟谈判：已建交、非战争、关系≥30，缔结防御同盟/以礼固交/暂且观望），共 12 事件；不写皇帝/可汗等专名。
- **C. 文档/测试/验证**：设计文档 `docs/plan-v3/D228_DIPLOMATIC_ACTION_EFFECTS.md`；`KnowledgeAndEventTests` 增 `DiplomaticActionEffects_ValidateOnDiplomacyEvent`；新增 `verifier/v56/DiplomaticActionEventCheck`（Debug/Release `DIPLOMATIC_ACTION_EVENT_CHECK_OK assertions=252 wiring=34`）；v46–v55 仍通过；v33–v56 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v56-runs.log`、`verifier/v56/ACCEPTANCE.md`。`DiplomacyAlliance` 固定防御同盟、未按参数选类型、未校验可见性关系门槛；宣战/计划联动、独立多国组织模型、事件 UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D229 同盟类型参数化与解除同盟效果（2026-12-30，核心验证通过／未验收）

- **目标**：D228 的同盟效果固定防御同盟且无解除能力；本批让 `detail` 参数选择同盟类型、新增解除同盟效果，并补阵营峰会/同盟生隙事件。
- **A. 效果**：`DiplomacyAlliance(15)` 的 `detail` 支持 `non_aggression/defensive/offensive/total/faction`（大小写/连字符兼容，空/未知回落 defensive）；新增 `DiplomacyBreakAlliance=16`，`detail="all"` 依次解除五类同盟；两者纳入 `IsRealmScopedChoiceEffect`。
- **B. 世界层**：新增私有 `ResolveAllianceEventType`；`ApplySingleChoiceEventEffect` 按解析类型调用 `ProposeAlliance`/`BreakAlliance`，仍限定外交管理器存在且双方政权 id 合法不同。
- **C. 内容**：`diplomacy.pact_negotiation.sign_pact` 显式 `detail:"defensive"`；新增 `diplomacy.faction_summit`（`AllyRuler`、关系≥80、`kind:15 detail:"faction"`）与 `diplomacy.alliance_crisis`（`AllyRuler`、同盟且关系<50、`kind:16 detail:"all"`），共 14 事件。
- **D. 文档/测试/验证**：设计文档 `docs/plan-v3/D229_ALLIANCE_TYPE_ACTIONS.md`；`KnowledgeAndEventTests` 增 `DiplomaticBreakAllianceEffect_ValidatesAndUsesDetailType`；新增 `verifier/v57/AllianceTypeActionEventCheck`（Debug/Release `ALLIANCE_TYPE_ACTION_EVENT_CHECK_OK assertions=259 wiring=36`）；v46–v56 仍通过；v33–v57 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v57-runs.log`、`verifier/v57/ACCEPTANCE.md`。选项可见性未预检运行时同盟门槛、`dissolve_alliance` 解除全部类型；宣战/计划联动、多国组织/议会、事件 UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D230 外交动作选项的运行时门槛预检（2026-12-30，核心验证通过／未验收）

- **目标**：D228–D229 的外交动作选项只检查角色条件，目标不满足使馆/同盟前置时选择会静默失败；本批在选项评估阶段复用 `DiplomacyManager` 真实规则禁用不可执行选项并给出原因码。
- **A. 共用规则**：新增 `AllianceTypeKeys`（`ToKey/TryParse/ParseOrDefault`，五种类型键，`All="all"` 仅解除专用）；`DiplomacyManager.GetAllianceRelationRequirement` 公开并要求 `ProposeAlliance` 共用；`EventRealmFacts.activeAllianceTypes` 由 `BuildEventRealmFacts` 按有效未过期同盟填充；世界层 `ResolveAllianceEventType` 委托 `AllianceTypeKeys`。
- **B. 世界层预检**：`EvaluatePendingChoiceEventOptions` 增 `ApplyDiplomaticActionOptionAvailability`，对含使馆/同盟/解除同盟效果的选项逐目标构造政权事实并调用 `EvaluateDiplomaticActionEffects/EvaluateDiplomaticActionEffect`，原因码 `invalid_target_realm / already_has_diplomacy / at_war / relation_too_low / alliance_exists / no_such_alliance`；非逐目标看主目标，逐目标任一目标不满足即禁用整项并标注 `targetPreviews[t]`；不覆盖既有角色要求原因。
- **C. 文档/测试/验证**：设计文档 `docs/plan-v3/D230_DIPLOMATIC_OPTION_PRECHECK.md`；`KnowledgeAndEventTests` 增 `AllianceTypeKeys_ParseFormatAndRealmFactsDefaults`；新增 `verifier/v58/AlliancePrecheckEventCheck`（Debug/Release `ALLIANCE_PRECHECK_EVENT_CHECK_OK assertions=265 wiring=39`）；v46–v57 仍通过；v33–v58 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v58-runs.log`、`verifier/v58/ACCEPTANCE.md`。未按 resultCode 区分成功分支外交效果；非逐目标多目标只查主目标；宣战/计划联动、多国组织/议会、事件 UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D231 宣战事件效果、停战条件与边境最后通牒（2026-12-30，核心验证通过／未验收）

- **目标**：补 D217 未做中的宣战深度联动：事件效果能通过既有 `DiplomacyManager.DeclareWar` 正式宣战，同时补停战期事实/条件与选项预检。
- **A. 定义与条件**：新增 `EventEffectKind.DiplomacyWar=17`（detail 为宣战理由，空则 `event:<id>`）与 `EventConditionKind.TargetRealmHasTruce=25`、`EventRealmFacts.isTruceActive`；`BuildEventRealmFacts` 按 `truceUntilDay >= 0 && CurrentDay < truceUntilDay` 填充；条件读取目标政权事实、缺失不成立、支持 negate。
- **B. 世界层**：`DiplomacyWar` 纳入 `IsRealmScopedChoiceEffect`；`ApplySingleChoiceEventEffect` 调 `DeclareWar(outcome.realmId, targetRealmId, reason)`，限定外交管理器存在且双方政权合法不同；D230 预检新增 `already_at_war` / `truce_active` 原因码并纳入外交动作识别。
- **C. 内容**：新增 `diplomacy.border_ultimatum`（`NeighborRuler`、关系<20、非战争、无停战；`issue_ultimatum` 军事单检成功触发宣战、`hold_back`），共 15 事件。
- **D. 文档/测试/验证**：设计文档 `docs/plan-v3/D231_WAR_ULTIMATUM.md`；`KnowledgeAndEventTests` 增 `DiplomacyWarEffect_AndTruceConditionValidate`；新增 `verifier/v59/WarUltimatumEventCheck`（Debug/Release `WAR_ULTIMATUM_EVENT_CHECK_OK assertions=278 wiring=41`）；v46–v58 仍通过；v33–v59 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v59-runs.log`、`verifier/v59/ACCEPTANCE.md`。未走战争正当性/战争目标流程、未联动计划系统与军队动员；独立多国组织/议会、事件 UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D232 多国组织模型与组织议事事件（2026-12-30，核心验证通过／未验收）

- **目标**：补上长期未做的独立多国组织/议会成员模型，并在事件系统中提供组织成员事实/目标/条件与示例事件。
- **A. 模型与管理器**：State 层新增 `DiplomaticOrganizationMember`（realmId/joinedDay/roleKey/isActive）与 `DiplomaticOrganization`（id/kindKey/nameKey/founderRealmId/leaderRealmId/foundedDay/isActive/members）；Systems 层新增 `DiplomaticOrganizationManager`（创建、幂等加入、退出、解散、查询、`HasSharedOrganization`、`Capture/Restore/Clear`）；世界层 `GameWorld.Organizations` 初始化；`SaveData.diplomaticOrganizations` 捕获/恢复（旧档 null 清空）。
- **B. 事件接入**：`EventRealmFacts.organizationIds` 由 `BuildEventRealmFacts` 按管理器填充；新增 `EventConditionKind.TargetRealmSharesOrganization=26`（双方共享活跃组织；空集合或缺失不成立，支持 negate）与 `EventTargetPolicy.OrganizationMemberRuler=11`（枚举同组织其它政权执政者）。
- **C. 内容**：新增 `diplomacy.organization_council`（`targetPolicy=11`、条件 `IsRuler/TargetExists/TargetRealmSharesOrganization`；`propose_motion` 社交单检、`listen` 确定性），共 16 事件；无现实专名。
- **D. 文档/测试/验证**：设计文档 `docs/plan-v3/D232_DIPLOMATIC_ORGANIZATION_MODEL.md`；`KnowledgeAndEventTests` 增 `DiplomaticOrganization_MembershipSharedConditionAndRestore`；新增 `verifier/v60/OrganizationEventCheck`（Debug/Release `ORGANIZATION_EVENT_CHECK_OK assertions=319 wiring=43`）；v46–v59 仍通过；v33–v60 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v60-runs.log`、`verifier/v60/ACCEPTANCE.md`。基础玩法/AI 尚未主动创建组织；投票/等级规则、UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D233 组织创设事件效果与共议组建事件（2026-12-31，核心验证通过／未验收）

- **目标**：补齐 D232 组织模型在正常玩法中不可达的问题：事件选项可创立多国组织，并新增共议组建事件与预检。
- **A. 效果与预检**：新增 `EventEffectKind.OrganizationFound=18`，`detail` 为 `"kindKey|nameKey"`（空/无分隔符有兜底）；`ParseOrganizationEffectDetail` 解析；世界层 `ApplySingleChoiceEventEffect` 调 `CreateOrganization` 并 `AddMember(targetRealm)`，纳入 `IsRealmScopedChoiceEffect`；外交动作预检纳入该效果并新增 `organization_exists`，调用链传入行动方组织 id 集合。
- **B. 内容**：新增 `diplomacy.organization_proposal`（`ForeignRuler`、关系≥20、`TargetRealmSharesOrganization` 取反；`found_organization` 社交单检成功触发 `kind:18 detail:"council|共议组织"` + 关系/信任，`not_now`），共 17 事件；成功后与 `diplomacy.organization_council` 成链。
- **C. 文档/测试/验证**：`docs/plan-v3/D233_ORGANIZATION_FOUND_EVENT.md`；`KnowledgeAndEventTests` 增 `OrganizationFoundEffect_ValidatesAndCreatesSharedOrganization`；新增 `verifier/v61/OrganizationFoundEventCheck`（Debug/Release `ORGANIZATION_FOUND_EVENT_CHECK_OK assertions=329 wiring=44`）；v46–v60 仍通过；v33–v61 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v61-runs.log`、`verifier/v61/ACCEPTANCE.md`。AI 独立组织决策、组织退出/解散玩法、议事规则、UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D234 组织退出/解散效果与组织生命周期事件（2026-12-31，核心验证通过／未验收）

- **目标**：补 D233 已知边界中的组织退出/解散玩法入口，让组织生命周期形成「组建→议事→退出/解散」闭环。
- **A. 管理器**：`DiplomaticOrganizationManager.GetSharedOrganizationIds(actor, target)` 返回排序的共同活跃组织 id。
- **B. 效果与预检**：新增 `EventEffectKind.OrganizationLeave=19`（行动方退出共享组织，detail 空=全部，非空按 kindKey 过滤）与 `OrganizationDissolve=20`（行动方解散其领导的共享组织）；纳入 `IsRealmScopedChoiceEffect`；世界层 `FindSharedOrganizations` + `RemoveMember`/`DissolveOrganization`；预检改为实例方法并新增 `no_shared_organization`、`not_organization_leader`。
- **C. 内容**：新增 `diplomacy.organization_withdrawal`（退出组织：`leave_organization/stay_in_organization`）与 `diplomacy.organization_crisis`（组织濒临瓦解：`dissolve_organization/mend_fences`），共 19 事件。
- **D. 文档/测试/验证**：`docs/plan-v3/D234_ORGANIZATION_LIFECYCLE_EVENTS.md`；`KnowledgeAndEventTests` 增 `OrganizationLifecycleEffects_LeaveAndDissolveValidate`；新增 `verifier/v62/OrganizationLifecycleEventCheck`（Debug/Release `ORGANIZATION_LIFECYCLE_EVENT_CHECK_OK assertions=345 wiring=45`）；v46–v61 仍通过；v33–v62 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v62-runs.log`、`verifier/v62/ACCEPTANCE.md`。组织投票/等级/领导权规则、AI 独立撤出/解散决策、组织-同盟/战争联动、UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D235 组织领导权移交与推举领袖事件（2026-12-31，核心验证通过／未验收）

- **目标**：补组织线缺失的领导权规则与玩法入口。
- **A. 管理器**：`DiplomaticOrganizationManager.SetLeaderRealm(organizationId, newLeaderRealmId)`，要求组织活跃且新领导为活跃成员；失败不改动。
- **B. 效果与预检**：新增 `EventEffectKind.OrganizationTransferLeadership=21`（action 方将自身领导的共享组织移交给目标政权；detail 空=全部/非空按 kindKey 过滤）；纳入 `IsRealmScopedChoiceEffect`；世界层仅对行动方领导的共享组织调用 `SetLeaderRealm`；预检共用组织门禁并沿用 `not_organization_leader`。
- **C. 内容**：新增 `diplomacy.organization_leadership`（`nominate_successor/remain_leader`，共 20 事件）。
- **D. 文档/测试/验证**：`docs/plan-v3/D235_ORGANIZATION_LEADERSHIP.md`；`KnowledgeAndEventTests` 增 `OrganizationLeadershipTransfer_RequiresMemberAndValidates`；新增 `verifier/v63/OrganizationLeadershipEventCheck`（Debug/Release `ORGANIZATION_LEADERSHIP_EVENT_CHECK_OK assertions=360 wiring=46`）；v46–v62 仍通过；v33–v63 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v63-runs.log`、`verifier/v63/ACCEPTANCE.md`。组织投票/弹劾/等级席位、AI 独立领导决策、组织-同盟/战争联动、UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D236 组织领导权争夺与组织内领导权之争事件（2026-12-31，核心验证通过／未验收）

- **目标**：补领导权挑战途径，并用 TRPG 拼点层实现组织内领导权角逐。
- **A. 效果与预检**：新增 `EventEffectKind.OrganizationSeizeLeadership=22`（行动方夺取由目标政权领导且与之共享的组织；detail 空=全部/非空按 kindKey 过滤）；纳入 `IsRealmScopedChoiceEffect`；世界层仅对 `GetLeaderRealm == targetRealm` 的匹配共享组织调用 `SetLeaderRealm(id, actorRealm)`；预检新增 `target_not_organization_leader`。
- **B. 内容**：新增 `diplomacy.organization_challenge`（`challenge_leadership` Contest 社交 vs 社交 `winsNeeded=2`，胜 `kind:22` + 关系 -6 + 威望 +2 + 编年史，败关系 -4/威望 -2/压力 +2；`bide_time` 确定性），共 21 事件。
- **C. 文档/测试/验证**：`docs/plan-v3/D236_ORGANIZATION_CHALLENGE.md`；`KnowledgeAndEventTests` 增 `OrganizationSeizeLeadership_ContestEffectValidates`；新增 `verifier/v64/OrganizationChallengeEventCheck`（Debug/Release `ORGANIZATION_CHALLENGE_EVENT_CHECK_OK assertions=370 wiring=47`）；v46–v63 仍通过；v33–v64 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v64-runs.log`、`verifier/v64/ACCEPTANCE.md`。组织投票/表决/竞选/席位等级/弹劾、AI 独立夺权决策、组织-同盟/战争联动、UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D237 组织成员角色与组织内授职事件（2026-12-31，核心验证通过／未验收）

- **目标**：补组织成员 `roleKey` 的管理 API 与玩法入口。
- **A. 管理器**：新增 `SetMemberRole`（活跃组织 + 活跃成员）、`GetMemberRole`、`GetMemberRealmIdsByRole`（按角色去空白、忽略大小写、去重排序；已解散返回空）。
- **B. 效果与预检**：新增 `EventEffectKind.OrganizationAppointRole=23`，detail 格式 `"kindKey|roleKey"`（空 kindKey 不限类型；无 `|` 整串作 roleKey）；`ParseOrganizationRoleDetail` 解析；纳入 `IsRealmScopedChoiceEffect`；世界层仅对行动方领导的匹配共享组织调用 `SetMemberRole`；预检新增 `missing_role_key`、沿用 `not_organization_leader`/`invalid_target_realm`。
- **C. 内容**：新增 `diplomacy.organization_appointment`（`appoint_chair`/`appoint_observer`/`decline_appointment`，共 22 事件）。
- **D. 文档/测试/验证**：`docs/plan-v3/D237_ORGANIZATION_ROLE_EVENT.md`；`KnowledgeAndEventTests` 增 `OrganizationMemberRole_AppointAndValidate`；新增 `verifier/v65/OrganizationRoleEventCheck`（Debug/Release `ORGANIZATION_ROLE_EVENT_CHECK_OK assertions=388 wiring=48`）；v46–v64 仍通过；v33–v65 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v65-runs.log`、`verifier/v65/ACCEPTANCE.md`。角色权限语义/表决/弹劾/席位等级、AI 独立授职、组织-同盟/战争联动、UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D238 组织角色事件条件与与主席议事事件（2026-12-31，核心验证通过／未验收）

- **目标**：把 D237 的成员角色接入事件条件，并与授职事件形成链。
- **A. 事实与条件**：`EventRealmFacts.organizationRoles`（orgId→角色集合）由 `BuildEventRealmFacts` 经 `GetOrganizationsOfRealm` + `GetMemberRole` 填充；新增 `EventConditionKind.TargetRealmHasOrganizationRole=27`（`condition.id` 为角色键，去空白忽略大小写；目标须在双方共有的活跃组织中拥有该角色；缺失/空/非共有不成立，支持 negate）。
- **B. 内容**：新增 `diplomacy.organization_chair_consultation`（条件含 `kind:27 id:"chair"`；`consult_chair` 关系 +3/信任 +2、`bypass_chair` 压力 +1/关系 -2），共 23 事件。
- **C. 文档/测试/验证**：`docs/plan-v3/D238_ORGANIZATION_ROLE_CONDITION.md`；`KnowledgeAndEventTests` 增 `OrganizationRoleCondition_RequiresSharedOrganizationAndRole`；新增 `verifier/v66/OrganizationRoleConditionEventCheck`（Debug/Release `ORGANIZATION_ROLE_CONDITION_EVENT_CHECK_OK assertions=403 wiring=49`）；v46–v65 仍通过；v33–v66 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v66-runs.log`、`verifier/v66/ACCEPTANCE.md`。角色权限语义/投票/弹劾/竞选/席位等级、AI 独立决策、组织-同盟/战争联动、UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D239 组织表决权重、动议核算与权重调整事件（2026-12-31，核心验证通过／未验收）

- **目标**：建立组织表决基础模型（成员权重 + 动议计票）并接入事件效果与预检。
- **A. 模型与管理器**：`DiplomaticOrganizationMember.votingWeight`（默认 1，快照深拷贝保留）；`OrganizationVoteResult`；管理器新增 `SetMemberVotingWeight`（活跃组织活跃成员；拒绝 NaN/Infinity/负值）、`GetMemberVotingWeight`、`GetTotalVotingWeight`、`TallyMotion`（简单多数：`supportWeight>0 && > opposeWeight`；弃权计入总权重不计胜负；平票不通过；重叠票按赞成；已解散/空赞成不通过）。
- **B. 效果与预检**：新增 `EventEffectKind.OrganizationSetVotingWeight=24`，detail `"kindKey|weight"`（不变文化解析）；世界层仅行动方领导时调用 `SetMemberVotingWeight`；预检新增 `invalid_voting_weight`、沿用 `not_organization_leader`/`invalid_target_realm`。
- **C. 内容**：新增 `diplomacy.organization_weighting`（`increase_weight` `|2`、`reduce_weight` `|0.5`、`keep_weights`，共 24 事件）。
- **D. 文档/测试/验证**：`docs/plan-v3/D239_ORGANIZATION_VOTING.md`；`KnowledgeAndEventTests` 增 `OrganizationVotingWeight_AndMotionTallyValidate`；新增 `verifier/v67/OrganizationVotingEventCheck`（Debug/Release `ORGANIZATION_VOTING_EVENT_CHECK_OK assertions=428 wiring=50`）；v46–v66 仍通过；v33–v67 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹 `verifier/runs/v67-runs.log`、`verifier/v67/ACCEPTANCE.md`。投票/弹劾/竞选流程、法定人数/超级多数/席位等级、AI 独立决策、组织-同盟/战争联动、UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## D240 持续事态（Event Situation）设计与进度钟核心（2026-12-31，核心验证通过／未验收）

- **目标**：回到大宪章原则5（反抽象数值驱动）与原则11（过程优先），为事件系统建立“进度钟式持续事态”纯规则核心；先补设计、核心与验证，D241 再接目录/世界/存档。
- **A. 设计**：结合 CK3 事件系统“事件与正在做的事脱节、结果琐碎”的外部批评、Blades in the Dark 进度钟（含双向拉扯 clock、长期项目多段 clock）、Stellaris Situation（进度上下浮动、阶段触发事件、两端结算）、EU4 Disaster（开始/推进/结束条件）与 Civ7 Emergent Narrative（条件+效果+回指标签）；形成 `docs/plan-v3/D240_EVENT_SITUATION_DESIGN.md`。
- **B. 核心**：新增 `MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventSituation.cs`：`SituationDefinition`（min/max/start/dailyDrift/升序 stages，严格校验）、`SituationState`、`SituationTransitionKind`（Stage/Resolved/Failed）、`EventSituationDirector`（Register/Start/Adjust/Tick/GetState/GetStatesOfRealm/Capture/Restore/Clear）。规则：同一政权同一事态只允许一个活跃实例；起始位于 min 不立即失败；阶段向上穿越只触发一次（起始已越过则只记录不补发）；到 max 解决、起始高于 min 时降到 min 失败；`Tick` 按经过天数×日漂移推进，同日/倒退日期不推进，仅遍历活跃状态；全部确定性。
- **C. 测试/验证**：`KnowledgeAndEventTests` 增 `EventSituation_ProgressClockStagesResolveAndFail`；新增 `verifier/v68/EventSituationCheck`（Debug/Release `EVENT_SITUATION_CHECK_OK assertions=34 wiring=3`）；v46–v67 仍通过；v33–v68 全过；A2 正常；`verifier/runs/v68-runs.log`、`verifier/v68/ACCEPTANCE.md`。目录/世界接线/存档/Approach/UI 未做，下一批 D241。

## D241 持续事态目录、世界推进与存档接入（2026-12-31，核心/接线验证通过／未验收）

- **目标**：把 D240 持续事态核心接入数据目录、每日世界循环、延迟事件队列与存档，并先完成系统设计资料检索笔记。
- **A. 资料**：新增 `docs/plan-v3/RESEARCH_NOTES_SYSTEM_DESIGN.md`，汇总大宪章参考游戏（CK3/EU4/Stellaris/Victoria 3）、《Historical Emulation》(2025)、CHI 2022 真实性系统综述、MDA、Game System Building、Commutator Analysis (2026)、FDG 2025 story sifting、Keio 2025 Generative Storylet、IEEE CoG 2024 LLM 涌现叙事、Vox Deorum (2025-12)、Small is beautiful (2025)/RAND 战略模拟等，并落到 D240/D241 设计约束。
- **B. 目录与内容**：新增 `SituationCatalog`（Base+Mods 覆盖、Validate、阶段 eventId 引用告警）；`ContentRegistry` 初始化；新增 `StreamingAssets/Base/Events/Situations.json` 2 条事态（`court.faction_dispute`、`diplomacy.border_standoff`），阶段复用现有事件 id。
- **C. 世界/存档**：`GameWorld.EventSituations`；`EnsureChoiceEventDefinitions` 注册事态定义；`TickChoiceEvents` 先 `TickEventSituations` 再把 `Stage` 转变经 `ChoiceEvents.Schedule` 入延迟队列；`ResetChoiceEventRuntime` 清空；`EventSystemSaveData.situations` + `SaveSystem` Capture/Restore/Clear。
- **D. 验证/文档**：`docs/plan-v3/D241_SITUATION_WORLD_INTEGRATION.md`；新增 `verifier/v69/SituationWorldCheck`（Debug/Release `SITUATION_WORLD_CHECK_OK assertions=42 wiring=7`）；v68 仍通过；v33–v69 回归通过；A2 正常；`verifier/runs/v69-runs.log`、`verifier/v69/ACCEPTANCE.md`。事件选项 `SituationStart/SituationAdjust`、Approach、编年史/筛选、UI、真实 Unity 验收未做（D242+ / D213）。

## D242 持续事态事件效果、预检与示例内容（2026-12-31，核心验证通过／未验收）

- **目标**：让事件选项能启动/调整持续事态，并沿用 D230/D234 的前置预检模式，避免不可执行选项被选择后静默失败。
- **A. 效果与校验**：`EventEffectKind.SituationStart=25`、`SituationAdjust=26`，纳入 `IsRealmScopedChoiceEffect`；`EventDefinition.Validate` 要求两者 detail 非空且 `SituationAdjust.amount` 有限。
- **B. 世界执行/预检**：`ApplySingleChoiceEventEffect` 按行动方政权调用 `EventSituations.Start/Adjust`；`EvaluatePendingChoiceEventOptions` 增 `ApplySituationOptionAvailability`，原因码 `missing_situation_id/unknown_situation/situation_already_active/situation_not_active`。
- **C. 内容**：`Events.json` 增 `court.faction_tension`（启动 `court.faction_dispute`）与 `court.faction_compromise`（调停 -2 / 施压 +1 / 观望），共 26 事件。
- **D. 测试/验证/文档**：EditMode 增 `SituationEffects_ValidateAndDriveProgress`；新增 `verifier/v70/SituationEffectsCheck`（Debug/Release `SITUATION_EFFECTS_CHECK_OK assertions=14 wiring=4`）；`docs/plan-v3/D242_SITUATION_EVENT_EFFECTS.md`；`DESIGN_CHARTER.md` 增 §0.6 统一工作标准；v33–v70 全过；A2 正常；`verifier/runs/v70-runs.log`、`verifier/v70/ACCEPTANCE.md`。Approach、编年史/故事筛选、UI、真实 Unity 验收未做（D243+ / D213）。

## D243 持续事态应对方式、漂移分解与结果编年史（2026-12-31，核心验证通过／未验收）

- **目标**：按 §0.6 标准先补资料再实施：应对方式须有真实取舍与持续成本、进度变化可分解、事态结果进入编年史并保留故事筛选接口。
- **A. 资料**：`RESEARCH_NOTES_SYSTEM_DESIGN.md` 增第 6 节（Stellaris Approach/tooltip 贡献因素、Guybrush 2026 明确选择/反馈三时刻、2026 选择过载与取舍、FDG 2025 增量故事筛选、SELEcT THE UNEXPECTED、透明盒模拟器、WhatIf UIST 2026）。
- **B. 核心**：`SituationApproachDefinition`、`SituationDriftContribution`、`SituationDefinition.approaches`、`SituationState.approachKey`；`EventSituationDirector` 增 `TryGetApproach/SetApproach/GetActiveDrift/GetDriftBreakdown/GetActiveStates`，`Tick` 使用基础+应对有效漂移，快照保留 approachKey。
- **C. 世界/内容**：新增 `EventEffectKind.SituationSetApproach=27`（detail `"situationId|approachKey"`），预检增 `unknown_approach`；`TickEventSituations` 按日扣 `treasuryPerDay`、不足自动清空 approach，`Resolved/Failed` 写编年史；`Situations.json` 两条事态各增 2 个 approach；`court.faction_compromise` 两个选项追加 approach 设置效果，事件总数仍 26。
- **D. 测试/验证**：EditMode 增 `SituationApproaches_DriftBreakdownCostAndValidation`；新增 `verifier/v71/SituationApproachesCheck`（Debug/Release `SITUATION_APPROACHES_CHECK_OK assertions=31 wiring=5`）；`docs/plan-v3/D243_SITUATION_APPROACHES.md`；v33–v71 全过、A2 正常；`verifier/runs/v71-runs.log`、`verifier/v71/ACCEPTANCE.md`。Approach UI/取舍预览、结构化故事筛选器、真实 Unity 验收未做（D244+ / D213）；D215 兵种独立顺延。

## D244 事件候选显著性评分与可审计抽取（2026-12-31，核心验证通过／未验收）

- **目标**：承接 D243 未做的结构化故事筛选/显著性评分；按 §0.6–0.7 先盘点现有事件调度缺口与 CK3 事件重复/刷屏问题，再以纯规则实现“同类近期/待决重复衰减 + 可解释评分明细”。
- **A. 资料**：`RESEARCH_NOTES_SYSTEM_DESIGN.md` 增第 9 节（Kreminski storylet 内容选择架构、Yarn Spinner Saliency、CK3 Dev Diary #147 事件频率/冷却/角色随机屏蔽/消息分级讨论与内容量权衡）。
- **B. 核心**：新增 `Simulation.Events/EventSalience.cs`：`EventSaliencePolicy`（window 180 天、每条同类 20%、上限 60%、正权重下限 1）、`EventCandidateInput/EventCategoryRecency/EventCandidateScore/EventSelectionResult`、`EventCandidateSelector.Score/TotalWeight/Pick/Select`；无分类不衰减；越界 roll 不选中；同输入同 roll 确定性一致。
- **C. 世界接线**：`GameWorld.ChoiceEvents` 增 `EventSalience` 策略与 `BuildEventCategoryRecency`（统计该政权窗口内 History 同分类数 + 同政权待决同分类数）；每日候选改为 `EventCandidateSelector.Score → rng.Next(totalEffectiveWeight) → Pick`，替换内联轮盘；不改变事件条件、冷却、一次标记或效果执行。
- **D. 测试/验证/文档**：EditMode 增 `EventSalience_DampensRepeatedCategoryAndExplainsSelection`；新增 `verifier/v72/EventSalienceCheck`（Debug/Release `EVENT_SALIENCE_CHECK_OK assertions=31 wiring=6`）；`docs/plan-v3/D244_EVENT_SALIENCE_SELECTION.md`；v33–v72 全过、A2 正常；`verifier/runs/v72-runs.log`、`verifier/v72/ACCEPTANCE.md`。显著性策略目录/Mod 配置、UI 明细展示、特质/关系/事态加权 salience、真实 Unity 验收未做（D245+ / D213）；D215 兵种系统独立顺延。

## D245 事件显著性策略配置化、分组键与 Mod 覆盖（2026-12-31，核心验证通过／未验收）

- **目标**：承接 D244，把硬编码显著性策略落到事件数据与 Mod 覆盖，并支持跨分类的同主题抗重复分组键，符合大宪章原则 6。
- **A. 资料**：`RESEARCH_NOTES_SYSTEM_DESIGN.md` 增 §9.3（CK3 Event modding 的 cooldown/weight_multiplier/random_events/同名文件覆盖做法与取舍）。
- **B. 核心/目录**：`EventSaliencePolicy` 加 `[Serializable]`、`Clone/CopyFrom/Validate`（窗口/衰减/下限非负、上限 0..90）；`EventDefinition.salienceGroup` 可选；`EventCatalog.SaliencePolicy` 从 `Events.json` 根 `saliencePolicy` 加载校验，Mod 同名文件可覆盖，坏配置告警保留旧值，`Reset` 重置默认。
- **C. 内容/世界**：`Events.json` 增 `saliencePolicy`（180/20/60/1），`court.faction_tension`/`court.faction_compromise` 设 `salienceGroup="court.faction"`；`GameWorld.ChoiceEvents` 首次注册时 `EventSalience.CopyFrom(EventCatalog.SaliencePolicy)`，候选输入与近期/待决统计统一经 `GetEventSalienceKey`（salienceGroup 优先，否则 category）。
- **D. 测试/验证/文档**：EditMode 增 `EventSaliencePolicy_ConfigCloneAndValidation`；新增 `verifier/v73/EventSalienceConfigCheck`（Debug/Release `EVENT_SALIENCE_CONFIG_CHECK_OK assertions=29 wiring=7`）；`docs/plan-v3/D245_EVENT_SALIENCE_CONFIG.md`；v33–v73 全过、A2 正常；`verifier/runs/v73-runs.log`、`verifier/v73/ACCEPTANCE.md`。Mod 局部覆盖语义、UI 明细、特质/关系/事态加权 salience、真实 Unity 验收未做（D246+ / D213）；D215 兵种独立顺延。

## D246 选项后果预览与检定透明化（2026-12-31，核心验证通过／未验收）

- **目标**：让事件/谋划选项的选择前预览不仅显示概率，还显示各结果档对应的分支摘要/效果载荷，并保证与结算同源。
- **A. 资料**：沿用研究笔记 §7.1–7.2（BG3 检定展示与 red check 批评、D&D 有意义检定/DC/被动与团体检定、bounded accuracy 争议），新增 §10 设计落点。
- **B. 核心**：`TabletopChoiceOutcomePreview` + `TabletopChoicePreview.outcomePreviews`；`BuildPreview` 为确定选项生成 1 条、单检按 `bands` 生成 4 条（复用 `FindBranch`，无分支走 `ApplyFallbackResult` 保底码）、拼点生成 `contest_win/contest_loss` 2 条（概率为 `successProbability` 与 `1-successProbability`）；结算逻辑与 RNG 不变。
- **C. 覆盖**：`EvaluateOption/EvaluateChoices/EvaluateChoiceForTargets/TabletopChoiceResolutionResult.preview` 自动携带 `outcomePreviews`。
- **D. 测试/验证/文档**：EditMode 增 `TabletopChoiceOutcomePreviews_ReflectBranchesAndProbabilities`；新增 `verifier/v74/OutcomePreviewCheck`（Debug/Release `OUTCOME_PREVIEW_CHECK_OK assertions=39 wiring=6`）；`docs/plan-v3/D246_CHOICE_OUTCOME_PREVIEW.md`；v33–v74 全过、A2 正常；`verifier/runs/v74-runs.log`、`verifier/v74/ACCEPTANCE.md`。UI 控件绘制、被动/团体检定、优势/劣势、真实 Unity 验收未做（D247+ / D213）；D215 兵种独立顺延。

## D247 优势/劣势骰与选项/事件接线（2026-12-31，核心验证通过／未验收）

- **目标**：为 TRPG 检定引入优势/劣势（掷两次取高/取低），批判性借鉴 D&D 规则并泛化到现有 NdM 表达式，保持概率/预览/结算同源。
- **A. 资料**：`RESEARCH_NOTES_SYSTEM_DESIGN.md` 增 §11（D&D 5e/2024 优势/劣势取高取低、不叠加、优劣势抵消规则与取舍）。
- **B. 核心**：新增 `TabletopRollMode { Normal, Advantage, Disadvantage }`；`TabletopDiceExpression.rollMode`（默认 Normal），`Roll` 两次取高/低后加一次 bonus，`BuildDistribution` 精确合并两次分布，`Text` 标注优势/劣势；`TabletopCheckProfile.EffectiveDice` 保留模式；`CharacterCheckProfiles.Build/BuildFromValues` 增可选 `rollMode`。
- **C. 接线**：`TabletopChoiceOption.rollMode/targetRollMode` 与 `TabletopChoicePreview` 同名字段；单检应用行动方模式，拼点双方各自应用，后果预览/拼点概率自动沿用；`EventOptionDefinition` 增同名字段并在 `ToChoiceOption` 复制（JSON 数字枚举 0/1/2）。
- **D. 测试/验证/文档**：EditMode 增 `RollMode_AdvantageDisadvantageDistributionAndRolls`；新增 `verifier/v75/RollModeCheck`（Debug/Release `ROLL_MODE_CHECK_OK assertions=34 wiring=5`）；`docs/plan-v3/D247_ADVANTAGE_DISADVANTAGE.md`；v33–v75 全过、A2 正常；`verifier/runs/v75-runs.log`、`verifier/v75/ACCEPTANCE.md`。多条优势/劣势来源自动抵消、事件 JSON 实际使用、被动/团体检定、真实 Unity 验收未做（D248+ / D213）；D215 兵种独立顺延。

## D248 持续事态应对方式取舍预览（2027-01-01，核心验证通过／未验收）

- **目标**：补齐 D243 未做的 Approach 取舍预览，让玩家在切换前看到有效漂移、财政成本可负担性、当前/可用状态与预计到两端天数。
- **A. 资料**：`RESEARCH_NOTES_SYSTEM_DESIGN.md` 增 §12（Stellaris Situation Approach 持续成本/tooltip 贡献因素/双向进度条，及不估算虚假精确预测的取舍）。
- **B. 核心**：`SituationApproachOptionPreview`、`SituationApproachPreview`；`EventSituationDirector.GetApproachPreview(definitionId, realmId, realmTreasury)`：定义缺失返回 null，未启动/已结束给出原因码，逐项 effectiveDrift=base+delta、isAffordable=treasury>=cost、isCurrent、canClearApproach、daysToResolve/daysToFail（ceil 估算，方向不符或边界返回 -1/0）。
- **C. 世界层**：`GameWorld.GetSituationApproachPreview(situationId, realmId)` 读取 `realms[realmId].treasury` 委托核心；不改变 Tick/存档/结算。
- **D. 测试/验证/文档**：EditMode 增 `SituationApproachPreview_ReportsTradeoffsAffordabilityAndEndStates`；新增 `verifier/v76/SituationApproachPreviewCheck`（Debug/Release `SITUATION_APPROACH_PREVIEW_CHECK_OK assertions=35 wiring=7`）；`docs/plan-v3/D248_SITUATION_APPROACH_PREVIEW.md`；v33–v76 全过、A2 正常；`verifier/runs/v76-runs.log`、`verifier/v76/ACCEPTANCE.md`。真实 UI 绘制、多来源贡献与未来阶段事件估算、真实 Unity 验收未做（D249+ / D213）；D215 兵种独立顺延。

## D249 事件通知分级（2027-01-01，核心验证通过／未验收）

- **目标**：为待决事件收件箱补“低利害可汇总/普通/需打断”的呈现分级，治理事件刷屏，不侵入规则。
- **A. 资料**：`RESEARCH_NOTES_SYSTEM_DESIGN.md` §13 沿用 CK3 Dev Diary #147 消息分级与频率讨论的取舍。
- **B. 核心**：`EventMessageTier`、`EventNotificationPresentation`、`EventNotificationRules`；`EventDefinition.messageTier` 默认空=standard，非法字符串校验失败；`Resolve`：ambient 距过期 ≤2 天升级为 standard（无过期日不升级），urgent 不降级。
- **C. 世界层**：`ChoiceEventInboxItem` 增 `messageTier/notificationEscalated/notificationReason`，`GetPendingChoiceEventInbox` 按当前日与 `expiresDay` 解析填充。
- **D. 测试/验证/文档**：EditMode `EventNotificationTier_DefaultsToStandardAndEscalatesExpiringAmbient`；新增 `verifier/v77/NotificationTierCheck`（Debug/Release `NOTIFICATION_TIER_CHECK_OK assertions=17 wiring=4`）；`docs/plan-v3/D249_EVENT_NOTIFICATION_TIER.md`；v33–v77 全过、A2 正常。UI 呈现/玩家自定义分级/真实 Unity 未做（D250+ / D213）；D215 兵种独立顺延。

## D250 被动检定与团体检定（2027-01-01，核心验证通过／未验收）

- **目标**：补齐 TRPG 检定模块长期挂账的被动检定（不掷骰）与团体检定（至少半数通过），与主动检定共用同一档位/修正/概率体系。
- **A. 资料**：`RESEARCH_NOTES_SYSTEM_DESIGN.md` §14（D&amp;D 被动=10+修正、优势+5/劣势-5；团体=每人各掷、至少半数成功；BG3 领袖代过的批评与 Myriad 取舍）。
- **B. 核心**：`TabletopCheckRules.passiveBase/passiveAdvantageBonus`；`TabletopPassiveCheck.Evaluate`/`TabletopPassiveCheckResult`；`TabletopGroupCheck`（`NeededSuccesses=ceil(n/2)`、`ComputeSuccessProbability` 二项卷积、`Resolve`+`TabletopGroupCheckResult`/`TabletopGroupCheckParticipantResult`）。
- **C. 接线**：规则核心，未接入事件/规划门槛（后续 D251+）。
- **D. 测试/验证/文档**：EditMode `PassiveAndGroupChecks_FollowHalfMajorityAndPassiveAdjustments`；新增 `verifier/v78/GroupPassiveCheck`（Debug/Release `GROUP_PASSIVE_CHECK_OK assertions=20 wiring=3`）；`docs/plan-v3/D250_PASSIVE_AND_GROUP_CHECKS.md`；v33–v78 全过、A2 正常。真实 Unity、D215 顺延。

## D251 多来源优势/劣势抵消（2027-01-01，核心验证通过／未验收）

- **目标**：给 D247 的单值 rollMode 补上多来源合并：不叠加，任一优势+任一劣势抵消为普通。
- **A. 资料**：`RESEARCH_NOTES_SYSTEM_DESIGN.md` §15（D&amp;D 5.2.1 SRD 优势/劣势规则）。
- **B. 核心**：`TabletopRollModeSource`/`TabletopRollModeResolution`/`TabletopRollModeRules.Resolve`（三种重载，按类别计数而非逐条折叠，保留 sourceId）；`CharacterCheckProfiles.Build/BuildFromValues` 增可选 `additionalRollModes` 并经规则合并。
- **C. 接线**：画像构建器已接；特质/关系/事件来源生成器未接。
- **D. 测试/验证/文档**：EditMode `RollModeSources_AnyAdvantageAndAnyDisadvantageCancelRegardlessOfCount`；新增 `verifier/v79/RollModeSourcesCheck`（Debug/Release `ROLL_MODE_SOURCES_CHECK_OK assertions=14 wiring=2`）；`docs/plan-v3/D251_ROLL_MODE_SOURCES.md`；v33–v79 全过、A2 正常。D215 顺延。

## D252 选项层优劣势来源接线（2027-01-01，核心验证通过／未验收）

- **目标**：让事件/谋划选项可声明附加优势/劣势来源，并由 `TabletopChoiceEngine` 统一合并，保证预览=结算。
- **A. 资料**：`RESEARCH_NOTES_SYSTEM_DESIGN.md` §16（沿用 §15 D&amp;D 规则）。
- **B. 核心**：`TabletopChoiceOption.additionalRollModes`；`TabletopChoicePreview.rollModeResolution` 与生效 `rollMode`；`BuildPreview` 合并并在 `diceOverride` 残留旧模式时覆盖重建分布；`EventOptionDefinition.additionalRollModes`（List<int>，校验 0..2）与 `ToChoiceOption` 复制。顺带修复 D249 `[Serializable]` 误挂枚举。
- **C. 世界层**：事件选项经 `ToChoiceOption` 自动携带；JSON 尚无实际配置样本。
- **D. 测试/验证/文档**：EditMode `ChoiceAdditionalRollModes_CancelExplicitAdvantageAndCopyFromEventOptions`；新增 `verifier/v80/ChoiceRollModeWiringCheck`（Debug/Release `CHOICE_ROLL_MODE_WIRING_CHECK_OK assertions=11 wiring=2`）；`docs/plan-v3/D252_CHOICE_ROLL_MODE_SOURCES.md`；v33–v80 全过、A2 正常。D215 顺延。

## D253 角色状态优劣势来源（2027-01-01，核心验证通过／未验收）

- **目标**：产出第一类真实优/劣势来源（低健康/高压力），走通 D251/D252 管线。
- **A. 资料**：`RESEARCH_NOTES_SYSTEM_DESIGN.md` §17（D&amp;D 5e 力竭属性检定劣势；按 Myriad 七维拆分身体/心智，避免综合属性双重惩罚）。
- **B. 核心**：`CharacterConditionRollSourceInput`、`CharacterConditionRollSourcePolicy`（阈值 30/60 可配置）、`CharacterConditionRollSources.BuildSources/Resolve`；来源 id `condition_low_health`/`condition_high_stress`；仅劣势、无语义外属性。
- **C. 接线**：纯规则；世界层/事件评估尚未自动调用。
- **D. 测试/验证/文档**：EditMode `ConditionRollSources_LowHealthHitsPhysicalAndHighStressHitsMentalOnly`；新增 `verifier/v81/ConditionRollSourcesCheck`（Debug/Release `CONDITION_ROLL_SOURCES_CHECK_OK assertions=18 wiring=1`）；`docs/plan-v3/D253_CONDITION_ROLL_SOURCES.md`；v33–v81 全过、A2 正常。D215 顺延。

## D254 属性层校准：12 项基本能力检定（2027-01-01，核心验证通过／未验收）

- **目标**：纠正“七维属性”的滞后表述，将 TRPG 检定对齐 M3 细化后的 12 项基本能力 + 四组合成 + 6 项专长派生。
- **A. 资料/盘点**：核查 `BasicAbilities`、`SpecialtyDerivation`、`SpecialtyType` 与 Events.json 数值引用；研究笔记 §18。
- **B. 核心**：`TabletopBasicAbility`（12）、`TabletopAbilityGroup`（4）、`TabletopBasicAbilityRules`、`BasicAbilityCheckProfiles.Build`（基本能力修正 + 可选专长技能值 + D251 优劣势合并）；`CharacterConditionRollSources` 基本能力重载（Physique 受低健康、Mind+Diplomacy 受高压力）。
- **C. 兼容**：旧 `TabletopAttribute` 0..9 不重排；Events.json 仍未迁移。
- **D. 测试/验证/文档**：EditMode `BasicAbilityCheckProfiles_UseRefinedTwelveAbilitiesAndGroupConditionSources`；新增 `verifier/v82/BasicAbilityLayerCheck`（Debug/Release `BASIC_ABILITY_LAYER_CHECK_OK assertions=28 wiring=2`）；`docs/plan-v3/D254_BASIC_ABILITY_CHECK_LAYER.md`；v33–v82 全过、A2 正常。D215 顺延。

## D255 属性体系全面迁移（2027-01-02，核心验证通过／未验收）

- **目标**：所有 TRPG 检定重新按 12 项基本能力新体系解析与发布，旧 `TabletopAttribute` 仅作兼容映射，不再作为检定属性。
- **设计**：主属性=12 项基本能力/四组均值/总体均值；技能层=专长派生值+通用技能；回退=`hasBasicAbilityValues=false` 的旧快照走旧路径。
- **A. 盘点/证据**：研究笔记 §18–§19；Events.json 属性分布（Social 18、Management 2、Charm/Scholarship/Conspiracy/Military 各 1）。
- **B. 核心**：`TabletopAbilitySelection.cs`（解析/映射/校验）；`BasicAbilityCheckProfiles.BuildFromValues`；`TabletopChoice.cs` 快照三数组与新字段、`BuildPreview` 新路径；`EventDefinition` 三字段校验/复制；`EventDirector` 事实数组与快照复制；世界层与 `PlanCheckSystem` 填充。
- **C. 内容/验证器**：Events.json 22 选项+2 条件补新字段；共享桩补齐 33 个旧验证器依赖；回归脚本改用真实退出码（修正自 D252 起被管道掩盖的旧验证器编译失败）。
- **D. 测试/验证/文档**：EditMode `ChoiceEngine_MigratesLegacyAttributesToBasicAbilitiesAndSpecialties`；新增 `verifier/v83/BasicAttributeMigrationCheck`（Debug/Release `BASIC_ATTRIBUTE_MIGRATION_CHECK_OK assertions=19 wiring=2`）；`docs/plan-v3/D255_ATTRIBUTE_SYSTEM_MIGRATION.md`；v33–v83 全过、A2 正常。规划条件/硬编码调用与真实 Unity、D215 顺延。

## D256 属性迁移收尾与专长细化接入（2027-01-02，核心验证通过／未验收）

- **目标**：清完 D255 遗留的旧属性门槛/规划硬编码入口；把 P11.1 专长细化（专长值 + 真实实践 + 专精节点）接入 TRPG 快照、选项门槛、事件条件与规划系统。
- **设计**：旧 AttributeAtLeast 阈值原比较 0–100 派生值，新快照映射后优先比较专长值（Management→管理专长），否则比较基本能力；新门槛显式 `BasicAttributeAtLeast/AbilityGroupAtLeast/SpecialtyAtLeast/SpecialtyPracticeAtLeast/PerkUnlocked`；专精节点不加平铺数值修正；规划新重载 `PlanCheckSystem.BuildProfile/ResolveSingle/CharacterContestRequest`（基本能力+专长+通用技能）。
- **A. 核心**：`TabletopChoice.cs`（要求 4–12、快照实践与节点、对手新字段、预览来源）；`EventDefinition.cs`（条件 28–36、校验、对手字段）；`EventDirector.cs`（事实实践/节点、条件映射）；`GameWorld.ChoiceEvents.cs`/`PlanCheckSystem.cs` 快照填充；`CharacterCheckProfiles.GetSpecialtyValue`；研究 `Memory+Scholarship`、密谋 `insight+conspiracy` 显式迁移；旧注释清理。
- **B. 验证/文档**：`verifier/v84/AttributeCompletionCheck` 59 assertions/10 wiring；EditMode `ChoiceRequirements_UseBasicAbilitySpecialtyPracticeAndUnlockedPerk`；`docs/plan-v3/D256_ATTRIBUTE_COMPLETION_AND_SPECIALTY_REFINEMENT.md`、研究笔记 §20；全量 Debug/Release 与 A2 见运行日志。

## D257 专长技能树层（19 棵子专长树）接入（2027-01-02，核心验证通过／未验收）

- **目标**：把六专精之下的“子专长/技能树”层落为可引用契约：军事=统御/军略/后勤、社交=外务/人际/家庭、阴谋=密谋/威吓/操纵/煽动、管理=财政/建设/行政、学识=医学/技艺/义理/文学、勇武=战斗/生存，共 19 棵；接入 `specialtySkill` token、事件校验、TRPG 门槛/preview、专精节点归属与按树解锁。
- **设计**：树是领域标识，不是独立 0–100 数值；树 token 的检定/门槛沿用父专长有效值与实践累计，避免数值通胀；不杜撰招式/节点；`specialtySkill` 同时接受 6 父专精名 + 19 树 token（共 25 个合法名）；专精节点增 `specialtySkill` 归属并只在所属树扫描解锁，mod 错挂父专精时退回父专精归类；`TabletopChoicePreview` 记录 actor/target 树 token。批判性借鉴 CK3 生活方式树（保留树+节点解锁动词结构，不照搬平铺百分比与事件脱节）、不复制 D&D 子技能点通胀、不做 BG3 式隐蔽随机分支。
- **A. 核心**：新增 `SpecialtySkillType.cs`（19 项、父映射/token/显示名/职责/解析）；`TabletopAbilitySelection.cs` 树解析；`EventDefinition.cs` 25 token 白名单；`TabletopChoice.cs` 快照树取值与 preview 树 token；`EventDirector.cs` 事实树取值；`SpecialtyPerkDef.cs` 节点树字段/ForSpecialtySkill/Init 防错挂；`SpecialtyPerkSystem.cs` `TryUnlockTree`；`SpecialtyPerks.json` 8 节点补树归属。
- **B. 验证/文档**：`verifier/v85/SpecialtyTreeCheck` 32 assertions/4 wiring，Debug/Release `SPECIALTY_TREE_CHECK_OK assertions=32 wiring=4`；35 个旧验证器 csproj 补 `SpecialtySkillType.cs`；EditMode 增上述 2 例并修复 `KnowledgeAndEventTests.cs` 测试脱离类体的既有结构问题；`docs/plan-v3/D257_SPECIALTY_SKILL_TREES.md`、研究笔记 §21；全量 Debug/Release 与 A2 见 `verifier/runs/v85-runs.log`。
- **未做**：树级独立实践/存档列、UI 展示、Events.json 旧内容改写；真实 Unity 验收与 D215 顺延。

## D258 兵种系统重设计（2027-01-02，核心验证通过／未验收）

- **目标**：在保留既有 14 个 `unitId` 与基础数值的前提下，重设计兵种数据契约与战斗规则：战术角色、数据驱动克制、地形修正落地、装甲/破甲、冲击/结阵、混编协同、差异化伤亡、确定性战斗随机，并修正 `cargoCapacity` 与 `terrainModifiers` 加载缺失。
- **资料/取舍**：研究笔记 §22——CK3 MAA 克制按 regiment 数量可到 -90% 且被诟病单兵种堆叠/征召兵无用/建筑叠乘；EU4 的多阶段/地形/宽度作结构参考但不搬科技等级线性成长；Civ6 反骑职业被反噬教训 → 克制最高仅压 45%、不免疫；Biddle force employment → 混编协同只对 ≥8% 权重角色生效、+3%/角色封顶 +12%；确定性随机 → 改用 `DeterministicRandom.Value01`。
- **A. 核心**：`GameEnums.UnitTacticalRole`（9 角色）；`UnitDef`/`UnitContentDef` 增 `tacticalRole/countersRole/counterStrength/armor/armorPenetration/shock/brace/cargoCapacity` 与 `List<UnitTerrainModifierDef>`→字典；`UnitCatalog.LoadFromContent` 清洗加载；新增 `UnitCombatRules`（`EvaluatePower/ComputeCounterReduction/ComputeCombinedArmsBonus/ArmorDamageMultiplier/ApplyWeightedLosses`）；`Army.CalculateCombatPowerAgainst`；`CombatManager` 可选 seed/确定性 roll/`CalculateCombatPowerAgainst`/`ApplyWeightedLosses`；`Army.ShouldRetreat` 确定性重载；`RecruitmentSystem` 部署域门禁与不混编；`GameWorld` 兜底角色配置与传 `randomSeed`；`Units.json` 14 条补数据。
- **B. 验证/文档**：新增 `verifier/v86/UnitCombatCheck`（Debug/Release `UNIT_COMBAT_CHECK_OK assertions=193 data=14`）；EditMode 更新 `UnitContentTests` 并新增 `UnitCombatRulesTests`；`docs/plan-v3/D258_UNIT_SYSTEM_REDESIGN.md`、研究笔记 §22；全量 Debug/Release 与 A2 见 `verifier/runs/v86-runs.log`。
- **未做**：海战专用规则/`Navy` 编制、战斗宽度/前后排/多阶段结算、兵种名本地化/Mod 合并专项、战报 UI/AI 构筑；真实 Unity 验收与 D215 命名部分顺延。

## D259 兵种—文化传统/族群气质/革新联动（2027-01-02，核心验证通过／未验收）

- **目标**：把 D258 兵种系统与既有文化数据链接起来：消费此前零消费者的传统/气质 `effects` 为兵种乘区，补齐兵种↔革新 `unlockRefs` 双向引用，修复传统固化未检查专属/升级/族群传统与 `trad_war_bands` 悬空革新引用。
- **资料/取舍**：研究笔记 §23——CK3 革新与传统的制度分工、开发日志 #128 的“传统/革新/建筑/兵种”数据链、2026 平衡帖对“无限叠 MAA 数量加成”的修正 → 不照搬传统独占 MAA 硬锁（保留革新为兵种门槛、既有 14 兵种均可由内容解锁），只给有封顶乘区（战力≤+35%、伤亡 0.5–1.5、速度≤+25%）；只消费已有 7 个 effect 键，其余留给经济/宗教/社会系统。
- **A. 核心**：新增纯核心 `UnitCultureProfile`（`FromEffects/GetPowerMultiplier/GetCasualtyMultiplier/GetSpeedMultiplier/GetArmyCasualtyMultiplier`，常量 `PowerBonusCap=0.35f/CasualtyMultiplierMin=0.5f/CasualtyMultiplierMax=1.5f/SpeedBonusCap=0.25f`）；`UnitCombatRules.EvaluatePower`/`ApplyWeightedLosses`、`Army.CalculateCombatPower*`/`DailyTick`/`MoveTick` 增可选 `UnitCultureProfile`；`CombatManager` 增可选 `cultureProfileResolver` 并在双方战力/伤亡/追击全链传入；`ArmySchedule.Register` 增 resolver；`GameWorld.ResolveUnitCultureProfile` 合并文化 `traditionIds`+同文化族群 `traditionIds` 与 `ethosId`（文化优先、族群兜底）的 `effects`，并注入 `CombatManager`/`ArmySchedule`；`TraditionConversionSystem` 改用 `ContentLookupAdapter.Default`，固化前查 `CanCultureHold`、`upgradesFrom`，互斥查含族群传统。
- **数据修复**：`Traditions.json` `trad_war_bands.requiredInnovations` 300→995；`Innovations.json` 补 10 条兵种 `unlockRefs(kind=2)`（202→101、203→102、907→110、304→111、1006→203、1013→210、402→300、405→301、1007→302、1008→303），14/14 兵种均有革新引用。
- **B. 验证/文档**：新增 `verifier/v87/CultureUnitLinkageCheck`（Debug/Release `CULTURE_UNIT_LINKAGE_CHECK_OK assertions=290`）；`verifier/v86` 补编译新文件后回归 `UNIT_COMBAT_CHECK_OK assertions=193 data=14`；新增 EditMode `UnitCultureLinkageTests`（3 用例）；`docs/plan-v3/D259_UNIT_CULTURE_DATA_LINKAGE.md`、研究笔记 §23；全量回归与 A2 见 `verifier/runs/v87-runs.log`、`verifier/v87/ACCEPTANCE.md`。
- **未做**：传统 `factors`（文化相似/传播/AI）、`linkedInnovationIds`、建筑对兵种加成、文化 `innovationAffinities` 研究联动、UI/AI 对乘区的展示与利用、海战专用规则与战斗宽度；真实 Unity `COMPILE_OK`/EditMode/PlayMode 未执行，`GameWorld/CombatManager/Army/ArmySchedule/TraditionConversionSystem` 改动仅源码接线断言与人工复查。

## D260 兵种分类学重设计：兵科、战术职能与兵员质量分轴（2027-01-02，核心验证通过／未验收）

- **目标**：用户指出“精锐不应是兵种上的拼合元件”；按大宪章 §0.6–0.7 重新设计兵种结构与组成分类，把兵科/战术职能与兵员质量拆成正交轴。
- **资料/取舍**：研究笔记 §24——combat arms 与历史步兵/骑兵/投射/战车分类按职能/装备/机动分型，但历史战棋常把训练质量混进类型名（反面教材）；伞兵旅/禁卫军/Guards/Household Cavalry 证明 elite 是选拔、训练、凝聚与身份，不是兵科；Brooks 把 personnel skill 与 equipment quality 拆开；Total War 单位类型与经验 chevron 分层、EU4 质量走纪律/士气/传统、CK3 MaA 是常备专业兵 vs levies。取舍：不照搬 CK3 unique MaA / Total War 高级兵卡把精锐做成独立 unitId，而是把精锐保留在编制质量层。
- **A. 核心**：`UnitTacticalRole` 由 9 项减为 8 项并删除 `EliteInfantry`（Line/Heavy/Missile/LightCav/ShockCav/Chariot/Warship/Transport，值重排 0..7）；新增 `UnitQualityGrade`（Militia/Recruit/Regular/Veteran/Elite 5 档）与纯核心 `UnitQualityRules`（`ClampTraining/GradeFromTraining/GetGradeName/PowerMultiplier/OrganizationDamageMultiplier/RetreatModifier/PursuitEfficiencyMultiplier`，阈值 20/40/60/80 与旧 `GetTrainingLevel` 一致，连续公式逐点等价旧实现）；`Army` 新增派生属性 `QualityGrade`，`GetTrainingLevel`/战力/溃退/追击与 `CombatManager` 组织损失统一改走 `UnitQualityRules`；`UnitDef` 不加质量字段；102“精锐步兵”改名“钢甲步兵”（对应 203 渗碳炼钢装备），职能改回 `HeavyInfantry`，保留原数值/克制/地形。
- **B. 数据/测试**：`Units.json` 14 条 `tacticalRole/countersRole` 迁移到新编号（23 处单行变更）、102 `unitName=钢甲步兵/tacticalRole=1`；`GameWorld.Core.cs` 兜底表同步；EditMode 更新 `UnitCombatRulesTests/UnitCultureLinkageTests/UnitContentTests`，新增 `UnitQualityRulesTests`（3 用例）。
- **C. 验证/文档**：新增 `verifier/v88/UnitClassificationCheck`（Debug/Release `UNIT_CLASSIFICATION_CHECK_OK assertions=194`：8 职能/5 质量档、14 条名称/职能/兵科/克制/革新映射、101+102 同职能权重与混编合并、文化 `levy` 对 102 生效、质量阈值/连续修正、Army/CombatManager/GameWorld 源码接线）；v86 `UNIT_COMBAT_CHECK_OK assertions=193 data=14`、v87 `CULTURE_UNIT_LINKAGE_CHECK_OK assertions=290` 均回归；全量回归与 A2 见 `verifier/runs/v88-runs.log`、`verifier/v88/ACCEPTANCE.md`；文档 `docs/plan-v3/D260_UNIT_CLASSIFICATION_REDESIGN.md`、研究笔记 §24。
- **未做**：每团/每营质量下沉、战功/荣誉/传统给编制加质量、军团番号精英编制状态；真实 Unity 编译/EditMode/PlayMode 未执行；AI/UI 未利用 QualityGrade；海战质量、兵种名本地化与 D215 剩余项顺延。

## D261 军队特质/修正（长期+短期）与专门兵种特化（2027-01-02，核心验证通过／未验收）

- **目标**：按用户要求保持编制“人口块”形态（不细化团/营），新增军队层长期特质与短期带天数修正，用于表达“专门兵种”（山地战专精等）的集中、条件性、带代价特化，与 D259 文化传统“全域小加成”分层。
- **资料/取舍**：研究笔记 §25——FM 3-97.6/3-97.61 与第 10 山地师史证明山地兵是选拔/训练/装备/条令的专门化且有补给机动代价，非新兵种；CK3 Modifiers 长期 vs 带期限临时修正、EU4 修正的加算/乘算/上限与强制行军代价提供分层先例，批判性取舍为按日倒计时、单军挂载、同 id 刷新不叠层、三项 ±40% 封顶。
- **A. 核心**：新增 `ArmyModifierDef`/`ArmyModifierCatalog`（`Base/Unit/ArmyModifiers.json` 5 条：`mountain_specialist` 山地战专精、`combined_arms_doctrine` 协同战法、`forced_march` 强行军 20 日、`victory_fervor` 士气高涨 15 日、`camp_fever` 营中疫病 30 日）与纯核心 `ArmyModifierRules`（长期槽 3/专门兵种槽 1/短期槽 8、`ApplyTemporary` 刷新取 max、`TickDay` 到期移除、地形覆盖替换基础、`Power/BonusCap=0.40`）；`Army.traitIds`/`temporaryModifiers` 接入 `CalculateCombatPowerAgainst`（乘质量之后）、`DailyTick` 补给消耗与日末倒计时、`MoveTick` 速度；`ArmySaveData` 增 `traitIds/temporaryModifierIds/temporaryModifierDays` 并兼容旧档；`ContentDefinitionIndex` 注册 `ArmyModifiers.json` provider 与 Reset。
- **B. 验证/文档**：新增 `verifier/v89/ArmyModifierCheck`（Debug/Release `ARMY_MODIFIER_CHECK_OK assertions=153`：真实 JSON↔目录、槽位/刷新/到期、山地地形权衡、封顶、Laethis 文化 1.15 × 山地 1.25 = 1.4375 vs 平原 1.035、源码接线）；EditMode 新增 `ArmyModifierRulesTests`（3 用例）；v86/v87/v88 回归通过；全量 v23–v89 130 项 exit=0、A2 `guids=1600` 见 `verifier/runs/v89-runs.log`、`verifier/v89/ACCEPTANCE.md`；文档 `docs/plan-v3/D261_ARMY_MODIFIERS_AND_SPECIALIZATION.md`、研究笔记 §25。
- **未做**：特质/修正的获取/移除玩法入口（事件/决议/训练/UI/AI/成本冷却本地化）、团/营级下沉（按用户要求保持人口块）、维护费/征兵/补员/组织恢复等其余字段影响、海战特质、Mod 校验手册；真实 Unity `COMPILE_OK`/EditMode/PlayMode 未执行，`Army/ArmySaveData/ContentDefinitionIndex` 改动仅源码断言与人工复查。

## D262 军务修正体系：全地形长短期两态、术语重构、获取与验证（2027-01-02，核心验证通过／全量回归与推送见 runs log）

- **A. 术语与数据**：依据研究笔记 §26（ATP 3-21.8 OAKOC 地形不天然偏袒、ATP 3-34.80 地形随时间变化、FM 90-5 丛林适应、FM 90-3/ATP 3-90-99 沙漠水后勤、15th Eng/Mobile Riverine 河网、越战沼泽档案、Vauban 攻城、USMC 1933–34 两栖条令、FM 101-5 开阔地评估、热/高原适应 1–2 周与 2.5%/天衰减、Sid Meier 有趣选择、Stormbinders tooltip、Tinto Talks #105/#77），将“特质”统一改为 **军务修正（Army Modifier）**：长期 **常设教范（Doctrine）** + 短期 **临时军况（Condition）**；`Army.traitIds`→`doctrineIds`、`temporaryModifiers`→`conditions`；`ArmyModifierDef` 增 `terrain`（-1 或 0..7）、`treasuryCost`、`minTraining`；`Base/Unit/ArmyModifiers.json` 23 条 = 8 地形×（专精+适应）16 条 + 4 通用教范`（协同/辎重/就粮/疾行，4 选 2）+ 3 通用军况（强行军/士气高涨/营中疫病）。
- **B. 规则/取舍**：教范槽 3（唯一地形专精槽 1）、军况槽 8（唯一地形适应槽 1）；地形专精偏好地形强加成（+20%..+30% 战力）且非偏好地形基础代价；地形适应 14 天、仅偏好地形 +10% 战力、离地形零效果；专精+适应可叠但三项合计 ±40% 封顶（乘区 0.60–1.40）；同 id 刷新取 max 不叠层、逐日到期；成本 120/80/30 与训练门槛 40/30（`TryAcquireDoctrine`/`TryAcquireCondition` 经 `RealmTreasury.TrySpend` 扣款，camp_fever 成本 0 不可主动采购）；新增 `ScoreModifier`/`RecommendDoctrine`/`RecommendCondition`/`Describe`/`GetTerrain*`；`Army.GetTerrainTacticType` 补 `!tile.isLand`→Amphibious、`tile.isRiver`→River（exists 守卫）；`ArmySaveData` 新三数组 + 旧三数组只读回退；不改文化层/质量层，保持层间相乘。
- **C. 验证/文档**：新增 `verifier/v90/ArmyDoctrineCheck`（Debug/Release `ARMY_DOCTRINE_CHECK_OK assertions=654`）；v89 迁移重写为 `ARMY_MODIFIER_CHECK_OK assertions=235`；v86/v87/v88 回归通过；全量 v23–v90 66 验证器×2=132 项 exit=0、A2 `guids=1600` 见 `verifier/runs/v90-runs.log`、`verifier/v90/ACCEPTANCE.md`；EditMode `ArmyModifierRulesTests` 4 用例（未在 Unity 执行）；文档 `docs/plan-v3/D262_ARMY_MODIFIER_SYSTEM.md`、研究笔记 §26。
- **D. 重规划/顺延**：D260/D261 未完成项在 D262 文档 §6 逐项处置：全地形/改名/成本门槛/槽位/地形识别/AI 评分算法/Describe 已完成；UI/本地化/事件军队目标/`AIController` 接线/维护费补员组织恢复/海战/战斗荣誉获取/真实 Unity 验收明确顺延并说明依赖；团营编制按用户要求保持不做。

## D263 地形类别映射、冰冻圈与地质变迁接入（2027-01-02，核心验证通过／全量回归与推送见 runs log）

- **A. 地形/情境重构**：按研究笔记 §27（EU5 地形/冬季/地质与 FM 34-130、NATO STANAG 2515、USGS 冰情等证据），删除 `TerrainTacticType`，新增 `GameEnums.TerrainCategory` 9 类（Plain/Forest/Mountain/River/Wetland/Desert/Hill/Cold/Coast）与 `ArmyModifierContext { Field=0, Fortified=1 }`；绝对化“要塞不是地形”——`TerrainCategoryRules.Classify` 按 不存在→Plain、非陆地→Coast、isRiver→River、内容覆盖 0..8、否则 92 条 `Biomes.json` 群系映射；`IsFortified` 以 `buildingLevels[3]>0` 与 DetectionContactService 同源；92 条群系写入 `terrainCategory`，分布 Plain 21/Forest 10/Mountain 5/River 0/Wetland 9/Desert 11/Hill 6/Cold 7/Coast 23（River 为水文覆盖，无群系直落）。`ArmyModifiers.json` 扩为 27 条：9 地形专精 + 9 地形适应 + 4 通用教范 + 3 通用军况 + 2 攻坚情境；原 `fortress_specialist/fortress_adaptation` 改为 `siege_specialist/siege_adaptation`（terrain=-1、context=Fortified），删 `amphibious_*`，新增 hill/cold/coast 成对条目；地形专精槽 1、地形适应槽 1，攻坚专精占 3 个教范槽之一但不占地形专精槽；`ArmyModifierDef.Resolve(terrain, context, ...)` 与 `ArmyModifierRules` context 重载贯穿 `Army` 战力/速度/补给、`RecommendDoctrine/RecommendCondition/ScoreModifier/Describe`；`Army` 新增 `GetTerrainCategory/GetTerrainContext/GetCurrentTerrain/GetCurrentContext`。
- **B. 冰冻圈与水体**：`CryosphereRules` 纯核心——年温+季节振幅→河流−2.5℃/湖泊−0.5℃/海洋−1.8℃ 冰点→0–1 冰盖（冻结 0.05/日、融解 0.08/日、封冻阈值 0.5）→陆地积雪独立（2℃ 线、<100mm 减半、累积 0.06/日、消融 0.07/日）；年均温>6℃ 海洋强制不封冻；`TileData` 增 `isLake/currentTemp/snowCover01/iceCover01/waterFrozen/seasonalStateInitialized/plateId/plateBoundary`；`PlanetClimateSimulator.UpdateForSeason` 逐季 `ApplySeasonalCryosphere`、`ApplyAnnualClimate` 首次初始化季节状态；`SeaLandGenerator` 用 BFS 判断水体连通组是否触地图边界区分内陆湖 `isLake` 与外部海，水陆切换重置季节字段；`RiverAvulsion` 新河道/断流重置季节状态；`TerrainConditions` 复制冰雪字段，`CrossingMultiplier` 冰面 0.2（湖 0.25）、冻河 0.65；`TransportUnit.MoveSpeedMultiplier` 冰面 0.15；`BarrierSystem` 冻河无路成本 1.15（原 1.5）。
- **C. 地质变迁第一步（P7.5）**：`GeologicalChangeRules` + `GeologicalDynamics.ApplyEpoch` 实现百年纪元陆地高程演化：板块边界抬升 0.0015/百年、侵蚀 0.0007、低地河流沉积 0.0004、高程钳 [0.02,1]、气候脏块阈值 0.0005；只改陆地 elevation 并返回 changedIndices；`PlanetTerrainGenerator` 写 `plateId/plateBoundary`；`GameWorld.Simulation` 注册 `geology.epoch.century`（LongTerm、priority 10，`currentYear>0 && currentYear%100==0`）调用 ApplyEpoch、逐块 `MarkClimateDirty(changed[gi])`、`GeologyEpochCount++` 并入编年史；河流改道对 old/new tile 重置季节状态并 `MarkClimateDirty`。
- **D. 数据/迁移/验证/文档**：`Units.json` 舰船 terrain 7→8（Coast）；`UnitDef/UnitCatalog/UnitCombatRules/GameWorld.Core` 兜底迁移到 `TerrainCategory`；EditMode 更新 `ArmyModifierRulesTests`（5 用例，含攻坚情境）、`UnitCombatRulesTests/UnitContentTests/UnitCultureLinkageTests`；新增 `verifier/v91/TerrainDynamicsCheck`（Debug/Release `TERRAIN_DYNAMICS_CHECK_OK assertions=2493`：9 类/显示名、92 条 Biomes↔C# 映射与分布、Classify 优先级/IsFortified、冰冻点/季节温度/冰盖积雪曲线、百年地质/脏块/ApplyEpoch、全生产脚本旧 `TerrainTacticType` 与旧 id 清零、数据与源码接线）；v86–v90 适配并回归（v90 `815`、v89 `263`、v88 `194`、v87 `290`、v86 `193`）；全量 v23–v91 67 验证器×2=134 项 exit=0、A2 `files=15 asmdefs=19 guids=1604` 见 `verifier/runs/v91-runs.log`、`verifier/v91/ACCEPTANCE.md`；文档 `docs/plan-v3/D263_TERRAIN_CATEGORY_BIOME_MAPPING_CRYO_GEOLOGY.md`、研究笔记 §27、`P7_TIME_SCALE_WORLD_DETAIL_PLAN.md` P7.5 更新。
- **E. 未做/顺延（P7.5 后续）**：海平面变化、板块漂移方向/速度、造山带迁移、长期气候带迁移、解冻滞留损失；`PathfindingSystem.PathTile` 未接 `waterFrozen`（仅 Army→TransportUnit/TerrainConditions/BarrierSystem 接入）；水陆切换后 `currentTemp` 暂为 0 至下一季；`RecalculateDirty` 后既有季节状态可能滞后一季；真实 Unity `COMPILE_OK`/EditMode/PlayMode/整世界存档未执行。

## D264 垂直层世界、地表高度层修正与生成/地质/气候参数基线（规划，2027-01-02）

- **需求/定位**：用户给出 [civ-atlas](https://github.com/guaner-334/civ-atlas) 与 [atlas-forge](https://github.com/UnknownGlyph/atlas-forge) 参考仓库，要求先规划地下层/天空层（各最多 3 层）并处理既有地表高度层问题；地形/群系/地形生成/板块迁移/地形变化参数取国际先进且保证优化；气候季节上日程；定位仍是大战略策略+世界模拟+上帝模拟+模拟经营+RPG 复合体，按模块路由参考（世界生成/气候用地理模拟与两仓库，RPG 继续 CK3/DND/BG3，EU/EU5/Stellaris/Victoria 3/Civ7 补充），批判性借鉴、不照搬。
- **代码盘点（规划依据）**：`PlanetTerrainGenerator.QuantileNormalize` 以 0.5 为海平面阈值并 `LandElevationAboveSea` 折 0..1 给生成期温度；`SeaLandGenerator.RecalculateSingleTile` 之后改成相对阈值有符号 `elevation01`（陆地约 0..0.5、海洋 −1..0），`PlanetClimateSimulator.BuildTerrainArrays` 却直接 `Clamp01(elevation01)` 给 `AnnualClimateModel`（×45℃ 项）；`WorldConfig.lapseRate=6.5` 未接入；`RaiseSelectionCommand` 允许 −1..1；`SphericalVoronoi` 只有 12 板块静态分区无欧拉极/速度；`HydraulicErosion` 为粒子式；长期地质只有 D263 百年标量；`TileData` 为 AoS 且整数组存档。
- **规划内容**：`docs/plan-v3/D264_VERTICAL_LAYERS_HEIGHT_PARAMETER_PLAN.md`：① 高度真值 `surfaceElevationMeters`（海平面 0、与高度图 0–2000m 线性约定对齐）+ `SurfaceHeightModel` 统一投影/温度/坡度/编辑，`elevation01` 降为渲染/旧档兼容坐标，温度改 6.5℃/km；② 地下 3 层（0–200m、200–2000m、2000–10000m，参考 Kola SG-3 12,262m/10km≈180℃）与天空 3 层（0–3km、3–12km、12–50km，参考 NASA/UCAR 大气分层与 Vimont 2020 分层大气），`undergroundLayerCount/skyLayerCount ∈ [0,3]` 默认 0，稀疏分块 `LayerCellData` 不复制 `TileData`，显式 `LayerConnector` 与正交 `LayerContext`；③ 参数基线表：stream power m=0.5、n 可调 0.8–2.6（Braun & Willett 2013 隐式 O(N)、Harel et al. 2016 全球 10Be 离散度；civ-atlas dt=0.9/K=1/m=0.5，atlas-forge m=0.45/iterations=10/strength=0.75）、板块 24 默认（civ-atlas 30/atlas-forge 大陆 3、陆地 0.32–0.33）、欧拉极+2–10 cm/yr 量级+边界类型+岩性、气候常量（1361 W/m²、23.44°、6.5℃/km、atlas-forge 热容/restore 等）、海平面长期情景区间（IPCC AR6 Ch9，2100 0.38–0.77m，2300 SSP5-8.5 1.7–6.8m 无 MICI/上限 16m 低置信）、Köppen/UNEP 标签；④ 性能优化与预算（1024×512 ≤3s、2048×1024 ≤12s、换季 52 万格 ≤50ms、年度 ≤150ms、无每格 GC）；⑤ 分阶段 P0–P6 与未决问题。参考许可：civ-atlas AGPL-3.0 仅思想/参数证据不复制代码，atlas-forge MIT 合规参考；研究笔记 §28。
- **验证/文档**：规划文档无需新验证器；研究笔记 §28 记录两仓库提交（`cc91447`/`ab7ee75`）、许可、关键常量与文献（Beck 2018、Kottek 2006、UNEP/IPCC AR6、North/Coakley、NASA/UCAR、Vimont 2020、Braun & Willett、Harel 2016、Kola SG-3）。
- **未决/顺延**：地下/天空具体内容语义、是否锁定 2000m 上限、板块运动是否局内实时、层气候是否完整模拟等需用户后续拍板；全部实现顺延 P1–P6。

## D265 季节气候系统第一步：月度气候画像、生长季、干旱指数与 Köppen 分类（2027-01-02，核心验证通过／全量回归与推送见 runs log）

- **背景/证据**：按研究笔记 §28 与 D264 规划，气候季节先落可验证第一步。证据：North/Coakley (1979) 与 ESD 2020 季节能量平衡热容/相位；atlas-forge `climate/model.rs` 常量（RESTORE=3.8、OCEAN_HEAT=4.2e6×50、LAND_HEAT=/60、LAKE_HEAT×0.3、MIXING=6、EVAPORATION=2.6、RAIN_RATE=0.45、BELT_FOLLOWS=0.5、BELT_WIDTH=0.23、STORMS=0.45、STORMS_AT=1.73、RECYCLING=0.17、EDDY=3.4e5、THERMAL_WIND=1.05、HARMONICS=5）；civ-atlas `climate.ts` 季节振幅 0.22/0.08、风带位移 6°、ORO=0.00018、RECYCLE=0.7；Beck et al. 2018 更新 Köppen（C/D 0℃ 界，31 类）；Kottek et al. 2006 旧版；UNEP (1992) AI 阈值 0.05/0.20/0.50/0.65（IPCC AR6 WG2 CCP3 同值）；Holdridge PET=clamp(T,0,30)×50mm。
- **A. 核心规则**：新增 `MyriadCreation.Core.Data.SeasonalClimateRules`（无 Unity、无随机、无分配；`.meta` guid `d265a1b2c3d44e5f8a9b0c1d2e3f4a01`）：12 月温度单正弦年循环（振幅 `(1.5+18×|lat|/90)×scale`，内陆 1.15/海岸 0.68/海洋 0.51；相位滞后内陆 25 日/海岸 35 日/海洋 55 日；北夏至 0.4712、南加半年；年均守恒）；12 月降水按气候型分配（热带季风/地中海冬雨/内陆对流/近均匀，权重下限 0.05，总和=年降水）；`GrowingSeasonDays`（≥5℃，365 天前 5 月各 31 天，支持自定义 10℃ 阈值）、`WarmMonthCount`（严格 >10℃）、`AridityIndex`（P/PET）、`ClassifyAridity`（5 级）、`ClassifyKoppen`（31 类，E→B→A→C/D，null/短数组回退 EF，负降水按 0）。
- **B. 枚举/数据/集成**：`GameEnums` 增 `KoppenClimate` 31 项与 `AridityZone` 5 项；`TileData` 增 `seasonalPrecipMm/seasonalAridityIndex/aridityIndex/growingSeasonDays/koppenClimate/seasonalClimateInitialized`；`PlanetClimateSimulator` 增 2 个长度 12 的复用缓冲 `_monthlyTempBuffer/_monthlyPrecipBuffer`，`BuildSeasonalClimatology` 写生长季/年 AI/Köppen，`ApplyAnnualClimate` 调用，`UpdateForSeason` 逐格 `ApplySeasonalClimate` 写当季降水/AI 并对 `!seasonalClimateInitialized` 旧档惰性补齐；不改写 `annualTemp/annualPrecipMm/biome/fertility/npp/frostFreeDays/accumulatedTemp` 与既有 `CryosphereRules` 公式。
- **C. 验证/文档**：新增 `verifier/v92/SeasonalClimateCheck.csproj` + `Program.cs`（Debug/Release `SEASONAL_CLIMATE_CHECK_OK assertions=2623`：31 类逐类断言、10 组边界、南半球镜像、150 组降水守恒、温度 17 组、生长季/AI 边界、TileData 默认值、源码接线含 2 个复用缓冲）；`verifier/v23..v43` 19 个 `Stubs.cs` 补 `TileData` 新字段与 `GameEnums.KoppenClimate` stub；新增 EditMode `SeasonalClimateRulesTests.cs`（5 用例，未在 Unity 执行）+ `.meta`；全量 v23–v92 68 个 flat 验证器×Debug/Release=136 项 exit=0、A2 `files=15 asmdefs=19 guids=1606` 见 `verifier/runs/v92-runs.log`、`verifier/v92/ACCEPTANCE.md`；文档 `docs/plan-v3/D265_SEASONAL_CLIMATE_SYSTEM.md`、研究笔记 §28、D264/D265 文档与索引更新。
- **D. 未做/顺延**：非完整 2D 能量平衡/水汽收支 GCM；月度降水为气候型近似；`UpdateForSeason` 仍用 Repeat(season,4) 与可配置 `Calendar.seasons` 未统一；农业/物候/UI/RPG 消费端未接；月度场不落盘，新增 `TileData` 字段约增 20–24 字节/格（D264 已列 AoS/分块优化）；v8/v15 旧嵌套验证器不在 flat 回归集且已因 D263 脱节，P1 统一迁移；真实 Unity 编译/EditMode/PlayMode/整世界存档未执行。

## D266 控制台系统：纯核心分派框架、权限/补全/历史与分阶段命令规划（2027-01-02，核心验证通过／未验收）

- **需求与定位**：用户提出“我们要搞控制台”。定位为单机沙盒/开发调试用的游戏内文本控制台，不是 OS 终端、不是任意脚本执行器；服务大战略/世界模拟/上帝模拟/模拟经营/RPG 五类调试与上帝编辑。
- **参考与批判性借鉴**：CK3 Wiki（debug 模式默认关闭、非铁人+debug 键位开启、上下历史、Tab 补全、`help`/`clear`/`script_docs`、控制台禁用成就；Dev Diary #87 的别名/命名空间/批量调试命令）、HOI4 Wiki（非铁人/`-debug`、当前选中 scope、变量/flag/trigger/effect 求值）、Quake 官方 TECHINFO.TXT 与 CPMA 指南/QuakeSpasm（命令+cvar、历史、Tab 补全、`cmdlist`/`cvarlist` 搜索）。**拒绝** CK3 式任意脚本 `effect = { ... }` 求值；Myriad 只注册类型化处理器，写操作必须走既有服务/命令总线并标 dirty。证据见研究笔记 §29。
- **架构**：`Core.Contracts.Console` 纯核心（无 Unity/IO/Reflection）实现 `ConsoleTokenizer`（2048 字符/64 词元、双引号与 `\"`/`\\` 转义、稳定错误码）、`ConsoleCommandRegistry`（名称/别名原子注册、`?` 别名、排序副本、注销）、`ConsoleCommandDispatcher`（权限 flags `RequiresWorld/RequiresCheats/RequiresDeveloper/Hidden`、参数数、异常隔离、未知命令编辑距离建议、命令与参数补全）、`ConsoleHistory`（环形、忽略空白/连续重复）、`ConsoleSession`（转录容量、history/clear/exit 元命令）、`ConsoleBuiltInCommands`（help/commands/echo/version）与 `ConsoleCall/ConsoleCommandResult/ConsoleExecutionContext/ConsoleCommandDefinition` 契约。
- **权限策略（P1 接 App/开局设置）**：`consoleEnabled` 默认 true；`allowCheats` 默认 Custom/Sandbox true、Standard/挑战预设 false；`IsDeveloper` 与 `CheatsEnabled` 分离（调试命令不要求作弊）；计划每世界 `consoleCheatsUsed` 记录作弊供未来成就/铁人拦截；历史/转录不落盘。
- **验证/文档**：新增 `verifier/v93/ConsoleCoreCheck.csproj` + `Program.cs`（Debug/Release `CONSOLE_CORE_CHECK_OK assertions=310`：分词器/注册表/分派器/补全/历史/会话/内置命令/确定性/源码无 Unity/IO/反射与 meta GUID 唯一）；新增 EditMode `ConsoleCoreTests.cs`（6 用例，未在 Unity 执行）+ `.meta`；全量 69 个 flat 验证器×Debug/Release=138 项 exit=0、A2 `files=15 asmdefs=19 guids=1621` 见 `verifier/runs/v93-runs.log`；文档 `docs/plan-v3/D266_CONSOLE_SYSTEM.md`、研究笔记 §29、D264 决策补充与索引条目；v93 验收见 `verifier/v93/ACCEPTANCE.md`。
- **D264 决策补充（用户 2027-01-02 拍板）**：地下层=通道+大型空洞（`CavernNode`+`TunnelEdge` 稀疏图/实体）；天空层=浮空岛为主（`FloatingIsland`），飞行物/航线为高级选项（`skyFlyingObjectsEnabled` 默认 false）；垂直高度分布由世界参数推导（`VerticalScaleProfile`：`subsurfaceDepthMeters = clamp(5×maxLandElevationMeters,4000,20000)`，默认 10000m → U1 0–200m/U2 200–2000m/U3 2000–10000m；`skyTopMeters = clamp(6×atmosphereScaleHeightMeters,12000,60000)`，默认 48000m → S1 0–3km/S2 3–12km/S3 12–48km）；地质演化默认 `Epoch` 低频步进，开局可选 `Static/Dynamic`（Dynamic 小图实验）；开局设置字段加入 `NewGameRequestDto/WorldSetupOptions` 规划（`verticalPreset/undergroundLayerCount/skyLayerCount/floatingIslandsEnabled/skyFlyingObjectsEnabled/geologyEvolutionMode/verticalScaleMode/maxLandElevationMeters/maxOceanDepthMeters/atmosphereScaleHeightMeters/geothermalGradientCPerKm`）；详见 D264 §4.5、§5.5、§8。
- **未做/顺延**：App.Contracts `IConsoleService` + App `ConsoleService` + `UI/Panels/ConsolePanel.cs` + 快捷键/入口；开局控制台字段 UI 接线；具体只读诊断/上帝编辑/垂直层/模拟调试/Mod 命令；cvar 存储、`script_docs`、`run_script` 批量、Mod 命令注册；真实 Unity 编译/PlayMode/存档往返验收。
