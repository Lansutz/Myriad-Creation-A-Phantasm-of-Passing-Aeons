# v15 农业气候因果、旧档 NPP 语义与缓存失效验收

日期：2026-12-10。本版本不覆盖或改写 v8、v13、v14 的验收标准。

## 范围

只处理既有“耕作者 × 肥力 × NPP × 开发度 → 区域食物库存 → 口粮消费／饥荒”链中的三个缺陷：真实零 NPP 被旧档回退覆盖、非法农业数值扩散、年度气候重算后农业缓存未失效。不重复建设农业体系，不宣称农场／庄园实体已经参与产量。

## 行为验收

1. `TileData` 有随主存档既有 `tiles` 数组序列化的显式 NPP 初始化状态；旧 JSON 缺省 false，不升存档版本。
2. 真正旧档 `nppInitialized=false && npp=0` 保留既有中性回退；旧档已有正 NPP 时仍使用该值。
3. 地形生成器及真实气候全量／增量重算每次写入 NPP 后均置 `nppInitialized=true`；未标脏地块的值和初始化状态均不被改写。
4. 已计算普通陆地 `nppInitialized=true && npp=0` 不使用旧档 0.5 回退，且不得仅凭肥力与农民继续产粮；正 NPP 对照仍按既有公式产出。
5. 既有河流／海岸最低 NPP 规则作为独立水土条件保留并显式测试，不用普通陆地测试掩盖它。
6. 农民数量、肥力、NPP、开发度中的 NaN／Infinity／负值不得产生 NaN／Infinity 或负产量；非法 NPP 不得被河流／海岸下限重新救活。
7. `EconomyManager.InvalidateCropYieldCache` 使下一次生产完整重算；未失效前滚动缓存保持既有行为，失效后已计算的零 NPP 立即反映到产出。
8. `GameWorld.CalculateClimate` 在统一年度气候重算后调用上述失效入口；世界地图系统全量／增量气候重算也通过实际完成回调使缓存失效；无气候脏块时不误触发，季节湿度更新不得使年度 NPP 或初始化状态变化。

## 验证与回归

- `AgricultureClimate` 直接编译并运行真实 `PlanetClimateSimulator`、`EcologyModel`、`AgricultureYield` 及依赖源码。
- `AgricultureCache` 直接编译并运行真实 `EconomyManager`、`AgricultureYield` 及依赖源码。
- 新增 Unity EditMode 测试源码覆盖旧档／已计算零 NPP、非法输入、河流海岸规则和缓存失效；只有真实 Unity Test Runner 执行后才能标记 Unity 通过。
- 复跑 v8 年度气候、v9 经济、v13 纸币、v14 生产事务及 A2 架构方向；保存所有失败与成功运行。
- 每次运行向 `verifier/runs/v15-runs.log` 追加 UTC 时间、命令、退出码和关键结果；历史工程复跑同时追加对应历史 runs。

## 明确不宣称

- 独立 .NET 源码检查不等于 Unity 编译、EditMode／PlayMode、真实存档 Unity 往返、WebGL、浏览器或发布验收。
- 本切片不保证农业全部平衡完成，不保证所有农业相关字典已治理非法值。
- 农场／庄园设施、独立农场／庄园、农田／灌溉建筑进入产量公式仍是后续欠账。
- 无独立 reviewer 时不得写“独立审查通过”。
