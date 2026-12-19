# v14 验证与复核记录

## 实际验证结果

- 最终真实源码验证：`PRODUCTION_TRANSACTION_CORE_CHECK_OK assertions=113 wiring=26`，退出码 0。继承 v10 的 63 项行为断言与 18 项接线检查，新增 50 项事务／非法数量行为断言和 8 项接线检查。
- 修改后单独复跑 v10：`NATURAL_SETTLEMENT_CORE_CHECK_OK assertions=63 wiring=18`，确认原自然生产、交换、人口分工与城市化口径未回归。
- 受影响经济回归：v13 `258+36`、v11 `121+15`、v6 `167+9`、v7 `174+13` 均通过。
- 架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1547`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。
- 全部命令、时间戳和退出码位于 `verifier/runs/v14-runs.log` 及受影响历史 runs。v14 首次与确定性顺序修正后的复跑均为 exit 0；没有失败记录被省略。

## 实现复核

1. RecipeCatalog.CanCraft 先聚合同种原料再校验；SettlementProduction 使用同一合计口径生成实际扣料计划，避免“校验一套、扣料另一套”。合并顺序按原料首次出现位置固定。
2. ProcessRegionalRecipe 在区域转料前只捕获本批原料键的原数量。转料或二次合成失败时直接恢复原键值，不再通过可能受容量影响的反向 Add 入账来回滚。
3. TryCraftCore 对原料和产物键做局部快照；任何扣料或产物入库失败都恢复。成功路径仍调用既有 SettlementMarket，并在成功后沿用 InnovationTree.AddPractice。
4. 交付先记录双方该产物原数量，再调用真实区域接收入库和聚落扣减；失败恢复双方，成功只按 accepted 报告交付。
5. SettlementMarket 与 TradeCenter 的既有 Mutator 拒绝非法数量和非法计算结果。公开 inventory 字典仍可被其他代码直接写入，因此本项只关闭相关入口与生产链防护，不宣称全项目 NaN 治理完成。
6. 同步事务没有新增锁、并行任务或第二库存。当前主循环单线程假设保持不变；本记录不作线程安全或并发压力测试结论。

## Unity 测试源码

- RecipeTests 新增重复原料合计、NaN 需求和非法库存校验。
- SettlementMarketTests 新增 NaN／Infinity／负数写入与扣减拒绝，以及污染库存不继续写入。
- EconomyConservationTests 新增区域库存相同口径回归。
- 上述测试源码已纳入 v14 接线检查，但真实 Unity Test Runner 尚未执行。

## 独立复核与保留边界

独立 reviewer 因账户配额不可用，本轮未启动；没有独立审查报告或“无阻断”结论。本记录仅陈述主执行方实际验证。

同区域多聚落商队目的地归属仍需独立设计，不能用全区域重复计分替代。完整区域库存非法值治理、农业初级产出和其他主计划欠账保留。独立 .NET 验证不替代 Unity COMPILE_OK、EditMode／PlayMode、自然局长跑、WebGL、浏览器或发布验收；未提交、未推送、未公开发布。
