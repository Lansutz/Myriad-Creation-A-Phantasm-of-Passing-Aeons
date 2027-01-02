# D262 军务修正体系：全地形长短期两态、术语重构、获取与验证（2027-01-02）

> 用户要求：山地只是例子，不是只有山地；地形可以有长期和短期两种；名称不一定叫“特质”，选更合适的；多查学术资料，完善其他应该有而缺失的东西；设计合理并符合游戏设计基本；按大宪章全流程，并把前两轮未完成项重新规划，争取一轮解决。

## 1. 结论摘要

- **改名**：统一为 **军务修正（Army Modifiers）**，分 **常设教范（Doctrine，长期/永久）** 与 **临时军况（Condition，短期/按日倒计时）**；不再使用 RPG 语义的“特质”。D261 的 `traitIds`/`temporaryModifiers` 迁移为 `doctrineIds`/`conditions`，旧档字段保留只读回退。
- **全地形**：覆盖全部 8 个 `TerrainTacticType`（Plain/Forest/Mountain/River/Wetland/Desert/Fortress/Amphibious）——每个地形 1 条地形专精 + 1 条地形适应，另加 4 条通用教范、3 条通用军况，共 **23 条**。
- **长短期两态**：地形专精在偏好地形强加成、离开有基础代价；地形适应只在偏好地形给小幅加成、离开无效果也无惩罚；两者可叠但合计封顶 ±40%。
- **缺失补齐**：偏好地形/成本/训练门槛字段、国库采购与训练门槛 API、训练度门槛（衔接 D260 质量层）、唯一地形适应槽、唯一地形专精槽、AI/UI 评分/推荐/说明助手、River/Amphibious 陆军地形识别、旧档迁移、Mod 数据校验。
- **设计原则**：取舍（地形专精出地形代价、4 选 2 通用教范、1 个地形适应槽、国库+训练成本）、情境（按当前地形解析）、可读（同源 `Describe` 说明）、反叠乘（同 id 刷新不叠层、本层加算后 ±40% 封顶）、与 D259 文化层/D260 质量层正交相乘（研究笔记 §26）。

## 2. 盘点与术语迁移

| 维度 | D261 | D262 |
|---|---|---|
| 总称 | 军队特质/修正 | **军务修正**（代码 `ArmyModifier*` 沿用） |
| 长期字段 | `Army.traitIds`（List<string>） | `Army.doctrineIds`（List<string>） |
| 长期类型 | 特质（含专门兵种） | **常设教范**（含 地形专精 `isSpecialization` + 通用教范） |
| 短期字段 | `Army.temporaryModifiers`（List<ArmyModifierState>） | `Army.conditions`（List<ArmyModifierState>） |
| 短期类型 | 短期修正 | **临时军况**（含 地形适应 + 通用军况） |
| 存档字段 | `traitIds` / `temporaryModifierIds` / `temporaryModifierDays` | 新写 `doctrineIds` / `conditionIds` / `conditionDays`；旧字段保留读档回退 |
| 槽位 | 长期 3（含专门兵种 1）；短期 8 | 教范 3（含地形专精 1）；军况 8（含地形适应 1） |
| 数据字段 | modifierId/displayName/permanent/isSpecialization/defaultDurationDays/power/speed/supply/terrainOverrides | 增 `terrain`（偏好地形，-1=非地形）、`treasuryCost`、`minTraining` |

- 代码文件 `ArmyModifierDef.cs`/`ArmyModifierRules.cs`/`ArmyModifiers.json` 名称沿用“ArmyModifier = 军务修正”，不再出现“trait”命名；旧档兼容字段除外。
- 语义依据见研究笔记 §26.3：doctrine 对应军事条令/教范（FM 3-97.6 山地、FM 90-5 丛林、USMC 两栖登陆条令等）；condition 对应临时军况/战场条件；避免与角色特质 `CharacterData.traits` 混淆。

## 3. 数据表（23 条，`Base/Unit/ArmyModifiers.json` 与内置默认目录完全同值）

### 3.1 地形专精（常设教范，permanent=true, isSpecialization=true, 成本 120, 训练门槛 40, 默认 14 天不适用）

基础三项在离开偏好地形时生效；覆盖三项在偏好地形替换基础值（不叠加）。

| id | 名称 | 偏好地形 | 基础 战力/速度/补给 | 偏好地形 战力/速度/补给 |
|---|---|---|---|---|
| `plain_specialist` | 平原战专精 | Plain | −8% / −5% / +5% | +20% / +15% / −10% |
| `forest_specialist` | 森林战专精 | Forest | −10% / −5% / +5% | +20% / +10% / −15% |
| `mountain_specialist` | 山地战专精 | Mountain | −10% / −5% / +5% | +25% / +15% / −20% |
| `river_specialist` | 渡河战专精 | River | −10% / −5% / +5% | +25% / +15% / −15% |
| `wetland_specialist` | 沼泽战专精 | Wetland | −10% / −5% / +5% | +20% / +10% / −10% |
| `desert_specialist` | 沙漠战专精 | Desert | −10% / −5% / +5% | +25% / +15% / −20% |
| `fortress_specialist` | 要塞攻坚专精 | Fortress | −10% / −10% / +10% | +30% / +0% / −10% |
| `amphibious_specialist` | 两栖战专精 | Amphibious | −10% / −5% / +5% | +25% / +15% / −15% |

### 3.2 通用教范（常设教范，permanent=true, isSpecialization=false, terrain=-1, 成本 80, 训练门槛 30；4 选 2）

| id | 名称 | 战力/速度/补给 |
|---|---|---|
| `combined_arms_doctrine` | 协同战法 | +5% / 0 / 0 |
| `logistics_doctrine` | 辎重教范 | 0 / −5% / −12% |
| `foraging_doctrine` | 就粮教范 | −4% / 0 / −10% |
| `rapid_march_doctrine` | 疾行教范 | −3% / +10% / +8% |

### 3.3 地形适应（临时军况，permanent=false, 默认 14 天, 成本 30, 训练门槛 0；基础三项全 0，只在偏好地形覆盖）

| id | 名称 | 偏好地形 | 偏好地形 战力/速度/补给 |
|---|---|---|---|
| `plain_adaptation` | 平原适应 | Plain | +10% / +10% / −5% |
| `forest_adaptation` | 森林适应 | Forest | +10% / +6% / −6% |
| `mountain_adaptation` | 山地适应 | Mountain | +10% / +8% / −10% |
| `river_adaptation` | 渡河适应 | River | +10% / +8% / −6% |
| `wetland_adaptation` | 沼泽适应 | Wetland | +10% / +6% / −5% |
| `desert_adaptation` | 沙漠适应 | Desert | +10% / +8% / −10% |
| `fortress_adaptation` | 攻坚准备 | Fortress | +10% / +0% / −8% |
| `amphibious_adaptation` | 两栖准备 | Amphibious | +10% / +8% / −10% |

### 3.4 通用军况（临时军况，terrain=-1）

| id | 名称 | 默认天数 | 成本 | 战力/速度/补给 |
|---|---|---|---|---|
| `forced_march` | 强行军 | 20 | 15 | −10% / +20% / +25% |
| `victory_fervor` | 士气高涨 | 15 | 20 | +10% / 0 / 0 |
| `camp_fever` | 营中疫病 | 30 | 0（不可主动采购） | −15% / −10% / +5% |

## 4. 规则与设计原则

### 4.1 槽位、叠加与封顶

- 常设教范槽 `MaxDoctrines=3`；地形专精槽 `MaxSpecializations=1`；同一教范不可重复；短期的 `permanent=false` 不能进入教范，反之亦然。
- 临时军况槽 `MaxConditions=8`；地形适应槽 `MaxTerrainAdaptations=1`（同一时间只能有 1 个 `IsTerrainAdaptation` 军况；非地形军况如强行军不占该槽）；同 id 重复施加为刷新取 `max(remaining, newDuration)`，不叠层；满 8 槽仍可刷新已有项。
- 本层三项先加算（常设 + 生效中的临时）再逐项钳制：战力 ±0.40、速度 ±0.40、补给 ±0.40；最终乘区 0.60–1.40。层间与文化层（D259）、质量层（D260）相乘，互不写入对方字段。
- 地形专精 + 同地形适应可叠加：如 `fortress_specialist`（+30% 战力） + `fortress_adaptation`（+10%） = +40% 触及封顶；`mountain_specialist`（+25%）+ `mountain_adaptation`（+10%）= +35%；山地专精 + 沙漠适应在沙漠为 `−10%+10%=0%` 战力、`−5%+8%=+3%` 速度、`+5%−10%=−5%` 补给。

### 4.2 获取：成本 + 训练门槛 + 槽位（D262 新增）

- `Army.TryAcquireDoctrine(RealmData realm, string modifierId, out string reason)`：
  1. `ArmyModifierRules.CanAcquireDoctrine(doctrineIds, training, id, out reason)` 检查槽位/重复/临时混入，并要求 `training >= MinTraining`（地形专精 40、通用教范 30；训练度即 D260 的 `Army.training`，与质量档同源）；
  2. 国库（`RealmData.treasury`）足够 `TreasuryCost`（地形专精 120、通用教范 80）；
  3. `AddDoctrine` 后经 `RealmTreasury.TrySpend` 扣款；失败不扣款。
- `Army.TryAcquireCondition(RealmData realm, string modifierId, int durationDays, out string reason)`：先 `CanAcquireCondition`（未知/永久/成本 0/国库不足/槽位/地形适应槽逐项拒绝），再 `ApplyCondition`，后经 `RealmTreasury.TrySpend` 扣 `TreasuryCost`（地形适应 30、强行军 15、士气高涨 20）。
- `camp_fever` 成本 0 → `CanAcquireCondition` 拒绝“该军况不可主动采购”，维持“事件/战败/疫病施加的负面状态”语义；低层 `ApplyCondition` 仍允许事件/系统直接施加。`AddDoctrine` 也无训练/成本检查，供事件/决议直接授予（绕过门槛）。
- 沙盒测试：国库 500、训练 20 时采用山地专精失败（训练不足，未扣款）；训练 60 成功后 500→380；国库 10 采用协同战法失败（国库不足）；国库 200 采购山地适应成功扣 30→170，随后采购沙漠适应被“地形适应槽已满”拒绝；`camp_fever` 被“该军况不可主动采购”拒绝。

### 4.3 地形识别补全

- D261 的 `Army.GetTerrainTacticType` 只返回 Mountain/Forest/Wetland/Desert/Fortress/Plain，River 与 Amphibious 在陆军战力/日结/行军路径不可达，8 地形专精有一半无实际作用点。D262 增加：
  - `tile.exists && !tile.isLand` → `Amphibious`；
  - `tile.isRiver` → `River`（在 elevation 判定之前，河网/渡河优先于一般高地）；
  - `exists` 守卫避免 `default(TileData)`（`isLand=false`）误判为两栖。既有测试/存档的陆地地块（`isLand=true`）行为不变。

### 4.4 AI/UI 助手与可读性

- `ArmyModifierRules.ScoreModifier(def, terrain)`：战力 1.0 + 速度 0.5 + 补给消耗变化按 −0.5 的确定性评分（说明是启发式，不改变规则）。
- `RecommendDoctrine(terrain, training, ownedDoctrineIds)`：过滤永久/未拥有/训练度不达标的候选，按评分降序、同分按 id 序数稳定决胜；返回最佳 id 或空串。
- `RecommendCondition(terrain, activeConditions, treasury)`：过滤可采购（成本>0）+ `CanAcquireCondition` 通过者；返回最佳 id 或空串。
- `Describe(def, terrain)`：由 `Resolve` 同源生成中文短说明，如 `山地战专精（常设教范·地形专精） 战力+25% 速度+15% 补给消耗-20%`，供未来短/长 tooltip 两层展示，避免文案与规则脱节（研究笔记 §26.4）。
- `GetTerrainSpecializationId(terrain)` / `GetTerrainAdaptationId(terrain)`：数据查询助手，供 UI/AI/测试按地形取 id。

### 4.5 界面/事件层边界（未做，见第 6 节）

- 目前没有 UI 框架与事件 `EventEffectKind` 的军队目标类型，因此 D262 做到“规则/数据/存档/采购 API/推荐/说明”层；事件/决议在支持军队目标后可调用 `AddDoctrine`/`ApplyCondition`（或 `TryAcquire*`）；AI 可调用 `Recommend*`。不虚构不存在的 UI/事件接线。

## 5. 实现文件

- 重写：`MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Definitions/ArmyModifierDef.cs`（字段/属性/23 条内置默认/目录加载）。
- 重写：`.../Simulation/MyriadCreation.Simulation.Units/ArmyModifierRules.cs`（教范/军况规则、地形适应槽、`ScoreModifier`/`Recommend*`/`Describe`/`GetTerrain*`）。
- 修改：`.../Simulation/MyriadCreation.Simulation.State/Army.cs`（`doctrineIds`/`conditions`、`TryAcquireDoctrine`/`TryAcquireCondition`、`AddDoctrine`/`ApplyCondition`/`Remove*`/`TickConditions`、战力/补给/行军/日结接线、`GetTerrainTacticType` 补 River/Amphibious）。
- 修改：`.../Simulation/MyriadCreation.Simulation.Persistence/ArmySaveData.cs`（新三数组 + 旧三数组回退 `PickLegacy`）。
- 重写：`MyriadCreation/Assets/StreamingAssets/Base/Unit/ArmyModifiers.json`（23 条）。
- 修改：`MyriadCreation/Assets/Tests/EditMode/ArmyModifierRulesTests.cs`（4 用例：教范槽/地形专精唯一；军况刷新/到期/唯一地形适应；8 地形长短期成对；国库+训练门槛采购）。
- 新增：`verifier/v90/ArmyDoctrineCheck.csproj`、`Program.cs`（D262 全量验证）。
- 更新：`verifier/v89/Program.cs`（D261 基线断言迁移到 D262 术语/23 条数据；v89 仍作为 D261 回归）。
- 未改：`UnitDef.cs`/`Units.json`/`Traditions.json`/`Ethos.json`/`UnitCombatRules.cs`/`UnitCultureProfile.cs`/`UnitQualityRules.cs`/`CombatManager.cs`/`ContentDefinitionIndex.cs`（加载器自动读取新字段）。

## 6. 前两轮（D260/D261）未完成项重规划

| 来源 | 未完成项 | 本轮处理 | 状态/说明 |
|---|---|---|---|
| D261 | 地形只有山地 | 8 地形 × 长期专精 + 短期适应 16 条，含数据/规则/地形识别 | **已完成（D262）** |
| D261 | 名称“特质”不适配 | 改名军务修正/教范/军况，代码/存档/文档/测试迁移；旧档回退 | **已完成（D262）** |
| D261 | 无获取入口/成本/门槛 | `TryAcquireDoctrine`/`TryAcquireCondition` + 国库扣款 + 训练门槛 + 槽位；`RealmTreasury` 审计 | **已完成 API 层（D262）** |
| D261 | 无 AI 评分 | `ScoreModifier`/`RecommendDoctrine`/`RecommendCondition` 纯确定性助手 | **已完成算法层（D262）**；接入 `AIController` 需其先有军队行动循环，顺延 |
| D261 | 无 UI/本地化/事件入口 | `Describe` 同源文案、displayName/description 字段化 | **部分**：说明/数据层已就绪；无 UI 框架与事件军队目标，UI/事件按钮顺延 |
| D261 | 维护费/征兵/补员/组织恢复影响 | 维持只影响战力/行军速度/补给消耗三项 | **顺延**：现有 Army 无独立维护费/组织恢复管线；新增会改变既有经济/补给平衡，另立系统任务 |
| D261 | 海战特质 | 不改 `Navy`/海战；Amphibious/River 作为陆军 `TerrainTacticType` 已可触发 | **顺延**：海军独立实体与海战系统另议 |
| D261 | Mod 字段手册 | 本文档 §3/§4.1/§7 给出字段、成本/门槛、封顶规则；v90 断言校验 | **已完成文档+验证（D262）** |
| D261 | 真实 Unity `COMPILE_OK`/EditMode/PlayMode | 本环境无 Unity；纯核心 v90/v89 + 源码断言 | **顺延（环境限制）** |
| D260 | 团/营级质量或特质下沉 | 用户已明确拒绝细化编制，保持人口块 100 人/块 | **不做**（设计边界，不视为欠债） |
| D260 | 战斗荣誉/传统由战斗获得 | 未实现；可复用 `Recommend`/事件接口后续挂接 | **顺延**：需战斗结算→军队奖励管线，避免本轮无依据地引入战斗刷特质 |
| D260 | AI/UI 综合展示 | 同 D261 AI/UI 项 | **顺延（依赖 UI/AI 框架）** |

**重规划原则**：把“设计/数据/纯规则/存档/API”一次性收口到可验证状态；“依赖不存在框架（UI、事件军队目标、AI 军队循环、Unity 运行时）”的部分明确列为接口就绪+顺延，不再散落为模糊欠账。

## 7. Mod/数据字段规范（与 v90 断言对应）

- `modifierId`：唯一非空字符串；`displayName`：非空中文名。
- `permanent`：true=常设教范，false=临时军况；`defaultDurationDays`：教范必须 0、军况必须 >0（地形适应默认 14）。
- `isSpecialization`：仅常设教范且 `terrain>=0` 时生效；最多同时 1 个。
- `terrain`：-1 或 0..7（Plain=0, Forest=1, Mountain=2, River=3, Wetland=4, Desert=5, Fortress=6, Amphibious=7）；每个地形恰有 1 个 `_specialist` 与 1 个 `_adaptation`（v90 断言）。
- `treasuryCost`：≥0；0 表示不可主动采购（事件/系统专用）；`minTraining`：0..100。
- `powerBonus`/`speedBonus`/`supplyConsumptionDelta`：建议单条在 ±0.35 内，结案层合计经 ±0.40 封顶；地形覆盖命中时替换基础三项，不叠加基础。
- `terrainOverrides`：列表；`terrain` 必须为合法枚举；地形专精/适应必须恰好 1 条且等于偏好地形；通用修正为空列表。

## 8. 验证

- `verifier/v90`：`ARMY_DOCTRINE_CHECK_OK assertions=654`（Debug/Release 均通过），覆盖：
  - 真实 `ArmyModifiers.json` 23 条↔内置目录逐字段一致、8 地形成对、4 通用教范、3 通用军况、成本/门槛/天数；
  - 教范槽 3/地形专精槽 1/军况槽 8/地形适应槽 1、刷新取 max 不叠层、逐日到期、null 安全；
  - 8 地形逐一验证专精偏好/离地形代价、适应偏好/离地形零效果、专精+适应合计与 ±40% 封顶；山地/要塞/通用教范/通用军况具体数值；
  - 评分/推荐 8 地形全对、Describe 文案、文化层 Laethis 1.15 × 山地专精 1.25 = 1.4375 / 平原 1.035 / 文化×（专精+适应）1.15×1.35=1.5525；
  - Army/ArmySaveData/ContentDefinitionIndex/Rules 源码接线与“不引入 Regiment/Battalion”。
- `verifier/v89`（D261 基线迁移）：`ARMY_MODIFIER_CHECK_OK assertions=235`（Debug/Release）——23 条 JSON/目录、教范/军况槽位与刷新到期、山地数值/封顶、文化×特化、源码接线。
- 相关回归：v86 `UNIT_COMBAT_CHECK_OK assertions=193 data=14`；v87 `CULTURE_UNIT_LINKAGE_CHECK_OK assertions=290`；v88 `UNIT_CLASSIFICATION_CHECK_OK assertions=194`（均 Debug/Release）。
- 全量回归：v23–v90 共 66 个验证器 × Debug/Release = **132 项**，日志 `verifier/runs/v90-runs.log`；A2 见 `verifier/v90/ACCEPTANCE.md`。
- 真实 Unity `COMPILE_OK`/EditMode/PlayMode/整世界存档：无 Unity 环境，未执行；`Army.cs`/`ArmySaveData.cs` 改动仅源码断言与人工复查。

## 9. 未完成与风险

- **UI/事件/本地化**：`Describe`/数据字段就绪但未接入 UI；事件系统 `EventEffectKind` 无军队目标，未增加事件效果类型（避免跨系统大改）。
- **AI 控制器**：`Recommend*` 纯算法就绪；`AIController` 尚无军队行动循环，未接线。
- **真实 Unity 验证**：`ArmySaveData` 旧档回退（`traitIds`→`doctrineIds`、`temporaryModifierIds`→`conditionIds`）未在 Unity `JsonUtility` 中实跑；纯源码断言覆盖开关分支。
- **维护费/补员/组织恢复**：未扩展；当前军务修正只作用于战力/行军速度/补给消耗。
- **海战/海军**：未扩展；Amphibious/River 仅作为陆军地形类型可达。
- **战斗荣誉/传统获取**：未做；避免在没有战斗奖励管线时硬编码“打赢就给教范”。
- 数据平衡为初版（23 条），后续以实际战斗/经济日志调数值；±40% 封顶与 1 地形适应槽是可调整常量。
