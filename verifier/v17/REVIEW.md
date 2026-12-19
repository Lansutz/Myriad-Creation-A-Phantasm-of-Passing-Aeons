# v17 验证与复核记录

## 实际验证结果

- 商队目的地最终真实源码验证：`CARAVAN_DESTINATION_CORE_CHECK_OK assertions=295 wiring=40`，退出码 0。继承 v13 的 258＋36，并新增 37 项行为断言和 4 项接线断言。
- 直接编译执行真实 EconomyManager、Caravan、TradeRoute、TradeCenter、SettlementMarket、SettlementMarketEmergence 与相关经济源码，配合最小聚落夹具验证新发货、路线终点、字典逆序、旧 JSON、目的聚落失效、无聚落交付和零实际交付。
- 历史回归全部 exit 0：v16 `35+6`、v15 气候 `105+7`、v15 缓存 `17+3`、v14 `113+26`、v13 `258+36`、v12 `157+21`、v11 `121+15`、v10 `63+18`、v9 `81+12`、v8 `1055+14`、v6 `167+9`、v7 `174+13`、营地仓储 2215、采集营地 2214、SavePolicy 655。
- 架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1547`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。
- 首次 v17 编译因验证桩改用真实市场实现后，产品既有 `MyriadCreation.Simulation.LawHost` using 没有对应命名空间而失败；验证夹具保留空命名空间后通过。失败和成功均追加至 `verifier/runs/v17-runs.log`，历史运行追加至各自 runs。

## 实现复核

1. Caravan 与 CaravanSaveData 都新增可选 `toSettlementId=-1`。新商队在发货时绑定目的聚落；Capture／Restore 显式保留该字段，继续走既有 caravans 主存档段，SaveVersion 19 不变。
2. 目的聚落按路线最后节点选择：精确落点距离为零；无精确落点时按地块空间距离，距离相同以字典键 anchorId 决胜。测试中两种相反 Dictionary 插入顺序均绑定同一聚落。
3. 旧 JSON 缺字段恢复为 -1，并按当前真实路线和聚落补绑定；直接注册或移动中的旧运行时商队也走同一补绑定入口。已绑定 id 不因读档或字典顺序重新分配。
4. 成交结算通过 `_settlements.TryGetValue(caravan.toSettlementId)` 读取唯一目标，并再次核验目标存在、非废墟且属于目的地区域。目标废墟、跨区或缺失时不把财富、tradePower 或市场转记给同区其他聚落。
5. 区域库存交付保持原路径。目的地区域没有聚落时货物仍可入库；目的地满仓、实际接受量为零时不产生财富、交换证据或市场。
6. 本切片没有新增第二库存、运输队列、聚落人口或平行市场体系，只消除原区域级商队到聚落成交证据的不确定性归属。

## Unity 测试源码与保留边界

SettlementLifecycleTests 新增路线终点、多聚落字典逆序、真实入库、财富／市场归属、旧 JSON 补绑定和废墟目标不回退测试；SaveSystemRoundTripTests 增加主存档目的聚落字段及恢复断言。v17 接线检查确认测试源码存在，但真实 Unity Test Runner 尚未执行，不能记为 EditMode 通过。

独立 reviewer 因账户配额不可用，本轮未启动；没有独立审查报告或“无阻断”结论。本记录仅陈述主执行方实际验证。完整路线寻路、运输可达性农业倍率、农具、全部革新和长周期数值平衡仍未完成。独立 .NET 检查不替代 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器或发布验收；不声称公开发布。
