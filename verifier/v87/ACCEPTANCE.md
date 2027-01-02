# v87 验收记录（D259 兵种—文化传统/族群气质/革新联动，2027-01-02）

## 结果

- 验证器：`verifier/v87/CultureUnitLinkageCheck.csproj`（`AssemblyName=CultureUnitLinkageCheck`，纯核心，不依赖 Unity）
- Debug：`CULTURE_UNIT_LINKAGE_CHECK_OK assertions=290`，exit=0
- Release：`CULTURE_UNIT_LINKAGE_CHECK_OK assertions=290`，exit=0
- 回归：`verifier/v86/UnitCombatCheck.csproj` 补编译 `UnitCultureProfile.cs` 后 Debug/Release 均 `UNIT_COMBAT_CHECK_OK assertions=193 data=14`，exit=0
- 全量回归：v23–v87 共 63 个验证器 × Debug/Release = 126 项全部 exit=0（日志 `verifier/runs/v87-runs.log`）
- A2：`A2_VERIFY_OK files=15 asmdefs=19 guids=1595`；`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`，exit=0

## 覆盖内容

- 真实数据：直接读取真实 `Units.json`（14 条，经 `UnitCatalog` 加载）、`Traditions.json`（13 条）、`Ethos.json`（8 条）、`Innovations.json`、`EthnicGroups.json`；断言 13 条传统/8 条气质均可解析且 effects 键值非空，真实数据中 7 个兵种映射键均至少出现一次（levy/cavalry/navy/defense/warfare/combat_loss/mobility）。
- `UnitCultureProfile.FromEffects`：空/空键/NaN/Infinity 忽略；同名键大小写无关累加；`GetEffect` 查询；`Identity` 全 1。
- 真实组合（`ProfileOf(traditionIds, ethosId)` 从真实传统/气质数据构造效果表）：Laethis `trad_agrarian_rites+trad_craft_guild+trad_ancestor_cult+trad_valley_elite` + `ethos_scholarly` → 100/101 战力 ×1.15、伤亡 ×0.95；102/110/200/210 战力 ×1.0（非征召角色不吃 `levy`）；300/303 全 ×1.0（`defense` 不作用于海军）。游牧 `trad_pastoral_riding` + `ethos_warlike` → 100/101 ×1.20（levy .15 + warfare .05）、200/201/202 ×1.15（cavalry .10 + warfare .05）、其余陆战 ×1.05、战舰/运输船 ×1.05，全军速度 ×1.05。海洋贸易 `trad_maritime_trade` → 300/301/302/303 ×1.05（`trade` .15 未映射，留给经济系统），100/201 ×1.0。坚韧 `ethos_endurance`（combat_loss -0.10）→ 全兵种伤亡 ×0.90（含海军 300/303）。军事传统叠加（valley_elite+war_bands+conqueror_legacy+warlike）→ 线列/重装步兵战力封顶 ×1.35、伤亡 ×0.95，非 `levy` 角色只吃 warfare ×1.05，海军 ×1.05。
- 封顶/钳制：战力加成叠加 0.75 → 实际 +0.35（`PowerBonusCap`）；负 warfare 不会低于 1.0；`combat_loss=-5` 钳到 0.5、`+5` 钳到 1.5；`mobility=0.60` 钳到 +0.25；负 mobility 不减速。
- 整军与规则接入：`GetArmyCasualtyMultiplier` 按单位数加权（defense=0.2 时纯陆军 100 为 0.8；100×10 + 300×10 陆海混编为 0.9）；`ApplyWeightedLosses(..., culture)` 总损失 20 → 19（defense 0.05），`combat_loss=-0.10` 总损失 → 18；`EvaluatePower(..., culture)` 按 profile 缩放（Laethis 步兵=基线×1.15、弓箭手=基线、steppe 冲击骑=基线×1.15、混编时仅线列部分吃到 `levy` 故介于基线与 ×1.15 之间）；越界 lossRate 清空；空 profile = 基线。
- 数据完整性：14/14 兵种至少被一个 `Innovations.json` 的 `unlockRefs(kind=2)` 覆盖；14 个兵种 `requiredInnovations` 全部存在于 `Innovations.json`；13 条传统 `requiredInnovations` 全部存在且 `trad_war_bands` 已改为 `[995]`；`trad_valley_elite` 专属 `[culture_laethis]` 且 `upgradesFrom=[trad_war_bands]`；8 条气质与 13 条传统 `effects` 的 7 个映射键在数据中出现（levy/cavalry/navy/defense/warfare/combat_loss/mobility）；`EthnicGroups.json` 中文化引用的 traditionIds/ethosId 全部可解析；`CultureData.json` 仍无 traditionIds/ethosId 字段（记录为待后续数据层统一）。
- 源码接线：`UnitCombatRules.cs` 含 `UnitCultureProfile culture = null` 重载；`Army.cs` 含 `culture.GetSpeedMultiplier` 与 `CalculateCombatPowerAgainst`/`CalculateCombatPower` 的 `UnitCultureProfile culture = null`；`CombatManager.cs` 含 `cultureProfileResolver` 与 `ResolveUnitCultureProfile` 的 5 处调用（双方战力、ApplyLosses、追击）；`ArmySchedule.cs` 含 `cultureProfileResolver`；`GameWorld.Core.cs` 含 `ResolveUnitCultureProfile` 合并文化+族群传统与气质，并把方法组传给 `CombatManager`；`GameWorld.Simulation.cs` 把方法组传给 `ArmySchedule.Register`；`TraditionConversionSystem.cs` 含 `CanCultureHold`/`upgradesFrom`/`ContentLookupAdapter.Default`/`HasTradition(incompat, lookup)`，不再出现 `HasTradition(..., null)`。
- EditMode 静态落盘（无 Unity 环境执行）：新增 `UnitCultureLinkageTests.cs` 3 个用例（角色映射、封顶/钳制、战力与损失缩放）。

## 未验收 / 顺延

- 真实 Unity COMPILE_OK / EditMode / PlayMode、整世界存档、WebGL（D213 收口）无 Unity 环境执行；`GameWorld.Core.cs`、`GameWorld.Simulation.cs`、`CombatManager.cs`、`Army.cs`、`ArmySchedule.cs`、`TraditionConversionSystem.cs` 的改动未被任何 verifier 编译，仅静态源码检查 + 人工复查。
- `UnitCultureLinkageTests` 依赖 `UnitDef`/`GameEnums.UnitTacticalRole`/`UnitCombatRules` 与 `NUnit`，未在 Unity Test Runner 中执行；若 `UnitDef.terrainModifiers` 或 `ApplyWeightedLosses` 签名后续变化需同步该测试。
- 传统 `factors`、`linkedInnovationIds`、建筑对兵种加成、文化 `innovationAffinities` 对研究速率的联动、兵种面板加成来源展示、AI 对文化乘区的招募偏好未做。
- `Traditions.json` 中 `linkedInnovationIds` 与 `effects` 的其余键（trade/fertility/unity/loyalty/aggression/piety/learning/culture/farming 等）仍无消费者，留待经济/社会/宗教/科研系统。

## D260 后续变更（2027-01-02）

D260 将 102“精锐步兵”改名“钢甲步兵”并划回 `HeavyInfantry`（精锐改为编制质量档），`UnitTacticalRole` 删 `EliteInfantry` 并重排。v87 中 102 的三处断言已同步：Laethis 战力 1.15、steppe 1.20、stacked 1.35（伤亡/速度不变），v87 仍为 `CULTURE_UNIT_LINKAGE_CHECK_OK assertions=290`。其余 13 个兵种及 101 的断言不变。
