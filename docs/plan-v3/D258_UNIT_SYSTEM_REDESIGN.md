# D258 兵种系统重设计：战术角色、地形克制、装甲与确定性战斗（2027-01-02）

> 用户要求：“兵种系统需要重新设计一下，但是我们需要根据原有的设计，然后你再去查一些资料，按照全流程进行。” 本批在保留 `Units.json` 14 个既有 `unitId` 与基础数值的前提下，把兵种从“7 个平铺数值 + 恒空地形字典”重设计为可解释的战术角色/克制/地形/装甲/冲击模型，并将战斗随机数改为确定性；对应大宪章 §0.5–0.7 的“先盘点→查证据→设计→实现→验证→提交”。

## 1. 盘点（原有设计、代码与缺口）

- 数据：`MyriadCreation/Assets/StreamingAssets/Base/Unit/Units.json` 14 条（100/101/102/110/111/200/201/202/203/210/300/301/302/303），字段为 `unitId/unitName/category/tier/meleeAttack/rangedAttack/defense/morale/speed/supplyConsumption/manpowerCost/recruitCost/requiredInnovations/cargoCapacity`。其中 `cargoCapacity` JSON 已有（300=150/301=250/302=80/303=800），但 `UnitContentDef` 没有该字段，`UnitCatalog.LoadFromContent` 不赋值，导致加载后全部变 0。
- 目录/加载：`UnitDef.terrainModifiers` 存在但 `UnitCatalog.LoadFromContent` 永远给空字典；`GameWorld.InitializeUnitDefs` 在内容未加载时有 14 条 `AddUnitDef` 兜底。
- 战力/战斗：`Army.CalculateCombatPower` = `(meleeAttack + rangedAttack + defense) × count × terrainModifiers.GetValueOrDefault(terrain,1)` 求和，再乘组织/士气/训练/补给；`CombatManager.ResolveBattle` 只算双方单一战力比值，然后 5 轮对所有兵种**同比例** `ApplyLosses`，`Random.Range` 扰动、`ShouldRetreat` 用 `UnityEngine.Random.value`；没有兵种克制、装甲、冲击、混编协同。
- 征兵：`RecruitmentSystem.TryRecruit` 检查政权/兵种/数量/革新/人口/物资后，同地块同政权任意非 Dead 军队直接合并，不检查陆海军部署域与地块海陆属性。
- 资料：CK3 MAA 的克制/地形/驻扎被玩家诟病“单兵种堆叠最优、征召兵无用、后期叠乘膨胀”；EU4 有多阶段 pips/地形/宽度/侧翼；Civ6 的反骑职业因对通用近战吃亏而被讨论为“被反噬的克制职业”；平衡理论强调避免支配策略；Biddle 的 force employment 说明合成兵种/组织方式能改变同量级战力对比；随机性研究要求固定种子可复现。证据与出处见 `RESEARCH_NOTES_SYSTEM_DESIGN.md §22`。

## 2. 设计目标与宪章原则对应

| 宪章原则 | D258 的落实 |
|---|---|
| §0.5 五类复合体、按模块选参考 | 兵种/战斗属于大战略军事+世界模拟+RPG 角色属性耦合模块：以 CK3/EU4/Civ6 与 Biddle 军事学术为主要参考，未把游戏收窄为纯 RPG 或纯历史模拟 |
| §0.6 真实性/可玩性平衡 | 真实向：地形、装甲破甲、冲击/结阵、混编协同、防御影响伤亡；可玩向：所有压制封顶、所有兵种仍可用、无绝对免疫、计算可手算/可显示 |
| §0.6 因果耦合与代码解耦 | 效果通过 `UnitDef` 数据驱动；纯规则集中在 `UnitCombatRules`（不依赖 Unity），`Army` 只转调、`CombatManager` 只做回合状态与伤亡应用；未破坏现有 `Army`/`War`/`Recruitment` 边界 |
| §0.6 确定性与可解释 | 战斗内 RNG 全部 `DeterministicRandom.Value01(seed, day, 双方 armyId, salt)`；`EvaluatePower` 纯函数；胜负由可列出的五项乘区决定 |
| §0.6 反抽象数值驱动 / 反辉格 | 不按 `tier` 自动加成；所有差异来自数据字段（角色、克制、地形、装甲、冲击/结阵）与情境；保留 14 个既有 ID 和基础值，不新增“时代=进步”链 |
| §0.7 批判性借鉴 | CK3 保留角色克制/地形/单位差异，拒绝按 regiment 数量 -90% 硬压制与建筑叠乘；EU4 借多阶段情境，不搬科技等级线性数值；Civ6 的克制教训用于“克制只压伤害、不废职业”；Biddle 仅迁平移原则，不套 20 世纪技术 |

## 3. 数据契约（向后兼容的扩展字段）

`GameEnums.UnitTacticalRole`（9 个）：`LineInfantry=0, HeavyInfantry=1, EliteInfantry=2, MissileInfantry=3, LightCavalry=4, ShockCavalry=5, Chariot=6, Warship=7, Transport=8`。

`UnitContentDef` / `UnitDef` 新增并由 `UnitCatalog.LoadFromContent` 清洗加载：

| 字段 | 含义 | 合法/清洗 |
|---|---|---|
| `tacticalRole` | 战术角色（`UnitTacticalRole` 的 int） | 越界→LineInfantry |
| `countersRole` | 克制的敌方角色；-1 无 | 越界或 `counterStrength<=0`→-1 |
| `counterStrength` | 1:1 对位最高伤害压制比例 | clamp 0..0.45 |
| `armor` | 装甲值 | `max(0, v)` |
| `armorPenetration` | 破甲值 | `max(0, v)` |
| `shock` | 冲击（开战加成） | clamp 0..1 |
| `brace` | 结阵/稳固（削弱敌方 shock） | clamp 0..1 |
| `cargoCapacity` | 载货量 | `max(0, v)`，修复 JSON→DTO 丢失 |
| `terrainModifiers` | `List<UnitTerrainModifierDef>{ terrain, multiplier }` → 字典 | 非法 terrain 丢弃，multiplier clamp 0.25..2，缺省 1.0 |

14 条数据调整要点（完整数值见 `Units.json`）：
- 100 轻装步兵：LineInfantry，克制 MissileInfantry(0.30)，森林 1.10；101 重装步兵：HeavyInfantry，克制 ShockCavalry(0.40)，brace 0.30，平原 1.05/森林 0.85/山地 0.80；102 精锐步兵：EliteInfantry，克制 ShockCavalry(0.30)，brace 0.35，堡垒 1.10。
- 110 弓箭手：MissileInfantry，克制 LineInfantry(0.25)；111 弩手：MissileInfantry，克制 HeavyInfantry(0.35)，`armorPenetration=7`（对高甲）。
- 200 轻骑兵：LightCavalry，克制 MissileInfantry(0.30)，平原 1.10；201/202/203 重骑兵系：ShockCavalry，克制 MissileInfantry(0.35/0.35/0.40)，`armor=4/8/10`、`shock=0.25/0.30/0.35`，森林/山地显著衰减；210 战车兵：Chariot，克制 LineInfantry(0.35)，非平原衰减最强。
- 300 桨帆船：Warship，克制 Transport(0.35)；301 帆船战舰：Warship 克制 Warship(0.25)；302 撞角战船：Warship 克制 Warship(0.40)；303 远洋贸易船：Transport 无克制，保留 `cargoCapacity=800`。

`GameWorld.InitializeUnitDefs` 的代码兜底表同步补齐同名字段（`ApplyFallbackUnitProfiles`），防止内容未加载时旧行为/空字典回归；正常运行时仍以 JSON 外提表优先。

## 4. 战斗规则（`UnitCombatRules`，纯核心）

1. **角色权重**：按 `count × manpowerCost` 计算各角色人力权重（不是军团个数，避免廉价刷数量）。`BuildRoleWeights` 输出 9 维数组。
2. **克制**：对己方角色 r，`pressure[r] = Σ 敌方单位权重 × min(0.45, counterStrength)`（仅当敌方 `countersRole == r`）；`reduction[r] = min(0.45, pressure[r] / ownWeight[r])`。即 1:1 时达到该单位声明的 `counterStrength`，敌方越多不会超过 45%，被克制角色仍是完整战力。
3. **地形**：每个兵种对 `TerrainTacticType` 显式倍率；`TerrainMultiplier` 缺省 1.0。现有 `Army.GetTerrainTacticType` 仍负责从地块推导 Plain/Forest/Mountain/Wetland/Desert/Fortress。
4. **装甲/破甲**：`effectiveArmor = max(0, enemyAvgArmor - attacker.armorPenetration)`；`damageFactor = 1 - (effectiveArmor/(effectiveArmor+10)) × 0.6`，范围 0.4..1.0；敌方平均装甲按其人力权重混合。
5. **冲击/结阵**：每单位 `shockFactor = 1 + shock × (1 - 敌方平均 brace)`；重骑兵高 shock 对无结阵弓兵加成大，遇到重装步兵 brace 被削弱。
6. **混编协同**：陆战角色（0..6）中人力占比 ≥8% 的不同角色数为 n；当 n≥2 时 `bonus=min(0.12,(n-1)×0.03)`；纯海军/运输船不计。
7. **战力**：`EvaluatePower = (Σ (meleeAttack+rangedAttack) × count × terrain × (1-counterReduction) × armorDamageFactor × shockFactor) × (1+combinedArmsBonus)`。防御与装甲不重复计进攻，而通过伤亡分配体现。
8. **差异化伤亡**：`ApplyWeightedLosses` 令总损失=当前总单位数×lossRate（守恒），按 `count × vulnerability` 归一化分配，其中 `vulnerability = 1/(1+defense/30+armor/30)`；高防高甲兵种损失更少，替代旧版全兵种同比例扣减。
9. **军队级状态**：组织/士气/训练/补给修正保持在 `Army.CalculateCombatPowerAgainst`，与旧公式一致（`(0.5+org/200)(0.5+morale/200)(0.85+training/100×0.3)`，补给<30 再乘 `0.5+supply/60`）。
10. **确定性**：`CombatManager` 构造增可选 `seed`（`GameWorld` 传入 `randomSeed`），`ResolveBattle(attacker, defender, day)` 内所有扰动/溃退 roll 由 `DeterministicRandom.Value01(seed, day, idA, idB, salt)` 给出；旧 `ResolveBattle(attacker,defender)` 仍可调用；`Army.ShouldRetreat` 保留旧接口并新增接受 `roll01` 的确定性重载。`CombatManager` 不再含 `UnityEngine.Random`。`TryNightRaid` 保持无随机。

## 5. 征兵与部署域边界

- `RecruitmentSystem.TryRecruit` 新增：海军兵种只能在本国/任意陆地 `isCoast` 地块征召；陆军兵种不能在非陆地地块征召；合并既有 Army 时要求 `IsSameDeploymentDomain`（既有队列含海军则只收海军，含陆军只收陆军，空队列可承接）。海军独立 `Navy` 类与海战系统不在本批改造范围，保留现有架构以免越界。

## 6. 实现文件

- 新增：`MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/UnitCombatRules.cs`（及 `.meta`）。
- 修改：`Core/MyriadCreation.Core.Enums/GameEnums.cs`（`UnitTacticalRole`）；`Content/MyriadCreation.Content.Definitions/UnitDef.cs`、`UnitCatalog.cs`（`UnitTerrainModifierDef`、DTO 字段、清洗、`cargoCapacity`）；`Simulation/MyriadCreation.Simulation.State/Army.cs`（`CalculateCombatPowerAgainst`、确定性 `ShouldRetreat` 重载）；`Simulation/MyriadCreation.Simulation.Systems/CombatManager.cs`（可选 seed、确定性随机、`CalculateCombatPowerAgainst`、加权伤亡）；`Simulation/MyriadCreation.Simulation.Systems/RecruitmentSystem.cs`（部署域门禁/不混编）；`Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs`（传 seed、兜底角色配置）；`Assets/StreamingAssets/Base/Unit/Units.json`（14 条新字段/地形）。
- 测试：`Assets/Tests/EditMode/UnitContentTests.cs`（补新字段/清洗用例）；新增 `Assets/Tests/EditMode/UnitCombatRulesTests.cs`（及 `.meta`，5 个纯规则用例）。

## 7. 测试与验证

- 新增 `verifier/v86/UnitCombatCheck.csproj`（纯核心，不依赖 Unity；编译 `GameEnums.cs`、`DeterministicRandom.cs`、`UnitDef.cs`、`UnitCatalog.cs`、`UnitCombatRules.cs`）。
- 覆盖：真实 `Units.json` 14 条加载与字段/范围/地形/载货量（303=800、100 forest=1.10、201 plain=1.15/forest=0.80、111 pen=7、202 armor=8）；地形改变战力；破甲提高伤害与 60% 减免封顶；克制覆盖率/45% 封顶/混编不被单角色同等压制；混编 8% 门槛与 +3%/+12%；差异化伤亡守恒且精锐损失少于轻兵；`DeterministicRandom` 同输入复现与纯函数战力；非法数据清洗。
- 结果（见 `verifier/v86/` 与 `verifier/runs/v86-runs.log`）：Debug/Release `UNIT_COMBAT_CHECK_OK assertions=193 data=14`；全量 v* Debug/Release 与 A2 见日志。
- 说明：真实 Unity `COMPILE_OK`、EditMode、PlayMode、整世界存档/WebGL 仍属 D213 收口，本轮未声称已执行（新增 EditMode 测试只静态落盘）。

## 8. 未完成 / 顺延

- 海战专用规则（舰船宽度/接舷/撞击/远洋损耗）与 `Navy` 编制未改造；`RecruitmentSystem` 仍未直接生成 `Navy`（既有架构如此）。
- 未加入战斗宽度/前后排/侧翼/预备队（EU4/Total War 结构层）与多阶段逐轮分开（远程/近战）结算；当前仍是 5 轮统一 `ApplyLosses` 循环，只是每轮用双方当前 roster 重算 `CalculateCombatPowerAgainst`。
- 未接入兵种名本地化（`LanguageEngine` 命名）与 Mod 按 `unitId` 合并策略的专门测试；当前 `UnitCatalog.LoadFromContent` 仍为同 id 后者覆盖。
- 未实现 `UnitCombatRules` 的 UI/战报逐项明细展示（战力分项、克制覆盖率、损失分配）与 AI 构筑偏好；后续军事/UI 批次继续。
- 未把兵种克制/地形数据反写到革新说明/百科等展示内容；`P12` 路线图中的 D215 语言/兵种命名部分仍待后续批次。
