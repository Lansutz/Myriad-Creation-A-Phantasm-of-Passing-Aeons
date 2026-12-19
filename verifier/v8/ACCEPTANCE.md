# v8 年度／季节气候统一验收

## 继承与新增范围

- 继承 v1–v7 的架构方向、存档、生成、采集、研究和仓储验收，不覆盖任何历史版本或运行轨迹。
- 生成期与地形重算共用 `AnnualClimateModel` 的年度基础温度和主气候带分类；`PlanetTerrainGenerator` 原公共方法保留为共享模型包装。
- 全量与增量年度重算统一经过 `PlanetClimateSimulator` 和真实 `AtmosphericCirculation`，不得再由 `GameWorld` 维护第二套环流、湿度与群系流程。
- 年度重算按当前地形、海陆、海岸、坡度与配置重新推导年均温、年降水、气候带、Holdridge 群系、肥力、移动成本与 NPP；海地块肥力为零。
- 增量重算只能应用标脏地块的年度状态，未标脏地块即使设有哨兵值也不得被覆盖。
- 换季复用同一环流模型和配置，但只能更新当季空气／土壤湿度等派生状态；不得改写 `annualTemp`、`annualPrecipMm`、`climateZone`、`biome`、年度肥力、NPP、年积温和年无霜期。
- `GenConfig.ApplyToGCM` 与全局温度偏移通过委托注入 World 层，不新增 World → Simulation／Content 依赖；删除零调用旧 `DetermineBiome` 与第二套年度公式。
- Unity EditMode 测试源码覆盖上述不变量、共享分类器、地形高程重算和增量隔离；源码存在不代表 Unity 已执行。

## 验证边界

- AnnualClimate 直接编译并执行真实 AnnualClimateModel、AtmosphericCirculation、PlanetClimateSimulator、HoldridgeBiomeClassifier、BiomeAttributes、EcologyModel、GameCalendar 与相关枚举源码。
- 最小桩只替代 Unity 数学／日志／颜色、WorldConfig、TileData 和 SeaLandGenerator 等外部引擎或世界依赖。
- 所有成功与失败运行追加到 `runs/v8-runs.log`；v1–v7 日志保持原样。
- 本版本不冒充 Unity COMPILE_OK、EditMode／PlayMode、WebGL、浏览器或发布结果。
