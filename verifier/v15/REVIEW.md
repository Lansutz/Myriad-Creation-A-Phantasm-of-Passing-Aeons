# v15 验证与复核记录

## 实际验证结果

- 农业气候最终真实源码验证：`AGRICULTURE_CLIMATE_CORE_CHECK_OK assertions=105 wiring=7`，退出码 0。直接执行真实 PlanetClimateSimulator、EcologyModel、WorldMapSimulationSystem 和 AgricultureYield。
- 农业缓存最终真实源码验证：`AGRICULTURE_CACHE_CORE_CHECK_OK assertions=17 wiring=3`，退出码 0。直接执行真实 EconomyManager 与 AgricultureYield，实际区分滚动缓存未刷新和显式失效后的全量重算。
- 首次两项运行都因未传 `PROJECT_ROOT` 在接线阶段 exit 1；行为断言已分别执行到第 86 和第 7 项。传入权威工作区后通过，失败与成功均保留在 `verifier/runs/v15-runs.log`。
- 历史回归全部 exit 0：v8 年度气候 `1055+14`、v9 铸币商队 `81+12`、v13 纸币 `258+36`、v14 生产事务 `113+26`、v10 自然主链 `63+18`、营地仓储 2215、采集营地 2214、SavePolicy 655。
- 架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1547`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。
- 旧 v1／v8 夹具只补充新 `nppInitialized` 字段以继续编译变化后的真实产品源码；旧验收文件和行为断言未改写。

## 实现复核

1. `TileData.nppInitialized` 是主存档既有 `TileData[] tiles` 内的可选 bool。旧 JSON 缺省 false，SaveVersion 保持 19；真正旧档的零 NPP 继续使用 0.5 中性回退，旧档已有正值不变。
2. PlanetClimateSimulator 全量和增量写入、PlanetTerrainGenerator 直接生成都把初始化标志置 true。季节湿度更新不改 NPP 或标志，未标脏地块的值和标志保持不变。
3. 已计算普通陆地零 NPP 不使用旧档回退且不产粮；河流 0.65、海岸 0.45 的既有水土下限单独保留。NaN、Infinity、负 NPP 不被水土下限重新救活。
4. AgricultureYield 拒绝非法劳动、肥力、NPP、开发度和非有限结果；数量溢出或非法输入不产生 NaN／Infinity／负产量。
5. EconomyManager 暴露同一缓存失效入口，重置 primed 与滚动游标。GameWorld 年度入口直接调用；WorldMapSimulationSystem 全量／实际增量气候完成后通过 ClimateRecalculated 回调调用，无气候脏块时不误通知。
6. 本切片没有新增农业库存、人口块、设施或第二套生产公式，区域食物入库、消费和饥荒链保持原样。

## Unity 测试源码

- AgricultureYieldTests 新增真实 JsonUtility 旧 JSON 缺省与往返、已计算零 NPP／旧档对照、河流海岸、非法输入和滚动缓存失效测试。
- AnnualClimateConsistencyTests 增加初始化标志的年度、换季和未标脏隔离断言，以及 WorldMapSimulationSystem 全量／增量／无脏块通知测试。
- 测试源码已纳入 v15 接线检查；真实 Unity Test Runner 尚未执行，不能记为 EditMode 通过。

## 独立复核与保留边界

独立 reviewer 因账户配额不可用，本轮未启动；没有独立审查报告或“无阻断”结论。本记录仅陈述主执行方实际验证。

农场／庄园设施、独立农场／庄园、农田／灌溉建筑参与产量仍是后续欠账；完整农具、革新和运输可达性生产要素未因此关闭。独立 .NET 检查不替代 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器或发布验收；未提交、未推送、未公开发布。
