# v10 独立复核与处理记录

## 首轮独立 reviewer

审查范围：自然聚落生产／交换／非农分工真实源码、Unity 测试源码和 v10 verifier。reviewer 实际复跑得到 `NATURAL_SETTLEMENT_CORE_CHECK_OK assertions=50 wiring=18`；该数字对应修复前版本。

### 确定问题与处理

1. **建筑门禁空回调绕过（阻断）**：`SettlementProduction.PassesGates` 原先把 `hasBuilding == null` 视为满足 `requiredBuilding`。已改为只有非空回调且返回 true 才放行；`SettlementProductionRuntime` 通过同地块 `BuildingSystem.GetBuildingsAtTile` 的真实 `ActiveBuilding.isComplete` 记录提供门禁。新增空回调、false／true 回调、未完工／完工日步行为断言。`RecipeGateTests` 同步明确掌握革新但没有铁匠铺仍不能炼铁。
2. **农民块拆分停滞（原报告为无限循环）**：原实现反复拆分首个农民块的一半。主执行方核对后确认，循环会由 `amount <= 0.0001f` 退出，reviewer 所述“永久循环”机制不成立；但多个农民块时确实会提前停止、无法完成本批应转人数。已改为每个既有农民块最多拆分一次并保留微量源人口，新增首块 10＋次块 990、90 天转移 45 人及总人口守恒断言。
3. **Unity 生产夹具容量**：首轮 reviewer 未指出的补充自查发现 `NaturalSettlementChainTests` 的日步测试没有实体仓储，真实容量回调会得到 0。已加入真实 102 粮仓节点和完工 Warehouse 设施；没有把容量改回抽象常量。
4. **默认世界测试假设**：默认自然局断言已改为真实采集营地且无成熟聚落；直接考建国规则的测试显式使用无政权、非采集开局的 `settledBaseline`，自然长跑仍保留默认采集起点。

### 未按建议直接修改的项

- reviewer 建议把 `EconomyManager.CreditSettlementTrade` 的 `return` 改为 `continue`，让同区域所有聚落获得贸易积分。未直接采用：一笔区域交付若给所有聚落累计 `tradePower`，会复制交换证据。当前保留既有单一接收聚落语义；更合理的多聚落目的地选择需另行设计，不能用全区域重复计分替代。
- `TryCraftCore` 在原料转移后的理论失败回滚、回滚时并发消费风险保留为残余风险。当前调度为单线程，转移前后使用同一配方、容量和门禁条件；未伪造并发验证。

### 修复后验证与复审边界

- 主执行方实际复跑：`NATURAL_SETTLEMENT_CORE_CHECK_OK assertions=63 wiring=18`，退出码 0；轨迹见 `verifier/runs/v10-runs.log`。
- 后续独立复审启动因账户配额耗尽失败，**没有第二轮 reviewer 通过结论**，不得把本记录写成独立复审无阻断。
- 本记录和独立 .NET 检查均不替代 Unity COMPILE_OK、EditMode／PlayMode、7000 年观测、WebGL、浏览器或发布验收。
