# 语言学引擎 / 兵种系统 / TRPG 掷点三轨路线图（D214 起）

> 2026-12-27。依据用户手写三项要求与 `DESIGN_CHARTER.md`（原则 5 不预造无消费者抽象、原则 6 数据驱动且无文明硬编码 switch）。本文件是施工计划，不是完成声明；每批仍按「读码 → 验收设计 → 实现 → 全量回归 → DECISIONS/PROJECT → 提交到 architecture-2-0-refactor」推进。D213（真实 Unity/EditMode/PlayMode/整世界存档/WebGL/独立复核）仍是未关闭的收口项。

## 用户手写原文（2026-12-27）

1. 语言学系统需要进一步优化，最好改造成一个自动化、可模组化的内部引擎。
2. 兵种系统需要改进。
3. 文化、规划、事件系统需要掷点机制（TRPG），人物属性和技能提供点数抽取区间和区间概率。

## 三轨排序与依赖

- **D214 语言学引擎（已完成）**：先统一语言选择/回退/校验入口，后续兵种名、文化事件文本都能复用它。
- **D215 兵种系统**：需要在 D214 的语言命名入口上补兵种名本地化，并优先处理「内容字段未消费、战斗仍靠散装随机」等硬缺口。
- **D216 TRPG 掷点**：先落独立的掷点/区间概率核心，再依次接规划、事件、文化，最后评估是否回接战斗随机（不在 D215 前偷跑）。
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

## D215 兵种系统改进【待读码细化，未开始】

### 已观察到的候选缺口（读码确认后取舍）

- `Units.json` 每行已有 `cargoCapacity`，但 `UnitContentDef` 未声明、`UnitCatalog.LoadFromContent` 的 `terrainModifiers` 恒为空字典；`MapUnit` 有 `category/subcategory`，内容表暂无对应字段。
- `CombatManager.ResolveBattle` 仍用 `Random.Range(-0.1f, 0.2f)` 给双方战力散装扰动，且战斗与 `UnitCatalog` 的字段消费关系尚未逐项核对。
- 总纲 `S8` 军队实体与 `P1.5 军队+战争终局` 仍列未完成大项；需先确认 `Army`/`MapUnit`/`UnitTypeRules`/`UnitSubcategoryRules`/`MapUnitRegistry`/`UnitProvisioning`/`MilitaryBuildUpCommand` 的真实边界再定批次，避免重复造实体。

### D215 施工前置（下一批第一件事）

1. 读 `UnitDef`、`Army`、`MapUnit`、`UnitTypeRules`、`UnitSubcategoryRules`、`MapUnitRegistry`、`UnitProvisioning`、`MilitaryBuildUpCommand` 与现有 Units.json 全部 14 行字段，列出「内容字段→消费者→存档」缺口表。
2. 决定是否拆成两片：**D215a 数据与命名**（字段补齐/Mod 按 unitId 合并、兵种名走 `LanguageEngine`、`terrainModifiers`/`cargoCapacity` 等有真实消费者的字段落地）与 **D215b 战斗/编制**（用 D216 前的受控随机或读取真实单位状态，避免先引入无源属性）。
3. 验收思路：Units.json 全字段往返与 Mod 合并、所有兵种名可命名且确定性、地形/载重/补给至少有单一真实消费者；旧单位与存档字段兼容；不改 SaveVersion 除非确需且给出迁移。

## D216 文化 / 规划 / 事件 TRPG 掷点与区间概率【待读码细化，未开始】

### 已观察到的现状

- 人物已有七维 0–100 属性（`prowess/social/military/management/conspiracy/scholarship/charm`）与 `skills` 字典、`specialtyExperience[6]`；`skills` 目前主要在存档读写，模拟层尚无统一消费入口。
- 规划：`PlanSystem` 按 `PlanType` 分派 executor；`ResearchPlanSystem.TryDailyBreakthrough` 用 `Random.value > CalculateBreakthroughChance(...)`，常量写在各计划系统里。
- 事件：`GameEvent` 为 struct，`GameEventQueue` 为唯一待处理队列；事件模板/严重度选择尚未统一走属性/技能检定。文化演化系统（`CultureStageEvolutionSystem` 等）也有散装概率。

### 拟议核心（待读码后定稿）

- 新增独立的掷点/查表核心（暂名 `TabletopCheckEngine`，放 Simulation 层，纯数据、可单测）：输入为骰式（如 3d6/1d100）、属性/技能来源与修正、难度；输出为点数、总修正、命中区间、各结果档（大成功/成功/勉强成功/失败/大失败）的**区间与概率**。区间概率由骰式分布精确卷积得到，不用调用方手填「概率感」。
- 人物侧提供统一适配：从 `CharacterData` 七维 + `skills` + 专长/状态修正抽取检查项，技能未登记时回退主属性并可解释；所有修正来源可追踪、可测试。
- 接线顺序：先让 `ResearchPlanSystem` 的每日突破/研究推进改为可注入的检定（保留旧常量作为默认参数、可关闭对比）；再让 `PlanSystem` 通用执行阶段与事件队列的严重度/模板分支走同一检查；最后接文化演化/分裂/融合的判定。每处必须保留确定性 seed（由 world seed + day + entityId + checkId 派生），以便旧验证器复现。
- 验收思路：纯核心对 1d20/3d6/1d100 的区间概率与解析分布误差有界、属性/技能单调影响概率、区间无重叠且和为 1、同 seed 确定；科研/计划/事件/文化至少各一条真实调用链（非仅新类自测）；旧验证器全绿；新增 verifier 与 EditMode 用例。

## D213 收口仍未完成

真实 Unity COMPILE_OK / EditMode / PlayMode、整世界存档往返、WebGL 构建冒烟、独立复核仍在 D214–D216 之后；不得用 core verifier 全绿替代上述验收。