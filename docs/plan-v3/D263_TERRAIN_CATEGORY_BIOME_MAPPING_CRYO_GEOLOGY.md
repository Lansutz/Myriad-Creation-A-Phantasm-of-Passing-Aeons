# D263 地形类别映射、设防情境、季节封冻与百年地质变迁（2027-01-02）

> 用户要求：**“要塞它不是地形我都搞不懂你是怎么放进去的”**；地形可以算一种**类别映射**（92 个生物群系不该硬塞进地形枚举）；游戏本来要搞**地形变化**，需要接入正在规划的**地质变迁**，类似 **EU5 的河流湖泊结冰机制**；争取这一轮解决。本文按项目大宪章 §0.5–0.7 全流程补全研究证据（研究笔记 §27）、设计、实现、验证与后续规划；参考重心仍为大战略+RPG 的 CK3/DND/博德之门等作品，EU4/EU5/Stellaris/Victoria 3/通用设计作补充，批判性借鉴、不照搬、不窄化项目定位。

## 1. 结论摘要

- **概念纠错**：删除 `TerrainTacticType`（8 地形枚举，含 `Fortress`/`Amphibious`）；新增 `TerrainCategory`（**9 类**：Plain、Forest、Mountain、River、Wetland、Desert、Hill、Cold、Coast）与 `ArmyModifierContext`（Field、Fortified 两态）。**要塞/城防不是地形**，而是设防/攻城作战情境（`buildingLevels[3] > 0`，与 DetectionContactService 同源）。
- **92 群系 → 9 类别的显式映射**：`Biomes.json` 92 条全部新增 `terrainCategory`；`TerrainCategoryRules.ClassifyBiome` 为同值代码兜底，v91 逐条核对。分布：Plain 21、Forest 10、Mountain 5、Wetland 9、Desert 11、Hill 6、Cold 7、Coast 23、River 0（River 是水文覆盖，`isRiver` 优先；Coast 覆盖海洋/湖泊/岛屿/礁/河口等水域—海岸环境）。Mod 可通过 `Biomes.json` 的 `terrainCategory` 覆盖（0..8），非法值忽略回退群系映射。
- **军务修正 23 → 27 条**：9 地形专精（新增 `hill_specialist`/`cold_specialist`/`coast_specialist`）+ 9 地形适应（新增 `hill_adaptation`/`cold_adaptation`/`coast_adaptation`）+ 4 通用教范 + 3 通用军况 + **2 攻坚情境**（`siege_specialist`/`siege_adaptation`，`terrain=-1, context=Fortified`）。原 `fortress_specialist`/`fortress_adaptation`/`amphibious_*` 删除。
- **季节封冻/积雪（CryosphereRules）**：年温 + 季节相位 → 河/湖/海不同冰点（−2.5/−0.5/−1.8℃）→ 0–1 冰盖按日速率推进（冻结 0.05/日、融解 0.08/日，滞后）→ 冰盖 ≥0.5 记 `waterFrozen`；陆地积雪独立推进；年均温 >6℃ 海洋不封冻。逐季在 `PlanetClimateSimulator.UpdateForSeason` 更新，写入 `TileData.currentTemp/iceCover01/waterFrozen/snowCover01`；`TerrainConditions`/`TransportUnit`/`BarrierSystem` 消费；`SeaLandGenerator` 把不接触地图边界的水体连通组标为内陆湖 `isLake`。
- **地质变迁第一步**：`TileData` 增 `plateId/plateBoundary`（`PlanetTerrainGenerator` 从既有 `SphericalVoronoi` 网格/边界写入）；`GeologicalChangeRules` 做百年尺度陆地高程演化（板块边界抬升 + 坡度×降水侵蚀 + 低地河流沉积）；`GeologicalDynamics.ApplyEpoch` 写回 elevation 并输出脏块；`GameWorld.Simulation` 注册 `geology.epoch.century`（LongTerm，每年 guard `currentYear % 100 == 0`）调 `MarkClimateDirty`，河流改道也标脏；`WorldMapSimulationSystem.RecalculateDirty` 下一 dirty tick 重算气候。**海平面变化、板块漂移方向/速度、完整造山带演化未做，明确归入 P7.5 后续**。
- **验证**：新 `verifier/v91`（2493 断言，Debug/Release）；v86–v90 适配（v90 815、v89 263、v88 194、v87 290、v86 193）；EditMode 测试同步更新（无 Unity 环境，未执行 Test Runner）；全量回归与 A2 记录见 `verifier/runs/v91-runs.log`。

## 2. 为什么不把 92 个群系当地形、不把要塞当地形

- 原 D262 把 `TerrainTacticType` 的 8 类直接当“地形”，为凑满 8 类把 `Fortress`（建筑设防）和 `Amphibious`（两栖作战方式）塞进枚举，再在 `Army.GetTerrainTacticType` 里用 `buildingLevels[3] > 0 → Fortress`、`!isLand → Amphibious` 反向判别，导致：
  1. **概念混合**：自然地理（平原/森林/山地）、水文（河流）、人工设防（要塞）、作战方式（两栖）混在同一个枚举，语义与 UI 都说不通；玩家在一座平原上的城堡里会看到“地形=要塞”，但地形并没有变。
  2. **映射不可维护**：项目生物群系 92 条（`BiomeType`/`Biomes.json`），地形枚举只有 8 类，既覆盖不了 Hill/Cold 等，也无法让 Mod 在不改代码的前提下定义某群系属于哪类地形；`Army` 里用 elevation/biome 硬判断与 `Biomes.json` 定义脱节。
  3. **无法承接地形变化**：地质抬升、河流改道、湖泊/海洋变化会改变地块自然条件，但“要塞”是建筑不是地块；“两栖”是单位/作战方式不是地面属性——混合枚举使地形变化只能改枚举值，无法做连续/可扩展传播。
- D263 的解决：
  - `TerrainCategory` 只描述**自然地理与通行环境**（9 类）；`River` 表示水文覆盖，`Coast` 表示水域—海岸环境；`Hill` 承接旧 6、`Cold` 新 7、`Coast` 新 8（同时承接旧两栖的水域语境）。
  - **设防独立为情境**：`ArmyModifierContext.Fortified` 由 `TerrainCategoryRules.IsFortified(tile.buildingLevels)` 判定；`Army.GetTerrainCategory(tile)` 只看自然界（传给 `UnitCombatRules.EvaluatePower`、`ArmyModifierRules` 的地形参数），`Army.GetTerrainContext(tile)` 另算情境；战力/补给/行军同时读 terrain + context。
  - **建筑/地形可叠加**：一座山地城堡 = 地形 Mountain + 情境 Fortified；平原城堡 = Plain + Fortified。攻坚专精只在 Fortified 生效，野外零效果、零“离开要塞的惩罚”；地形专精仍按当前地形解析（在山地城堡给 +25%，在平原城堡给 −10% 基础代价 + 攻坚 +30% → 封顶前 +20%）。

### 2.1 92 群系映射表（`TerrainCategoryRules.ClassifyBiome` 与 `Biomes.json` 同值）

| 类别 | 数量 | 代表群系（全部见 JSON/C#） |
|---|---|---|
| Plain 平原 | 21 | AlluvialPlain、GreatRiverPlain、Delta、Interfluvial、盆地/扇/绿洲/草原/地峡等 |
| Forest 森林 | 10 | BorealForest、DeciduousForest、EvergreenForest、MonsoonForest、TropicalRainforest、MediterraneanScrub 等 |
| Mountain 山地 | 5 | FoldMountains、HighMountains、KarstMountains、Fjord、TowerKarst |
| Wetland 湿地 | 9 | WetMarshPlain、Swamp、PlateauMarsh、CoastalSaltMarsh、Mangrove、TidalFlat、TundraWetland、Thermokarst、RiverSourceMarsh |
| Desert 荒漠 | 11 | HotDesert、InlandDesert、ColdDesert、SaltDesert、GravelGobi、Yardang、BadlandsDesert、SemiAridShrubland 等 |
| Hill 丘陵 | 6 | LoessPlateau、LoessKarst、LowHills、BrokenPlateau、ErodedBadlands 等 |
| Cold 寒地 | 7 | IceSheet、MountainGlacier、Tundra、AlpineMeadow、永久冻土高原（Permafrost Plateau）、间歇泉区、GlacierValley |
| Coast 海岸/水域 | 23 | 海洋/湖泊/海岸（内流大湖、破火山口湖、河口湾、潟湖、珊瑚离岛/珊瑚礁、火山/大陆群岛、极地海域、浮冰区、海沟、洋中脊、海山等） |
| River 河流 | 0（运行时水文覆盖） | 任意陆地地块 `isRiver=true` 时优先归 River |

> 地块级分类优先级：`!exists → Plain`；`!isLand → Coast`；`isRiver → River`；`terrainCategoryOverride 0..8` 优先于群系；否则 `ClassifyBiome(biome)`。**分类器不读 buildingLevels/waterFrozen/积雪**（设防是情境，冰雪是季节状态，不污染地形类别）。

## 3. 军务修正 27 条（D263 数据表，`Base/Unit/ArmyModifiers.json` 与内置目录同值）

### 3.1 地形专精（常设教范，permanent=true, isSpecialization=true, context=0, 成本 120, 训练门槛 40）

基础三项在非偏好地形生效；偏好地形覆盖替换基础值（不叠加）。

| id | 名称 | 偏好地形 | 基础 战力/速度/补给 | 偏好地形 战力/速度/补给 |
|---|---|---|---|---|
| `plain_specialist` | 平原战专精 | Plain | −8% / −5% / +5% | +20% / +15% / −10% |
| `forest_specialist` | 森林战专精 | Forest | −10% / −5% / +5% | +20% / +10% / −15% |
| `mountain_specialist` | 山地战专精 | Mountain | −10% / −5% / +5% | +25% / +15% / −20% |
| `river_specialist` | 渡河战专精 | River | −10% / −5% / +5% | +25% / +15% / −15% |
| `wetland_specialist` | 沼泽战专精 | Wetland | −10% / −5% / +5% | +20% / +10% / −10% |
| `desert_specialist` | 沙漠战专精 | Desert | −10% / −5% / +5% | +25% / +15% / −20% |
| `hill_specialist`（新） | 丘陵战专精 | Hill | −8% / −8% / +5% | +22% / +12% / −12% |
| `cold_specialist`（新） | 寒地战专精 | Cold | −8% / −8% / +5% | +20% / +10% / −12% |
| `coast_specialist`（新） | 海岸战专精 | Coast | −8% / −5% / +5% | +20% / +10% / −10% |

### 3.2 通用教范（常设，非专精，terrain=-1, context=0, 成本 80, 训练门槛 30；4 选 2）

| id | 名称 | 战力/速度/补给 |
|---|---|---|
| `combined_arms_doctrine` | 协同战法 | +5% / 0 / 0 |
| `logistics_doctrine` | 辎重教范 | 0 / −5% / −12% |
| `foraging_doctrine` | 就粮教范 | −4% / 0 / −10% |
| `rapid_march_doctrine` | 疾行教范 | −3% / +10% / +8% |

### 3.3 设防/攻城情境专精（常设，isSpecialization=true, terrain=-1, context=Fortified）

| id | 名称 | 基础 战力/速度/补给 | 生效条件 |
|---|---|---|---|
| `siege_specialist`（由 fortress 改名） | 攻坚专精 | +30% / 0 / −10% | 仅 Fortified（buildingLevels[3] > 0）；野外 0/0/0 |

### 3.4 地形适应（临时军况，permanent=false, context=0, 默认 14 天, 成本 30, 训练门槛 0；基础三项全 0，只在偏好地形覆盖）

| id | 名称 | 偏好地形 | 偏好地形 战力/速度/补给 |
|---|---|---|---|
| `plain_adaptation` | 平原适应 | Plain | +10% / +10% / −5% |
| `forest_adaptation` | 森林适应 | Forest | +10% / +6% / −6% |
| `mountain_adaptation` | 山地适应 | Mountain | +10% / +8% / −10% |
| `river_adaptation` | 渡河适应 | River | +10% / +8% / −6% |
| `wetland_adaptation` | 沼泽适应 | Wetland | +10% / +6% / −5% |
| `desert_adaptation` | 沙漠适应 | Desert | +10% / +8% / −10% |
| `hill_adaptation`（新） | 丘陵适应 | Hill | +8% / +8% / −6% |
| `cold_adaptation`（新） | 寒地适应 | Cold | +8% / +6% / −8% |
| `coast_adaptation`（新） | 海岸适应 | Coast | +8% / +8% / −6% |

### 3.5 通用军况（临时，terrain=-1, context=0）

| id | 名称 | 默认天数 | 成本 | 战力/速度/补给 |
|---|---|---|---|---|
| `forced_march` | 强行军 | 20 | 15 | −10% / +20% / +25% |
| `victory_fervor` | 士气高涨 | 15 | 20 | +10% / 0 / 0 |
| `camp_fever` | 营中疫病 | 30 | 0（不可主动采购） | −15% / −10% / +5% |

### 3.6 攻坚准备（临时，terrain=-1, context=Fortified）

| id | 名称 | 默认天数 | 成本 | 战力/速度/补给 | 生效条件 |
|---|---|---|---|---|---|
| `siege_adaptation`（由 fortress_adaptation 改名） | 攻坚准备 | 14 | 30 | +10% / 0 / −8% | 仅 Fortified；野外 0/0/0 |

## 4. 规则

### 4.1 槽位与解析

- 常设教范槽 `MaxDoctrines=3`；`MaxSpecializations=1` 仅统计 `IsTerrainSpecialization`；`MaxFortificationSpecializations=1` 仅统计 `IsFortificationSpecialization`；`siege_specialist` 单独不占地形专精槽，但仍占 3 个教范槽之一。
- 临时军况槽 `MaxConditions=8`；`MaxTerrainAdaptations=1` 仅统计 `IsTerrainAdaptation`；`siege_adaptation` 是情境适应，不占地形适应槽。
- 临时军况同 id 刷新取 `max(remaining, duration)`，不叠层；满 8 槽可刷新已有项；`TickConditions` 逐日递减到期移除。
- `ArmyModifierDef.Resolve(terrain, context, out p, out s, out c)`：
  - 情境类（`Context=Fortified, Terrain=-1`）：`context==Fortified` 返回基础三项，否则 0/0/0；
  - 地形类（`Terrain>=0`）：按地形查 `terrainOverrides`（命中替换基础值），否则基础值。
- 汇总仍先加算再逐项钳制 ±40%（乘区 0.60–1.40），与 D259 文化层、D260 质量层正交相乘。
- 情境与地形交互示例：
  - 山地专精 + 攻坚专精，在山地城堡（Fortified）：+25% + 30% = +55% → 封顶 +40%；
  - 山地专精 + 攻坚专精，在平原城堡（Fortified）：−10% + 30% = +20%；
  - 攻坚专精 + 攻坚准备，在任意设防：+30% +10% = +40%；
  - 上述攻坚项在野战（Field）：0%，不扣属性。

### 4.2 AI/UI 助手

- 所有 `RecommendDoctrine/RecommendCondition/ScoreModifier/Describe` 增加带 `ArmyModifierContext` 重载，旧无 context 重载默认 Field（向后兼容）。
- `RecommendDoctrine` / `RecommendCondition` 在 Field 不推荐情境类，在 Fortified 才纳入 `siege_specialist`/`siege_adaptation`；`Describe` 区分“常设教范·地形专精”“常设教范·攻坚专精”“临时军况·地形适应”“临时军况·攻坚准备”，情境类附“（仅设防/攻城情境生效）”，Field 时显示战力+0%等真实解析结果。

## 5. 季节封冻、积雪与通行

### 5.1 纯核心 `CryosphereRules`

- 常量：`FreezeCoverThreshold=0.5`；河/湖/海冰点 `−2.5/−0.5/−1.8℃`；`FreezeRatePerDay=0.05`、`ThawRatePerDay=0.08`、`SnowAccumRatePerDay=0.06`、`SnowMeltRatePerDay=0.07`。
- 季节温度 `SeasonalTemperature(annualTemp, latDeg, dayFraction, isLand, isCoast)`：振幅 `2 + |lat|/90×18 + (isLand&&!isCoast ? 4 : 0)`；北半球峰值 dayFraction=0.55、南半球 0.05；洋面振幅小于陆地。
- `ClassifyWaterBody(isRiver, isLand, isLake)` → River / Lake / Sea / None；`InitialIceCover` 为年温基准；`AdvanceIceCover` 以当季温度求目标、按冻结/融解速率线性逼近；`Sea && annualTemp>6℃` 目标恒 0；`IsFrozen=ice>=0.5`。
- 陆地积雪 `InitialSnowCover/AdvanceSnowCover`：气温 <2℃ 积雪、降水 <100mm 上限减半、≥2℃ 融雪；河流不积雪（由水面冰盖表示）。
- `DescribeState` 生成“气温-5.0℃ 积雪80% 冰盖70% 封冻”等稳定中文摘要。

### 5.2 接入

- `PlanetClimateSimulator.UpdateForSeason(season)`：在季节湿度后调用 `ApplySeasonalCryosphere`；按 `Calendar.seasons/daysPerYear/DaysPerSeason` 计算 `dayFraction=(season+0.5)/seasons`、`stepDays=DaysPerSeason`；每地块写 `currentTemp/iceCover01/waterFrozen/snowCover01`。
- `ApplyAnnualClimate`：若未初始化则 `InitializeSeasonalState`（currentTemp=annualTemp、初始冰盖/积雪）。
- `SeaLandGenerator.RecalculateSingleTile`：水陆切换重置 `seasonalStateInitialized=false; iceCover01=0; snowCover01=0; waterFrozen=false`；`RecalculateSeaConnectivity` 对每个非陆地水体连通组 BFS 统计是否接触地图边界，不触边 → 组内 `isLake=true`。
- `RiverAvulsion`：新河道/断流地块重置季节状态；`GameWorld.Simulation` 的改道回调对 old/new 地块 `MarkClimateDirty`。
- 消费：
  - `TerrainConditions.FromTile` 复制 `IsWaterFrozen/IceCover01/SnowCover01/CurrentTempC/IsLake`；
  - `CrossingMultiplier`：封冻水面 0.2（湖面 0.25）；封冻河流 0.65；`RequiresBoat` 对封冻水面不再强制船；
  - `TransportUnit.MoveSpeedMultiplier`：封冻非陆地 0.15（慢行冰面，不再 0.05 无船）；
  - `BarrierSystem.CalculateBaseMovementCost`：封冻河流无路 1.15 替代 1.5。
- 已知边界：`PathfindingSystem.PathTile` 仍只看旧字段（`isOcean/isCoastal/...`），未纳入冰面路径；行军主路径经 `Army.MoveTick→TransportUnit→TerrainConditions` 已受封冻影响。`PlanetClimateSimulator` 的 `RecalculateDirty` 重算气候后会调用 `ApplyAnnualClimate`，但已初始化地块的季节状态要等下一季 `UpdateForSeason` 才刷新（不会崩，存在最多一季的显示/生效滞后；后续可在 dirty 时立即重算季节状态）。`CurrentTemp` 在海陆变化重置后当前为 0 直到下一季——已记录为待改进。

## 6. 地质变迁（P7.5 第一步）

- `TileData` 新增 `plateId`（板块编号）与 `plateBoundary`（是否板块边界），`PlanetTerrainGenerator` 从既有 `SphericalVoronoi` 网格及边界数组写入；不改变生成期构造结果。
- `GeologicalChangeRules`：
  - `EpochYears=100`、`ClimateDirtyDelta=0.0005`；`BoundaryUpliftPerCentury=0.0015`、`ErosionPerCentury=0.0007`、`RiverDepositionPerCentury=0.0004`、`MinLandElevation01=0.02`；
  - `NextLandElevation(elev, slope, precip, isRiver, plateBoundary, years)`：边界抬升 + 负侵蚀（坡度/45 × 降水/1200 均钳制）+ 低地（elev<0.45）河流沉积；结果钳 [0.02,1]；非陆地不应调用；
  - `ShouldMarkClimateDirty` 变化 ≥0.0005 才重算。
- `GeologicalDynamics.ApplyEpoch(tiles, years, changedIndices)`：遍历地块，只改陆地 `elevation01`（低于 0.0005 的微小变化仍累积写入、但不标脏），`changedIndices` 记录达阈值的脏块索引、返回脏块数；`years<=0` 直接 no-op；不做 biome/气候直接写入。
- `GameWorld.Simulation.RegisterSimulationSchedules`：
  - 新增 `geology.epoch.century`（LongTerm，priority 10，LongTerm=DaysPerYear 触发）；guard `currentYear > 0 && currentYear % 100 == 0`；调用 `ApplyEpoch(tiles, 100, changed)`，逐个 `_worldMapSimulation.MarkClimateDirty`，`GeologyEpochCount++`，记编年史 `geology_epoch`；
  - 河流改道 `hydrology.avulsion.yearly` 成功后对 old/new tile 重置季节状态并 `MarkClimateDirty`；
  - `WorldMapSimulationSystem.RecalculateDirty` 在后续 dirty tick 调 `PlanetClimateSimulator.RecalculateDirty` 重算气候/群系。
- 明确归入 P7.5 后续：**海平面变化**（改海陆/Coast 分布）、**板块漂移方向与速度**（`plateId` 已就绪但无运动矢量）、造山带侧向迁移、侵蚀沉积与河道改道长期耦合、冰盖/冰川质量平衡、干旱化/气候带整体迁移；`docs/plan-v3/P7_TIME_SCALE_WORLD_DETAIL_PLAN.md` 的 P7.5 状态同步标注“部分完成（陆地高程演化）”。

## 7. 实现文件

### 新建
- `Assets/Scripts/Core/MyriadCreation.Core.Data/TerrainCategoryRules.cs`（+meta）
- `Assets/Scripts/Core/MyriadCreation.Core.Data/CryosphereRules.cs`（+meta）
- `Assets/Scripts/Core/MyriadCreation.Core.Data/GeologicalChangeRules.cs`（+meta）
- `Assets/Scripts/World/MyriadCreation.World.Terrain/GeologicalDynamics.cs`（+meta）
- `verifier/v91/TerrainDynamicsCheck.csproj`、`Program.cs`、`ACCEPTANCE.md`
- `verifier/runs/v91-runs.log`

### 修改
- 核心/数据：`GameEnums.cs`（删 `TerrainTacticType`，增 `TerrainCategory`/`ArmyModifierContext`）、`TileData.cs`（`isLake`/季节冰雪/板块字段）、`BiomeDef.cs`（`terrainCategory`）、`BiomeRegistry.cs`（`GetTerrainCategory`）、`Biomes.json`（92 条 `terrainCategory`）。
- 世界生成/气候/水文：`PlanetTerrainGenerator.cs`（板块写入）、`SeaLandGenerator.cs`（内陆湖+季节状态重置）、`PlanetClimateSimulator.cs`（季节温度/封冻/积雪）、`RiverAvulsion.cs`（季节重置）。
- 内容与军务修正：`ArmyModifierDef.cs`（context/情境解析/27 条内置）、`ArmyModifierRules.cs`（攻坚槽/context 重载/推荐/描述）、`ArmyModifiers.json`（27 条）。
- 兵种/战斗/世界：`UnitDef.cs`、`UnitCatalog.cs`、`UnitCombatRules.cs`、`Units.json`（舰船 7→8）、`GameWorld.Core.cs`（fallback profiles 迁到 TerrainCategory，Fortress→Hill、Amphibious→Coast）、`Army.cs`（TerrainCategoryRules + GetTerrainContext + context 调用）、`TerrainConditions.cs`、`TransportUnit.cs`、`BarrierSystem.cs`、`GameWorld.Simulation.cs`（百年地质/改道脏块）、`GameWorld.Core.cs`（GeologyEpochCount）。
- 测试：`Tests/EditMode/ArmyModifierRulesTests.cs`（5 用例，含攻坚情境）、`UnitCombatRulesTests.cs`、`UnitContentTests.cs`、`UnitCultureLinkageTests.cs`。
- 验证器：`verifier/v86/v87/v88/v89/v90` 适配；`verifier/v90/ACCEPTANCE.md` 标注 D263 迁移（通过本文件与 v91 ACCEPTANCE 追溯）。

## 8. 验证与验收

- `v91` Debug/Release：`TERRAIN_DYNAMICS_CHECK_OK assertions=2493`（见 `verifier/v91/ACCEPTANCE.md`）。
- `v90` Debug/Release：`ARMY_DOCTRINE_CHECK_OK assertions=815`（27 条数据、情境专精/准备、封顶、推荐/描述、源码接线）。
- `v89/v88/v87/v86`：263/194/290/193 断言通过；全量回归与 A2 实测见 `verifier/runs/v91-runs.log`。
- 无 Unity 环境：未跑 Unity 编译、EditMode/PlayMode、整世界存档；严格不声称已跑。

## 9. 未完成与风险

1. **P7.5 后续**：海平面变化、板块漂移方向/速度、造山带迁移、长期气候带迁移未做；D263 只完成陆地高程标量演化接入。
2. **封冻的通路与战斗接线**：`PathfindingSystem.PathTile` 未纳入 `waterFrozen`；`BarrierSystem` 封冻河流 1.15 是局部成本；`TerrainConditions.CrossingMultiplier` 的冰面倍率需由上层调用者实际传入 `IsWaterFrozen`（`FromTile` 已接，但需确认所有调用方都用 `FromTile`）。解冻滞留损失未做（需显式事件，不伪造）。
3. **季节状态时序**：`PlanetClimateSimulator.RecalculateDirty` 后既有季节状态可能滞后一季；`SeaLandGenerator` 水陆切换后 `currentTemp` 暂为 0 至下一季；后续可在 dirty 时立即重算季节相位。
4. **旧档/旧 Mod**：存档若存有旧 `TerrainTacticType` 数值（0..7）需迁移：0..5 数值兼容；旧 6=Fortress 语义改为新 6=Hill、旧 7=Amphibious 语义需改新 8=Coast，需专门存档迁移器；`ArmyModifiers.json` 旧 id `fortress_*`/`amphibious_*` 会被内容加载器视为未知并跳过，需 Mod 提示；D263 未写 Unity 存档迁移器，列入后续。
5. **数值平衡**：27 条中新增 6 条（丘陵/寒地/海岸专精与适应）数值为初版；封冻速率与冰点、地质百年系数为可解释初值，未做长局数值回归。

## 10. 对照大宪章原则

- **定位不窄化**：地形/封冻/地质同时服务大战略（通行与战役）、世界模拟（气候/水文/地貌）、上帝模拟（可编辑陆地与长时演化）、模拟经营（交通/补给/聚落环境）、RPG（军队/角色所处地形与情境的可读因果）；参考重心保持 CK3/DND/BG3，EU5/EU4/Stellaris/通用设计作补充。
- **批判性借鉴**：EU5 封冻“保留因果链、改造半数兵力蒸发为显式风险、拒绝把气候/植被混入地形”；CK3 事件刷屏/BG3 red check/D&D bounded accuracy 争议作为约束（不掷骰、不堆无源事件、不隐藏乘区），不是百分百否定其机制。
- **真实性与可玩性平衡**：92 群系→9 类别映射是真实地理分类的可玩抽象；冰点/冻融速率/封冻阈值与积雪是物候的离散确定性近似；百年抬升/侵蚀/沉积是地质过程的标量近似。
- **因果耦合与代码解耦**：地形/情境两轴正交，`Resolve` 统一解析；`CryosphereRules`/`GeologicalChangeRules` 纯核心可独立验证；`TerrainCategoryRules` 实时分类，无需缓存枚举，地质与改道只标脏不直接写气候。
- **确定性与可解释性**：无 Random、全公式可复算，`Describe`/`Recommend*` 同源；LLM 仅离线辅助设计，不进入运行时。
- **反抽象数值驱动**：27 条数据全部有明确语义（地形/情境/通用教范/通用军况），无“全地形+10%”式抽象叠乘；±40% 封顶与槽位/成本/训练门槛形成取舍。
