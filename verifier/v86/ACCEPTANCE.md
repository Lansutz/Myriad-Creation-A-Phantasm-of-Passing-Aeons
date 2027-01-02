# v86 验收记录（D258 兵种系统重设计，2027-01-02）

## 结果

- 验证器：`verifier/v86/UnitCombatCheck.csproj`（`AssemblyName=UnitCombatCheck`，纯核心，不依赖 Unity）
- Debug：`UNIT_COMBAT_CHECK_OK assertions=193 data=14`，exit=0
- Release：`UNIT_COMBAT_CHECK_OK assertions=193 data=14`，exit=0
- 全量回归：v23–v86 共 62 个验证器 × Debug/Release = 124 项全部 exit=0（日志 `verifier/runs/v86-runs.log`）
- A2：`A2_VERIFY_OK files=15 asmdefs=19 guids=1593`；`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`，exit=0

## 覆盖内容

- 数据：直接读取真实 `Assets/StreamingAssets/Base/Unit/Units.json` 14 条，经 `UnitCatalog.LoadFromContent` 加载；断言 14 条 ID 均存在、`tacticalRole/countersRole/counterStrength/armor/armorPenetration/shock/brace/cargoCapacity` 与 `terrainModifiers` 全部解析；关键值：100 role=LineInfantry；100 forest=1.10；201 plain=1.15/forest=0.80；202 armor=8；111 armorPenetration=7；303 Transport cargoCapacity=800；所有 14 条至少一项 terrainModifiers。
- 清洗：越界 `tacticalRole`→LineInfantry；`counterStrength<=0`→`countersRole=-1`；armor/penetration 负值归零；shock/brace clamp 0..1；terrain multiplier clamp 0.25..2 且未知地形丢弃；非法 category 回退 Infantry；`cargoCapacity` 负值归零。
- `UnitCombatRules.TerrainMultiplier`：已知地形返回数据值，未知地形回退 1.0；`Army` 的 tile→TerrainTacticType 推导不由 v86 编译。
- `ArmorDamageMultiplier`：破甲 7 对装甲 8 的等效装甲为 1、倍率高于无破甲；`ArmorDamageMultiplier(0,0)=1`；`ArmorDamageMultiplier(10000,0)` 落在 [0.4,0.41)（60% 减免渐近封顶）。
- `ComputeCounterReduction`：1:1 克制时等于声明的 counterStrength（如 0.30）；敌方数量翻倍时仍封顶 0.45；己方多角色时按人力权重分母稀释；无克制时为 0；`countersRole=-1` 无效。
- `ComputeCombinedArmsBonus`：单一陆战角色 0；两角色且均 ≥8% 权重时 +0.03；三角色 +0.06；四角色 +0.09；五角色及以上封顶 +0.12；存在 <8% 权重的角色不计入 n；纯海军/运输不计入；空阵容 0。
- `EvaluatePower`：地形改变战力（重骑兵平原 > 森林）；克制降低被克制方战力；混编协同只乘一次；破甲对高甲目标提高战力；同输入复现（纯函数）；零兵/空阵容返回 0。
- `UnitVulnerability` 与 `ApplyWeightedLosses`：总损失严格守恒（允许整数取整误差 ≤1）；高防御/高装甲单位分配损失少于轻装单位；lossRate 0/1 边界；空阵容返回 0；伤亡不出现负数。
- 确定性与接线：`DeterministicRandom.Value01` 同 `(seed,day,armyA,armyB,salt)` 复现、不同参数不同；源码层断言 `CombatManager.cs` 不含 `UnityEngine.Random`/`Random.`，含 `ResolveBattle(attacker, defender, day)`、`CalculateCombatPowerAgainst`、`ApplyWeightedLosses`、`DeterministicRandom.Value01`；`Army.cs` 含 `CalculateCombatPowerAgainst` 与 `ShouldRetreat(float commanderAbility, float roll01)`；`RecruitmentSystem.cs` 含 `isCoast` 与 `IsSameDeploymentDomain`；`GameWorld.Core.cs` 含 `ApplyFallbackUnitProfiles`；`Units.json` 含 14 条 `tacticalRole`。
- EditMode 测试静态落盘（无 Unity 环境执行）：`UnitContentTests.cs` 增补新字段/清洗/载货量用例；新增 `UnitCombatRulesTests.cs` 5 个用例（地形、破甲、克制/封顶、混编门槛/上限、差异化伤亡）。

## 未验收 / 顺延

- 真实 Unity COMPILE_OK / EditMode / PlayMode、整世界存档、WebGL（D213 收口）无 Unity 环境执行；`Army.cs`、`CombatManager.cs`、`RecruitmentSystem.cs`、`GameWorld.Core.cs` 的改动未被任何 verifier 编译，仅静态源码检查 + 人工复查。
- `RecruitmentTests` 旧用例依赖 `FirstUnitId`/`FirstOwnedLandTile` 与新陆海军部署域门禁的兼容性未在 Unity 中执行验证。
- 海战专用规则、`Navy` 编制、战斗宽度/前后排/多阶段逐轮结算、兵种名本地化（LanguageEngine）、Mod 按 unitId 合并专项测试、战报 UI 与 AI 构筑偏好未做，顺延后续军事/D215 批次。
