# D260 兵种分类学重设计：兵科、战术职能与兵员质量分轴（2027-01-02）

> 用户要求：“现在这个兵种结构还有这个组成分类这些东西，我建议你还是好好查一下学术资料，然后重新设计一下，至少精兵这个东西不应该是一个兵种上的一个拼合元件”。
> 按大宪章 §0.6–0.7 全流程：先盘点 D258/D259 的兵种结构与消费者，再检索军事组织/军事社会学/军事效能/参考游戏证据（研究笔记 §24），据此把“兵种类型/战术职能”和“兵员质量（精锐）”彻底拆成不同轴，改数据/代码/测试/验证器并全量回归。

## 1. 问题诊断（D258/D259 遗留）

- `GameEnums.UnitTacticalRole` 9 项把 `EliteInfantry=2` 与 `LineInfantry/HeavyInfantry/MissileInfantry/...` 并列，把兵员质量当成一种战术职能/兵种类型。
- 102“精锐步兵”是一个独立 `unitId`：`tier=3`、`role=EliteInfantry`、数值全面高于 101。后果：
  1. “精锐”被静态烤进兵种模板，任何常备/重装步兵都不能经训练/经验变成精锐，精锐也不能降级/混编为同一兵种；
  2. 101+102 在 `ComputeCombinedArmsBonus` 中算作两个职能（HeavyInfantry + EliteInfantry），平白获得 +3% 混编协同；这是把质量当“拼合元件”的直接漏洞；
  3. `Army` 已有 `training`（0–100）与 `GetTrainingLevel()`（<20 民兵 / <40 新兵 / <60 常备 / <80 老兵 / ≥80 精锐），精锐实际上**已经**是编制层训练标签；但公式散落在 `Army`/`CombatManager` 五处，质量等级没有成为正式纯规则层，且与 102 的静态“精锐”重复表达；
  4. `UnitArmType`（步兵/骑兵/海军）与 `tacticalRole`、`tier` 的语义边界只在注释里，缺一个可验证的“兵科—职能”一致性约束。
- 既有 `UnitDef` 15 个战斗字段与 `terrainModifiers/cargoCapacity`、革新解锁链接（D259）都要保留，不能推倒重来。

## 2. 资料证据与批判性取舍（详见研究笔记 §24）

| 证据 | 对 Myriad 的约束 |
|---|---|
| 美军 combat arms 按主要任务分 branch/arm（步兵、装甲/骑兵、野战炮兵…）；历史学按装备/防护/机动/战术用途分重步兵、轻步兵/散兵、投射步兵、轻重骑兵、战车 | 确立“兵科 `UnitArmType` → 战术职能 `UnitTacticalRole`”两级；职能只描述主战装备+机动方式+用途 |
| 历史/战棋分类常把训练与质量混进类型名（Ancient Battles Deluxe 的 Light Infantry=无训练乌合、Knights=extra-heavy） | 反面教材：不照搬混轴分类；装备与兵员素质必须拆开 |
| 军事社会学：伞兵旅、禁卫军（Janissaries）、罗马禁卫军、新加坡 Guards、英国 Household Cavalry 的“elite”都来自选拔、训练、凝聚、身份与额外技能，其兵科仍是步兵/骑兵 | “精锐/Elite”是编制层质量档，不是兵种类型，也不是战术职能 |
| Brooks 军事效能四属性把 personnel skill 与 equipment quality 拆开；小单位凝聚/训练研究（Hook、Cancian）说明训练/凝聚可独立影响战斗表现（冷兵器不能直接套用现代样本，只借可迁移原则） | 质量层独立于装备数值；用连续 `training` 修正战力/组织损失/溃退/追击；不再加离散“精锐乘区” |
| 《中世纪 2：全面战争》单位类型与经验 chevron 分层；《战锤》单位按步兵/骑兵/投射/炮兵等职能分类；EU4 兵种按步/骑/炮 + pips，质量交给纪律/士气/传统；CK3 MaA 是专业常备兵 vs levies，type 决定地形/克制 | 参考游戏主流做法支持“类型/职能”与“质量/经验”分层；但 CK3 unique MaA 和 Total War 高级兵卡把精锐做成独立模板，我们不照搬（会重新制造 unitId 精锐），同时保留其内容辨识度优点 |
| D258/D259 约束：14 个 unitId 与基础数值保留、地形/克制/装甲/冲击/文化传统乘区（战力≤+35%、伤亡 0.5–1.5、速度≤+25%）不破 | 本次只动分类与质量层：102 改属 HeavyInfantry 后文化 `levy` 也会作用于它（=与 101 同为重装步兵），v87 断言同步更新 |

## 3. 新分类结构（三轴 + 元数据）

### 3.1 轴一：兵科 `UnitArmType`（不变）

`Infantry=0 / Cavalry=1 / Navy=2`。继续服务部署域门禁（海军仅沿海）、骑兵侦察（DetectionContactService）、运输船载货量等既有消费者。

### 3.2 轴二：战术职能 `UnitTacticalRole`（8 项，纯职能）

| 值 | 枚举 | 中文 | 范围 |
|---|---|---|---|
| 0 | `LineInfantry` | 线列步兵 | 100 轻装步兵 |
| 1 | `HeavyInfantry` | 重装步兵 | 101 重装步兵、102 钢甲步兵 |
| 2 | `MissileInfantry` | 投射步兵 | 110 弓箭手、111 弩手 |
| 3 | `LightCavalry` | 轻骑兵 | 200 轻骑兵 |
| 4 | `ShockCavalry` | 冲击骑兵 | 201 重骑兵、202 具装甲骑、203 超重装骑兵 |
| 5 | `Chariot` | 战车 | 210 战车兵 |
| 6 | `Warship` | 战舰 | 300 桨帆船、301 帆船战舰、302 撞角战船 |
| 7 | `Transport` | 运输船 | 303 远洋贸易船 |

- `EliteInfantry` 删除；`UnitTacticalRole` 值整体重排（旧 3..8 → 新 2..7），`Units.json` 的 `tacticalRole` 与 `countersRole` 同步迁移。
- 兵科—职能一致性：步兵职能 0..2、骑兵职能 3..5、海军职能 6..7；由 v88 对真实数据逐条断言。
- 克制表（迁移后）：100 克制 2；101/102 克制 4；110 克制 0；111 克制 1；200/201/202/203 克制 2；210 克制 0；300 克制 7；301/302 克制 6；303 无克制。
- 混编/克制/权重全部只按职能统计：101 与 102 在同一个 `HeavyInfantry` 权重桶，合计不再触发“两个角色”的 +3% 混编；被敌方反重装（弩手克制 HeavyInfantry）时也按同一池计算覆盖率。

### 3.3 轴三：兵员质量 `UnitQualityGrade`（5 档，编制层）

`Militia=0 民兵 / Recruit=1 新兵 / Regular=2 常备 / Veteran=3 老兵 / Elite=4 精锐`。

- 由 `Army.training`（0–100）经 `UnitQualityRules.GradeFromTraining` 派生，阈值 20/40/60/80，与旧 `Army.GetTrainingLevel()` 完全一致；旧存档只存 `training`，读档直接派生，`ArmySaveData`/`NavySaveData` 无需新字段。
- `UnitDef` 不设 `qualityGrade` 字段；`UnitQualityGrade` 不进 `UnitTacticalRole`，也不新增 unitId。
- 102 改名 **钢甲步兵**：对应革新 203「渗碳炼钢」的装备升级（盔甲 6、破甲 2、brace 0.35），职能 `HeavyInfantry`，原数值、克制强度、地形修正全部保留；名称不再含“精锐”。
- 质量是连续训练状态的**分档名**而非第二层乘数：`UnitQualityRules` 统一提供旧公式（战力 `0.85 + training/100*0.30`、组织损失 `1 - training/100*0.50`、溃退增量 `(50-training)/100*0.20`、追击 `0.80 + training/100*0.40`），数值逐点等价于 D258/D259，保证平衡与确定性测试不漂移。跨 79→80 仅改变档名，战力只差 0.003（无离散跳变、无“精锐标签”重复计权）。

### 3.4 元数据：`tier`

`tier` 继续保留在 `UnitDef`/`Units.json` 中，语义限定为“装备/内容代际”（反辉格，不直接产生战力）。102 的 tier 3 表示渗碳炼钢时代的钢甲装备，不再表示“精锐等级”。

### 3.5 组成（Army 编成）规则

- `Army.unitCounts` 仍是 `unitId → 单位数`（100 人/块，`ManpowerPerBlock`）；一支军队共享一个 `Army.training` 与派生的 `Army.QualityGrade`。这是编制层质量抽象：同军各兵种一起训练、一起受益/受损（补员会拉低 training），符合“质量是单位/编制属性而非个人标签”的证据。
- 后续若要细分到“每团/每营不同 quality”，只需把 `training` 从 Army 下沉到 roster 条目，质量枚举与规则层不变；本批不新增存档结构，避免破坏旧档与 D258 序列化。

## 4. 实现文件

- 修改 `MyriadCreation/Assets/Scripts/Core/MyriadCreation.Core.Enums/GameEnums.cs`：`UnitTacticalRole` 8 项重排；新增 `UnitQualityGrade`。
- 新增 `MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/UnitQualityRules.cs`（+ `.meta`）。
- 修改 `MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/Army.cs`：新增 `QualityGrade` 派生属性；`GetTrainingLevel()` 委托 `UnitQualityRules`；`CalculateCombatPowerAgainst`/`ShouldRetreat`/`CalculatePursuitEfficiency` 改走 `UnitQualityRules`（逐点等价旧公式）。
- 修改 `MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/CombatManager.cs`：组织损失改走 `UnitQualityRules.OrganizationDamageMultiplier`。
- 修改 `MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Definitions/UnitDef.cs`、`UnitCatalog.cs` 注释（纯职能轴、质量不在 UnitDef）。
- 修改 `MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs`：兜底 102 名称/职能/克制编号与其余兵种克制编号同步。
- 修改 `MyriadCreation/Assets/StreamingAssets/Base/Unit/Units.json`：102 `unitName=钢甲步兵`、`tacticalRole=1`；全部 14 条 `tacticalRole/countersRole` 迁移到新编号（23 处单行变更）。
- 修改 EditMode 测试：`UnitCombatRulesTests.cs`（102 角色、补充 101+102 同职能不算混编用例、改名用例）、`UnitCultureLinkageTests.cs`（102 角色）、`UnitContentTests.cs`（克制编号上限改 `Transport`）；新增 `UnitQualityRulesTests.cs`（+ `.meta`，阈值/连续修正/质量与职能分离 3 用例）。
- 验证器：新增 `verifier/v88/UnitClassificationCheck.csproj` + `Program.cs`（纯核心，断言 194）；修改 `verifier/v86/Program.cs`（职能覆盖 8、损失变量改名）、`verifier/v87/Program.cs`（102 改属 HeavyInfantry 后 Laethis/steppe/stacked 三处乘区期望更新为 1.15/1.20/1.35）。

## 5. 验证

- `verifier/v88` Debug/Release：`UNIT_CLASSIFICATION_CHECK_OK assertions=194`。
- 回归：v86 `UNIT_COMBAT_CHECK_OK assertions=193 data=14`；v87 `CULTURE_UNIT_LINKAGE_CHECK_OK assertions=290`（均 Debug/Release）。
- 全量回归 v23–v88 共 64 个验证器 × Debug/Release = 128 项；A2：预计 `guids=1597`（新增 2 个 meta）；日志 `verifier/runs/v88-runs.log`、验收 `verifier/v88/ACCEPTANCE.md`。

## 6. 未完成 / 顺延

- 真实 Unity `COMPILE_OK`/EditMode/PlayMode 未执行；`Army.cs`/`CombatManager.cs`/`GameWorld.Core.cs` 与新增 EditMode 测试仅静态落盘与源码断言 + 人工复查。
- 每团/每营质量差异（把 quality 下沉到 roster 条目）、战功/荣誉/传统给特定编制加质量上限、军团/联队番号与 elite 编制状态未做。
- 兵种名本地化（LanguageEngine）、AI 对质量等级的招募/补员/避战偏好、UI 展示质量档与来源、海战质量、战斗宽度/多阶段未做；D215 剩余命名/海战编制仍顺延。
- 102 改名与 101/102 同属 HeavyInfantry 会影响此前 D259 文档中“精锐步兵不算征召”的表述；历史文档不改写，以本文档与研究笔记 §24 为准。
