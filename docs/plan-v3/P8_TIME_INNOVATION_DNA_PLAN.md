# P8 时间、城市周期、革新与 DNA 物种计划

> 用户口径（2026-11-14）：
> 1. 不要硬写“200 年建国”；先重新规划时间尺度：一天多少 tick、自转/公转周期参数。
> 2. 以人类为基准，智慧物种有较大种群后约 **5000–7000 年**出现最早城市，是更合理的量级（用户自己也不确定，需作为可调默认值而非历史定律）。
> 3. 革新是当前最大瓶颈：数量不足、研究机制没跑通；法律/法令等系统都靠革新才进入可选列表。
> 4. “社会实践总和/经验累计”机制要重做：不同革新需求不同，最低要求约 50%；灵感基础概率低，除非研究者是天才；每条社会实践经验怎么算要定清楚。
> 5. DNA 要加速：更细致的 DNA、与环境耦合、遗传变异、物种演化、适者生存。
> 6. 仓储设施建筑单独做：粮仓/金库等提供容量，设施可升级、消耗材料，配方表要设计。
> 7. 以上与现有 P7.1（革新/法令）、P7.5（长期气候）、P7.6（仓储设施）合并规划；先读代码再动手。

---

## 0. 已核实的代码事实（2026-11-14）

| 项 | 现状 | 位置 |
|---|---|---|
| 时间步 | `tickInterval=1s`、`daysPerTick=1`；1x 下 1 秒=1 游戏日，30x 下 1 秒=30 日 | `GameWorld.Core.cs:73/75`、`GameWorld.Simulation.cs:425-433` |
| 日/年 | 硬编码 365；`currentDay` 回绕到 1；全工程 47 处 `365` | 同上，`OfficeSystem`、`LawEffectRuntime`、`WarRules` 等 |
| 季节 | 每 91 天换季（`(day-1)/91`） | `GameWorld.Simulation.cs:433` |
| 倍速 | `GameSpeedScale` 五档 1/2/5/10/30，上限 30 | `App.Contracts/GameSpeedScale.cs` |
| 建国 | 聚落 ≥200 年、人口 ≥800、开发 ≥15、180 天口粮 | `StateFormationSystem.cs` |
| 聚落生成 | 世界开局即生成村庄/城市，聚落从第 0 年存在 | `AnchorGenerator` |
| 革新内容 | 186 条；era 0–5；researchCost 20–1500（均值 318） | `Innovations.json` |
| 政权研究 | 每日 `researchRate` 加到 `researchCost`，到点完成；无实践门槛、无灵感门槛 | `InnovationTree.DailyTick`、`InnovationResearchSchedule` |
| 个人实践 | `PracticeRecordedEvent` 只由建造（2 处）与战斗（1 处）发布；`Learn/SetMastery` 零调用者 → 个人熟练度恒 0 | `ResearchPlanSystem`、`InnovationKnowledgeSystem` |
| 实践驱动模型 | `MonthlyTickProgress` 整段未接线，只有 legacy 研究点路径在跑 | `InnovationTree.cs:798` |
| 解锁引用 | `unlockRefs` 120 条引用，运行时 0 消费者 | `InnovationDef.cs:72` |
| 法律门槛 | 50 条法律/12 组，仅 19 条由 10 个革新 id 把关；门槛链已存在 | `LawAndDecreeSystem.CanEnactLaw`、`Laws.json` |
| 革新 UI | `IInnovationQuery` 已备好，UI 消费 0 | `Assets/UI` |
| 建筑 | `BuildingDef` 只有 id/名称/类别/等级/造价/材料/工期/维护；无“仓储种类/容量/升级/革新门槛” | `BuildingDef.cs` |
| 仓储 | `UpdateStorageCapacities` 只读 `buildingLevels[0]`，容量 = 10000×(1+等级×0.1) | `EconomyManager.cs:113` |
| 仓储概念 | 已有粮仓建筑（102）与 `DistrictEffects.foodStorage`，但没接到经济容量 | `BuildingSystem.cs:48`、`CityDistrictSystem` |
| DNA | 有完整基因组/等位基因/遗传/表型/杂交引擎；目前只服务**角色个体** | `Simulation.Genetics/*`、`CharacterManager` |
| 物种 | `Species.json` 3 个物种（人/瓦伊凡/地龙）；`RaceData.speciesId` 指向物种 | `RaceData.cs:78` |
| 种群基因 | `PopulationBlock` 只有 `raceId`，没有等位基因频率/基因分布 | `PopulationBlock.cs` |
| 生态 | `Species.json`（生态）已有承载/食性/体型，但与遗传物种表是两套 | `EcologySpeciesCatalog` |

---

## 1. 目标与总原则

1. **时间是可配置的物理量，不是散落的 365**：日长（自转）、年长（公转）、季节、tick/日全部进 `GameCalendar`，其他系统只读它。
2. **5000–7000 年是“涌现结果的校准带”，不是时间门禁**：游戏里不设“满 5000 年才允许建城”的开关；城市由人口、粮食、开发、革新、疾病等机制自然涌现。若默认世界的第一座城市明显偏离这个量级，调机制参数（农业产出、人口增长、实践累积、革新成本），不调时间门槛。
3. **革新由“社会实践”驱动，而不是每天自动加点**：实践是主路径，研究是组织化加速，灵感是稀有事件。
4. **个人与政权双层**：个人有熟练度/实践/灵感；政权有实践池、研究项目、掌握度。法律/建筑/配方/宗教只认政权掌握度。
5. **DNA 从角色层扩展到种群层**：等位基因频率、选择、突变、基因流、物种分化；环境是选择压力。
6. **仓储设施化**：容量由设施与等级决定，设施升级消耗材料，材料走现有配方链。
7. **每一步先读代码、加测试、build 全绿、提交推送**；不改与目标无关的系统。

---

## 2. 阶段

### P8.0 历法与时间尺度（前置，所有后续按它验收）

**设计**

- 新增 `GameCalendar`（Core 或 Simulation.State）：
  - `hoursPerDay`（自转，默认 24；仅显示与昼夜/潮汐，不增加模拟 tick）
  - `daysPerYear`（公转，默认 365）
  - `seasons`（默认 4；季节边界按 `daysPerYear/seasons` 计算，不再写死 91）
  - `ticksPerDay`（默认 1；一天一个模拟 tick。除非战斗/天气需要，不引入亚日 tick）
  - `daysPerTick`（每个模拟 tick 推进多少游戏日，默认 1）
  - `absoluteDay` / `year` / `dayOfYear` / `hourOfDay` 统一换算
- 速度语义改为**游戏日/现实秒**：1/2/5/10/30 由 `daysPerSecond` 决定；实现上可以是 `ticksPerSecond × daysPerTick`，但 UI 仍显示 1x–30x。
- **史前快进**：无政权时允许 `daysPerTick>1`（如 30/90/365），调度器按“累计天数区间”判定 cadence，而不是 `day % interval == 0`，避免跳日漏掉月度/年度系统。
- 全工程替换裸 `365`：`OfficeSystem`、`LawEffectRuntime`、`WarRules`、`RegimeChangeDynamics`、`SettlementEvolutionSystem`、`StateFormationSystem`、`CharacterManager` 等 47 处改为 `calendar.DaysPerYear` 或 `calendar.AbsoluteDay`。
- 季节/气候/灾害/疾病/经济全部读 `daysPerTick` 与 `calendar`，不再假设 365。

**验收**

- 同一 seed、同一配置下，`daysPerYear=365` 与 `daysPerYear=360` 两套世界都能跑 100 年，无“第 365 天特判”遗漏。
- 调度器在 `daysPerTick=30/90` 下仍能每年触发年度系统、每季触发季节系统（用区间判定）。
- 1x 与 30x 下，同一段游戏时间的模拟结果在允许误差内一致（确定性测试只比较聚合量，不比较并发事件顺序）。
- 五档速度 UI 标签与 `daysPerSecond` 一致。

**不做**：亚日 tick、实时昼夜光照、行星轨道可视化。

### P8.1 城市与政权的“长周期”时间线

**设计**

- 世界开局不是“已有城市”，而是**聚落谱系**：营地/村落 → 村镇 → 城市。开局生成的村庄保留，但“城市”是运行时事件。
- 城市形态在既有 `SettlementEvolutionSystem` 内完善（不另开新系统）：营地/村镇 → 城市是演化链的一段。
  - 城市门槛只由机制决定：人口、开发、粮食剩余、建筑/设施、市场与分工；**不读“世界年龄/聚落年龄”作为开关**。
  - 聚落有真实的 `foundingTick`（营地演化/新定居点），城市是运行时事件，不是开局生成。
  - 政权形成同样只看机制条件（城市、人口、分工、剩余、行政/文字革新），不设固定年份。
  - 默认世界的人类基准**校准目标**：第一座城市约 5000–7000 年（可被物种寿命/繁殖率/环境改变），作为验收带，不是配置常量。
- `StateFormationSystem` 去掉“聚落 ≥200 年”的硬年龄门；改为城市形态 + 人口/开发/仓储剩余，不读任何年龄。
- 城市出现必须写编年史与 UI 事件（“第一座城市”），便于观测与验收。

**验收**

- 默认自然世界：第一座城市落在约 5000–7000 年（人类基准校准带）；不把任何年份写成硬门禁。
- 改变物种参数（寿命/繁殖率/环境）会移动这个区间；沙盒/剧本可更快或更慢。
- 220 年长跑不再作为 P8 的验收；改为“长周期涌现”长跑（测试中压缩 `daysPerTick`），记录城市/政权出现年份。

### P8.2 革新车新机制（社会实践 / 灵感 / 掌握）

**设计**

1. **社会实践池（realm-level）**
   - `SocialPracticePool` 按 `innovationId`（或领域+具体条目）累计“实践经验”。
   - 来源与权重（可配置）：
     - 农业生产：产出 × 品质 × 规模（对数压缩）
     - 手工/建筑：建筑等级、配方产量、材料难度
     - 战争：战役规模、攻城、伤亡（经验来自组织与后勤）
     - 行政：法律推行、官职任命、税收、普查
     - 贸易：路线、商队、港口
     - 文化/信仰：学者、寺院、仪式、教育
   - 每条经验 = `baseWeight × scale^0.5 × qualityFactor × durationDays`；上限/衰减按领域设，避免大帝国自动全知。
2. **每条革新的实践需求**
   - `InnovationDef` 增加：`practiceRequirement`（默认 `researchCost × 0.5`）、`inspirationWeight`、`requiredRealmMastery`。
   - **最低 50% 规则**：政权实践池未达到 `practiceRequirement × 0.5` 时，不能正式立项研究；达到 50% 后可以研究，但剩余进度仍受实践/学者限制。
3. **个人层**
   - 角色有 `mastery 0–3`、`practice`、`scholarship/talent`。
   - 灵感/突破：基础概率很低（`0.0005/日` 量级），受实践相关性、学者属性、天才特质、机构（学宫/寺院/工坊）影响；上限 `0.03/日`。
   - 突破产生“研究计划”（个人发现 → 政权验证），不是直接解锁。
   - `Learn/SetMastery` 必须接线：从已完成革新、师承、机构学习中获得熟练度。
4. **政权掌握**
   - `RealmMastery` = 政权内角色熟练度的加权聚合（官员/学者/工匠）。
   - 法律、建筑、配方、宗教、装备的门槛从“已解锁”改为“已掌握（mastery ≥1）”；未掌握时显示“已知未掌握”。
5. **内容与接线**
   - 扩到覆盖矩阵：农业/畜牧/渔业/采矿/冶金/工艺/建筑/运输/军事/行政/法律/财政/文字/宗教/医学/天文/生态，每域至少 8–15 条，目标 300+ 条。
   - `unlockRefs` 全部接线：法律/法令、建筑、配方、装备、宗教、兵种、行政容量。
   - 50 条法律逐条补 `requiredInnovationIds`（当前仅 19 条）。
   - `MonthlyTickProgress` 要么替换为新的实践池结算，要么删除，不能留空转。
6. **UI**
   - 革新面板：当前研究、实践进度、可发现、已知未掌握、灵感事件；玩家可立项/换项/取消。
   - 读模型 `IInnovationQuery` 接线。

**验收**

- 无实践 → 不能研究；实践达 50% → 可立项；完成研究 → 政权掌握 → 法律/建筑/配方出现在可选列表。
- 个人熟练度可增长；167 条带前置革新不再对所有人恒不可发现。
- 天才角色灵感概率显著高于普通人；基础概率仍然低。
- 法律可选列表随革新/掌握变化（UI 与读模型测试）。

### P8.3 DNA、物种与自然选择

**设计**

1. **种群基因层**
   - 新增 `PopulationGenetics`：每地块/种族/物种的等位基因频率表（按 locus），与 `PopulationBlock` 关联（可用 `raceId + tileIndex` 键）。
   - 角色个体仍用 `GenomeInstance`；种群频率可由个体汇总，也可独立演化。
2. **选择与突变**
   - 每代（按物种 `lifespanYears`/`generationYears`）计算环境适应度：温度、湿度、营养、疾病、劳动/战争压力。
   - 适应度差 → 等位基因频率偏移；突变率按 locus；基因流来自迁移/征服/通婚。
   - 表型影响：体型、寿命、繁殖率、抗病、耐寒/耐热、劳动力、军事。
3. **物种分化**
   - 地理隔离 + 遗传距离 + 生殖隔离阈值 → 新 `SpeciesDef`/`RaceData`（运行时生成，入档）。
   - 杂交：`GeneticCompatibility`/`HybridizationResult` 接线；可育/不育按隔离等级。
4. **与生态/人口耦合**
   - 承载力和人口增长读表型（体型/食性/耐候），不只读 `RaceData` 常数。
   - 灭绝/迁徙/疾病作为选择压力。
5. **内容**
   - 扩充 `Genomes.json`（人/瓦伊凡/地龙已具雏形），补皮肤/角/翼/体型/代谢/抗性 locus；`DnaDefs.json` 补天赋/缺陷与环境响应。

**验收**

- 同一物种在寒冷/干旱环境 1000+ 年后，等位基因频率显著偏移（可复现、可解释）。
- 隔离种群达到阈值后产生新物种；杂交可育性符合隔离等级。
- 物种表型影响人口/承载/疾病，不只做展示。
- 存档往返：种群频率、物种、角色基因组不丢。

### P8.4 仓储设施与升级（P7.6 合并）

**设计**

- `BuildingDef` 扩展：`storageKind`（Food/Salt/Treasury/Goods）、`capacityPerTier`、`requiredInnovation`、`requiredMastery`、`upgradeFrom`、`upgradeMaterials`、`upgradeDays`。
- `EconomyManager.UpdateStorageCapacities` 改为读取地区内设施（按种类）汇总，不再 `buildingLevels[0]`。
- 新建/升级走 `ConstructionPlanSystem`（当前空转）→ 消耗材料/工时；材料走 `GoodsRecipe`，配方校验 `requiredBuilding` 与革新。
- 粮仓/盐仓/金库/货栈分级；无设施只有小型临时堆场。
- 贸易/征税/饥荒判定都读实际容量。

**验收**

- 新地区默认只有小货栈；建粮仓后粮食容量上升；升级消耗真实材料且可失败/可回退。
- 无粮仓地区不能无限囤粮；贸易目的地容量按设施计算。

### P8.5 观测、UI 与长跑验收

- 新增“历史年表”视图：城市出现、政权形成、重大革新、物种分化。
- 长跑：默认世界 7000 年（测试压缩 tick），检查城市窗口、政权、革新、物种四项。
- 性能：`daysPerTick>1`、30x/快进下的事件队列/调度预算不爆；预加载计划覆盖新内容表。

---

## 3. 顺序与依赖

1. **P8.0 历法**（前置；P8.1/P8.2/P8.3 都读它）。
2. **P8.1 城市时间线**（依赖 P8.0；可先用配置验证窗口）。
3. **P8.2 革新车**（依赖 P8.0 的年度/实践结算；与 P8.1 并行做数据与机制）。
4. **P8.3 DNA/物种**（可与 P8.2 并行读资料；运行时依赖人口/生态接口）。
5. **P8.4 仓储设施**（依赖 P8.2 的革新掌握与配方校验）。
6. **P8.5 观测/长跑**（最后）。

并行约束：P8.2 与 P8.3 改不同文件域，可并行；P8.4 等 P8.2 的 `requiredMastery` 接口；P8.1 的窗口测试依赖 P8.0。

---

## 4. 非目标

- 不做亚日 tick、实时轨道力学、完整流体气候。
- 不把 5000–7000 年写成历史定律；它是人类基准的默认值，可按物种/剧本覆盖。
- 不在 P8 重做整个法律内容；只补革新门槛与掌握判定。
- 不在 P8.3 做逐个体全基因组模拟（种群频率 + 角色个体两层即可）。

---

## 5. 风险与待查

1. **5000–7000 年的依据**：需查考古/人类学资料（最早
城市、农业起源、定居）确认量级；用户已说明不确定，先作为可调默认值。
2. **性能**：5000 年 × 365 天 ≈ 182.5 万日；必须用 `daysPerTick` 批处理与年度/十年聚合，否则无法在可接受时间跑完。
3. **调度 cadence**：当前 `day % 30 == 0` 在跳日时会漏；P8.0 必须改为区间判定。
4. **革新数量**：300+ 条是新内容量，需要覆盖矩阵与资料检索；不能只加 id 不加消费者。
5. **DNA 与现有 RaceData**：物种/种族/生态物种三套表要合并口径，避免“同一个物种三种写法”。
6. **存档**：种群频率、物种、实践池、掌握度、日历都要入档；当前 Plan/AI/调度器不入档的欠账一并处理。


---

## 6. 文献依据（用于量级校准，不作为历史定律）

> 说明：下列数字是**人类基准的考古学量级**，不是“所有智慧物种必经阶段”。城市/国家/农业的定义本身有争议，年代随发掘与测年更新；我们只用它校准“默认世界的涌现结果应该落在什么数量级”，不把任何年份写成硬门禁。引用量为 OpenAlex（2026-11-14 查询）口径，仅作“高被引”参考，不等于质量裁决。

### 6.1 农业、定居与最早城市

| 文献 | 年份/引用 | 支持的命题 |
|---|---|---|
| Zeder, *The Origins of Agriculture in the Near East* (Current Anthropology) DOI 10.1086/659307 | 2011 / 622 | 近东农业起源约 1 万年前；植物与动物驯化时间差比旧观点小；起源是过程而非单点事件 |
| Fuller & Willcox, *Cultivation and domestication had multiple origins* (World Archaeology) DOI 10.1080/00438243.2011.624747 | 2011 / 275 | 驯化有多个并行中心，反对单一“核心区”线性扩散 |
| Kuijt & Goring-Morris, *Foraging, Farming, and Social Complexity in the Pre-Pottery Neolithic of the Southern Levant* (J. World Prehistory) DOI 10.1023/a:1022973114090 | 2002 / 396 | PPNA 已有大型定居、 communal 建筑与社会复杂度，但不等同城市 |
| Çatalhöyük 牙科表型研究（AJPA）DOI 10.1002/ajpa.21520 | 2011 / 145 | 该巨型聚落约 **7400–5600 cal BC**（新石器大型定居，常被称“原始城市”，非行政城市） |
| Rothman (ed.), *Uruk Mesopotamia & Its Neighbours* | 2001 / 57 | 美索不达米亚城市与国家形成集中在**公元前第五千年末至第四千年**；区域差异大 |
| Lawrence, Philip & de Gruchy, *Climate change and early urbanism in Southwest Asia: A review* (WIREs Climate Change) DOI 10.1002/wcc.741 | 2021 / 32 | 新月沃地最早城市约 **6500–4000 BP**（约公元前 4500–2000 年）；气候/环境是重要但不是唯一变量 |
| Yoffee, *Myths of the Archaic State* (Cambridge) DOI 10.1017/cbo9780511489662 | 2005 / 526 | 批判“村落→城市→国家”单线演化；最早城市/国家形态高度多样 |
| Trigger, *Understanding Early Civilizations* (Cambridge) DOI 10.1017/cbo9780511840630 | 2003 / 681 | 七大早期文明的比较研究：相似与差异并存，不能用单一模板 |
| Smith, *Form and Meaning in the Earliest Cities* (J. Urban History) DOI 10.1177/1538513206293713 | 2007 / 388 | 最早城市的规划/形态多样，不能只用“有无城墙/市场”判定 |
| Childe, *The Urban Revolution* (1950)；其史学回顾 DOI 10.3828/tpr.80.1.2a | 1950 / 回顾 138 | “城市革命”作为分析框架；具体十项标准已被后续研究修正 |

**量级结论（带不确定性）**：
- 从近东农业起源（约 9500–10000 BP）到最早城市（约 4500–4000 BC）约 **5000–6000 年**；这与用户提的 5000–7000 年量级相符。
- 若从 Çatalhöyük 这类大型定居（约 7400 BC）算起，到 Uruk 城市约 **3400 年**；所以“5000–7000 年”依赖于“从什么算起”（大型定居？农业？还是智慧物种出现？）。
- 因此 P8.1 把它作为**涌现结果的校准带**：默认世界第一座城市应落在数千年级别；具体起点由模型里的定居/农业/人口机制决定，不写死年份。

### 6.2 社会实践、累积文化与扩散

| 文献 | 年份/引用 | 用途 |
|---|---|---|
| Reckwitz, *Toward a Theory of Social Practices* (European Journal of Social Theory) DOI 10.1177/13684310222225432 | 2002 / 6091 | “实践”是身体化、物质化、由共享理解维系的 routinized 行为；支持把实践经验做成可累积、可传播、依附机构/日常的机制，而不是抽象点数 |
| Henrich, *Demography and Cultural Evolution: ... The Tasmanian Case* (American Antiquity) DOI 10.2307/4128416 | 2004 / 1096 | 人口规模/连通性影响累积文化的保存与丢失；支持“实践池随人口与交流规模缩放，但会衰减” |
| Vaesen, *Cumulative Cultural Evolution and Demography* (PLoS ONE) DOI 10.1371/journal.pone.0040989 | 2012 / 64 | 对 Henrich 模型的检验与批评：人口效应不是必然；支持“不要让人口自动等于革新” |
| Rogers, *Diffusion of Innovations* | 2003 / 20k+ | 革新传播的 S 曲线、采用者差异；支持“革新需要传播链，不是全国同日解锁” |

### 6.3 对 P8.2 的直接含义

1. **实践不是点数，是有载体的行为**：建筑/工坊/田地/仪式/行政日常产生经验；没有相应设施与人群，经验不该增长。
2. **人口与连通性影响保存**：小孤立种群会丢失技术（Henrich），但人口不是自动加速器（Vaesen）；要有“实践池衰减/失传”机制。
3. **扩散有门槛与滞后**：革新先在少数人/中心出现，再沿贸易/行政/信仰网络扩散（Rogers）；不能政权一研究完就全国生效。
4. **50% 实践门槛是设计选择，不是历史定律**：用“至少一半经验来自实践”保证革新不是纯灵感；数值可调，需在文档里标明。

### 6.4 仍不确定、需要下一轮核实的问题

- “城市”的判定：人口规模、密度、行政功能、手工业专业化、仓储/税收，哪几项是必需？不同文献差异很大（Yoffee、Smith、Trigger）。
- 中国、南亚、中美洲、西非的城市化时间与形态；目前表以近东为主，不能当全球模板。
- 从“大型定居”到“城市”的因果：人口压力、灌溉、贸易、战争、宗教/仪式、气候，各文献权重不同；游戏应做成多因素而非单因子。
- 社会实践的量化：Reckwitz 是理论，不是可计算模型；把“实践”转成游戏数值是我们的设计构造，需在文档中明确是隐喻/近似。


---

## 7. P8.0 实施记录（2026-11-14）

- `GameCalendar`（Core.Data）落地：`hoursPerDay/daysPerYear/seasons/ticksPerDay/daysPerTick` 与换算方法；`WorldSetupOptions.calendar` 是两个可调世界参数（自转/公转）的入口，新局克隆到 `GameWorld.calendar`。
- 自转影响昼夜温差：`DiurnalRangeFactor = sqrt(24/hoursPerDay)`，由 `PlanetClimateSimulator` 读取；公转影响年长/季长与所有按年系统。完整气候/生态耦合留 P8.3。
- 五档速度语义写进 `GameSpeedScale` 注释：1/2/5/10/30 = 游戏日/现实秒；史前跨度用 `daysPerTick` 批处理。
- 调度器：`elapsedDays` 区间累计 + 首次相位 `(day-1)%interval`；`LongTerm` 读 `DaysPerYear`。
- 修复“时间双推进”：`GameTick`/`RunDiagnosticDays` 不再直接 `AdvanceTime()`，只由 `simulation.time.daily` 推进。
- 运行时 365/91 收口：17 个文件改用 `calendar` 或 `GameCalendar.Default*`；grep 只剩日历自身。
- 测试：`GameCalendarTests`、`SimulationSchedulerCadenceTests`、`CalendarIntegrationTests`（含 365/360 各 100 年 Explicit）。
- 验证：`EXIT=0`、1035 例、1026 通过、0 失败；双历法 100 年回归 81.1s。
- 下一步：P8.1 取消年份门禁，改为机制涌现；用文献校准带观测第一座城市出现的年份。

---

## 8. P8.1 实施记录（2026-11-14）

- 城市形态在既有 `SettlementEvolutionSystem.TryUrbanize` 内实现，不另开系统：人口 ≥1200、开发 ≥20、有市场、营建就绪、地区可食库存 ≥人口×180 天口粮；成立写编年史并记录 `FirstCityYear`。
- `StateFormationSystem` 删除 200 年年龄门，只保留城市形态 + 人口 ≥800 + 开发 ≥15 + 180 天口粮；`StateFormationHost` 记录 `FirstRealmYear`。
- `AnchorGenerator` 的省中心/港口改回村镇：城市必须运行时涌现，生成期不再预置。
- `EconomyManager.DailyTick(days)` 按天数缩放产出/消费/腐损；`EconomySchedule` 传 `context.deltaDays`；贸易发车/商队移动仍按 tick（已知近似）。
- `RunDiagnosticDays(n)` 语义修正为“恰好 n 天”，`daysPerTick` 由内部折算。
- 观测测试：`NaturalLongRun_ObservesFirstCityAndRealmYears`（Explicit，48×24、seed 4242、`daysPerTick=30`、窗口 7000 年）。
- 观测结果：`firstCity=109`、`firstRealm=109`。这是“开局即为有市场的定居村镇”的机制结果，不是年份门禁；5000–7000 年校准带对应“从采集基线到城市”，本作尚未从采集基线开局。
- 保留的欠账：市场只有生成期置位、无运行时涌现；开局初始开发度仍是生成常量；把开局改为营地/游群基线是下一轮校准的正路。

### D174 后续收口（2026-12-06）

- 运行时市场涌现已接入 `EconomyManager.CreditSettlementTrade`：未毁灭聚落人口 ≥50 且实际接收入库货物价值 >0 时，调用 World 侧 `SettlementMarketEmergence.TryForm`；人口、真实成交缺一不可，不读年份或随机概率。
- 形成市场同时建立既有 `SettlementMarket`，已有实例与库存不替换；旧档缺失市场对象会在下一次真实成交修复。新增 4 例 EditMode 测试源码，独立真实源码与接线检查 `MARKET_EMERGENCE_CORE_CHECK_OK assertions=16 wiring=1`。
- 开局初始开发度常量与采集基线仍是独立欠账；本项不冒充从游群到城市的完整校准，也没有真实 Unity/Test Runner 结果。

### D177 后续收口（2026-12-06）

- 默认自然局已启用可演化 `CampType.Forager` 采集营地，成熟沙盒保持原村镇与生产聚落；候选复用原选址和人口管线，经既有 CampManager 落地，不新增平行游群体系。
- 省中心、港口与额外聚落的初始开发度由实际人口和选址土地准备推导。自然候选不预置市场、港口、堡垒、农场或庄园，数量裁减与营地转移都会清理对应候选人口块，避免人口双写。
- 植物采集受剩余植被与仓储约束，耗尽后不得按 NPP 当场重置；采集营地沿用狩猎、捕鱼、实体补给、永久度和聚落演化链。普通营地农业逻辑保持不变。
- verifier v3 直接真实源码检查通过 `FORAGER_CAMP_CORE_CHECK_OK assertions=2214` 与 `FORAGER_GENERATION_CORE_CHECK_OK assertions=42 wiring=7`；新增 Unity 测试源码仍未由 Test Runner 执行。
- verifier v4 独立补验精确人口块与一次性移除、同地块索引修正、公开生成入口、预设清理、营地编号和恢复锚点，结果 `FORAGER_GENERATION_REVIEW_CHECK_OK assertions=64 wiring=10`；v3 保持原验收范围，仅适配真实产品签名。
- 候选人口现在按 `GeneratedPopulationSeed(tileIndex, blockIndex)` 精确移除，成功消费后删除记录；同地块低索引块移除时会同步修正尚未消费记录，避免后续候选越界或误删。公开 `GenerateSettlements()` 与完整地形生成共用同一路径。切换到非 Custom 预设会清除采集标志，默认营地名称使用实际 `campId`，公共恢复入口会重建 NonSerialized 锚点引用。
- 本项关闭“采集起点与人口推导开发度”代码欠账，不关闭 P8.1 长周期校准。旧 firstCity=109 只代表预置村镇历史基线；新默认自然局必须重新跑长周期观测，当前不得宣称第一座城市已进入 5000–7000 年校准带。

### D178 后续收口（2026-12-06）

- `StartResearch` 切换到不同革新时清零旧项目研究点，同项重复开始保留进度；D156 的日结 `deltaDays` 折算保持不变。
- `InnovationResearchSchedule` 已把当前项目的备选前置学习难度和主文化亲和应用到真实日结速率，GameWorld 注入实际文化表；`ResearchPlanExecutor` 的实际验证进度与突破概率、预估时长统一读取有效学识。
- 零调用 `MonthlyTickProgress` 和 `InnovationProgressConfig` 已删除，旧 `InnovationProgress`／存档 DTO 只为兼容保留。现行实践池、研究点与个人计划固化主链未被替换成另一套体系。
- verifier v5 直接执行真实源码，通过 `RESEARCH_CONSISTENCY_CORE_CHECK_OK assertions=26 wiring=6`，覆盖 90 日跳步、换项、同项重启、学习难度、文化亲和及旧模型移除；首次编译失败与修正均记录在 `verifier/runs/v5-runs.log`。独立 reviewer 复核无新增阻断；新增 Unity 测试源码仍未由 Test Runner 执行。
- 政权基础研究速率读取通常 0–1 的地块开发度，不读取 1–50 的聚落开发度；本轮不据此混用量纲调参，也不改基础速率常数。P8.1 长周期校准仍是独立欠账；城市是否增加革新前置已由 D182 明确为不增加，真实 Unity／WebGL 边界不变。

### D182 后续收口（2026-12-06）

- 自然聚落生产日步不再要求先有政权，也不再把已有固定市场当作建立本地生产库存的前提。手工磨面／舂米在真实 Recipes.json 中无革新门槛，其余革新与 `requiredBuilding` 门禁继续生效；建筑门禁读取同地块真实完工建筑，空回调不再表示建筑满足。
- 区域 `TradeCenter.inventory` 与聚落 `SettlementMarket.inventory` 通过真实扣取／入库衔接既有配方执行器。缺料不部分扣取，区域实际接收才计交付，装不下的成品留在本地后续传，不凭空生成市场、货物或交付价值。
- 实际交付价值驱动 `tradePower` 和固定市场形成；既有农民人口块在市场、贸易与口粮条件满足后逐步拆出自由民，90 天等批量日步按 `deltaDays` 缩放并保持总人口守恒。城市继续读取原物质门槛，不新增革新或政权前置，政权形成后的开国知识顺序不变。
- verifier v10 实跑 `NATURAL_SETTLEMENT_CORE_CHECK_OK assertions=63 wiring=18`，并复跑市场、营地、生成、年度气候、铸币商队、仓储和四平台存档回归。首轮独立 reviewer 的建筑门禁与多块分工问题已修复；第二轮复审因配额耗尽未启动，不记为独立复审通过。
- 新增 Unity 测试源码和修正后的 NaturalEmergenceTests 均尚未由 Test Runner 执行。7000 年自然局观测仍为 Explicit，未产生新的 firstCity／firstRealm 基线；D168 与真实 Unity／WebGL 边界不变。
