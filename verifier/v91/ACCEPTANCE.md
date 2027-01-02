# v91 验收记录（D263 地形类别映射 / 冰冻圈 / 地质变迁第一步，2027-01-02）

## 结果

- 验证器：`verifier/v91/TerrainDynamicsCheck.csproj`（`AssemblyName=TerrainDynamicsCheck`，纯核心，不依赖 Unity）
- Debug：`TERRAIN_DYNAMICS_CHECK_OK assertions=2493`，exit=0
- Release：`TERRAIN_DYNAMICS_CHECK_OK assertions=2493`，exit=0
- 相关回归：v90 `ARMY_DOCTRINE_CHECK_OK assertions=815`；v89 `ARMY_MODIFIER_CHECK_OK assertions=263`；v88 `UNIT_CLASSIFICATION_CHECK_OK assertions=194`；v87 `CULTURE_UNIT_LINKAGE_CHECK_OK assertions=290`；v86 `UNIT_COMBAT_CHECK_OK assertions=193 data=14`（均 Debug/Release）
- 全量回归：67 个验证器 × Debug/Release = 134 项全部 exit=0（日志 `verifier/runs/v91-runs.log`）
- A2：`A2_VERIFY_OK files=15 asmdefs=19 guids=1604`；`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`，exit=0
- EditMode：`ArmyModifierRulesTests.cs`（5 用例，含攻坚情境）、`UnitCombatRulesTests.cs`、`UnitContentTests.cs`、`UnitCultureLinkageTests.cs` 更新；无 Unity 环境，未执行 Test Runner。

## 覆盖内容（2493 断言）

1. **枚举与显示名（9 类）**：`TerrainCategory` 9 项顺序 `Plain/Forest/Mountain/River/Wetland/Desert/Hill/Cold/Coast`，`ArmyModifierContext` 0/1 两态；旧 `TerrainTacticType` 及 `Fortress/Amphibious` 地形已从 `GameEnums` 删除；显示名 平原/森林/山地/河流/湿地/荒漠/丘陵/寒地/海岸与水域 唯一。
2. **92 条群系映射**：真实 `Biomes.json` 92 条 `biomeId 0..91`、`terrainCategory 0..8` 与 C# `TerrainCategoryRules.ClassifyBiome` 逐条一致；类别分布 21/10/5/0/9/11/6/7/23（River 0 条，由水文覆盖）；`BiomeDef`/`BiomeRegistry` 含 `terrainCategory`/`GetTerrainCategory`；`TerrainCategoryRules` 含 `ClassifyBiome`/`terrainCategoryOverride`/`IsFortified`。
3. **地块分类优先级与设防**：不存在→Plain；非陆地→Coast（内容覆盖不改变水域）；isRiver→River 优先于群系；合法覆盖 0..8 优先；非法覆盖忽略回落群系；Loess/LowHills→Hill、Tundra→Cold、CoralAtoll→Coast、自定义群系默认 Plain；`IsFortified` 对 null/短数组/`[3]==0` 为 false、`[3]>0` 为 true，`GetContext` Field/Fortified。
4. **冰冻圈规则**：封冻阈值 0.5，河/湖/海冰点 −2.5/−0.5/−1.8℃；`ClassifyWaterBody` 四态；`SeasonalTemperature` 南北半球相位、内陆/海岸振幅、赤道 2℃；`InitialIceCover` 与 `AdvanceIceCover` 冻结 0.05/日、融解 0.08/日、稳态收敛、年均温>6℃ 海洋不封冻；`InitialSnowCover` 2℃ 线/干旱减半/非陆地 0、`AdvanceSnowCover` 累积 0.06/融解 0.07；`DescribeState` 封冻/初冻/开阔/积雪/薄雪/无雪。
5. **百年地质演化**：`EpochYears=100`、`ClimateDirtyDelta=0.0005`；板块边界抬升 0.0015、45°+1200mm 侵蚀 0.0007、低地河流沉积 0.0004、高程钳 [0.02,1]、50 年线性缩放、>0.45 无沉积；`ShouldMarkClimateDirty` 0.0004/0.0005 边界；`ApplyEpoch` 只改陆地、海洋/不存在不变、changedIndices 含 0/3、低于 0.0005 的侵蚀仍累积写入但不标脏、`years=0` 不改写高程（含重钳 0.01 场景）、null tiles/null changedIndices 安全。
6. **源码接线**：`TileData` 含 `isLake/currentTemp/snowCover01/iceCover01/waterFrozen/seasonalStateInitialized/plateId/plateBoundary`；`PlanetClimateSimulator` 含 `ApplySeasonalCryosphere`/`InitializeSeasonalState`；`SeaLandGenerator` 含 `isInlandLake = !touchesEdge` 与边界检测；`PlanetTerrainGenerator` 写 `plateId/plateBoundary`；`GameWorld.Simulation` 注册 `geology.epoch.century`、`GeologicalDynamics.ApplyEpoch`、改道 old/new `MarkClimateDirty`、地质纪元 `MarkClimateDirty(changed[gi])`；`TerrainConditions` 含 `IsWaterFrozen`、湖 0.25/海 0.2、冻河 0.65；`TransportUnit` 含 `conditions.IsWaterFrozen ? 0.15f`；`BarrierSystem` 含 `tile.waterFrozen ? 1.15f : 1.5f`；`Army` 使用 `TerrainCategoryRules.Classify/IsFortified/GetTerrainContext` 与 `ArmyModifierRules.GetPowerMultiplier(..., terrain, context)`；`ArmyModifierDef` 含 `IsFortificationSpecialization/IsContextSpecific`；`ArmyModifiers.json` 含 `siege_specialist/siege_adaptation/hill_specialist/cold_adaptation` 且无 fortress_*/amphibious_* 旧 id；`Units.json` 无旧 terrain 7 且有 terrain 8；扫描全部生产脚本确认无 `TerrainTacticType` 与旧要塞/两栖 id 残留。

## 未验收 / 顺延

- 真实 Unity `COMPILE_OK`/EditMode/PlayMode、整世界存档、WebGL 无环境执行；相关生产脚本仅经 v91 源码断言与人工复查。
- P7.5 仅完成第一步（百年陆地高程演化 + 板块边界抬升/侵蚀/低地沉积 + 气候脏块重组）；海平面变化、板块漂移方向/速度、造山带迁移、长期气候带迁移、解冻滞留损失明确顺延。
- `PathfindingSystem.PathTile` 未纳入 `waterFrozen`（仅 Army→TransportUnit/TerrainConditions/BarrierSystem 接线）；`RecalculateDirty` 后既有季节状态可能滞后一季；水陆切换后 `currentTemp` 暂为 0 至下一季。
- 无 UI/本地化/事件军队目标接线；攻坚情境与地形专精的推荐/说明仅纯逻辑就绪；数值（抬升/侵蚀/沉积/冰点/冻结融解速率）为初版平衡值。
