# v19 验证与复核记录

## 实际验证结果

- 真实商路最终源码验证：`TRADE_ROUTES_CORE_CHECK_OK assertions=106 wiring=16`，退出码 0。继承 v18 的 72＋12，并新增 34 项行为断言和 4 项接线断言。
- 直接编译执行真实 TradeRoutePathfinding、BarrierSystem、RiverNavigability、TradeRoute、Caravan、EconomyManager 与相关源码；道路成本、水体连通、路线修复和商队移动均运行真实实现，不以验证桩替代本版本寻路。
- D191 后 17 个历史工程全部 exit 0：v18 `72+12`、v17 `295+40`、v16 `35+6`、v15 气候 `105+7`、v15 缓存 `17+3`、v14 `113+26`、v13 `258+36`、v12 `157+21`、v11 `121+15`、v10 `63+18`、v9 `81+12`、v8 `1055+14`、v6 `167+9`、v7 `174+13`、营地仓储 2215、采集营地 2214、SavePolicy 655。
- 架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1548`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。新增脚本及 meta 存在，GUID 扫描未发现重复。

## 失败、修正与历史兼容边界

- v19 首次编译同时包含真实 RiverNavigability 和继承的同名替代桩，出现 TransportMode／ClassifyRoute 重复定义；删除替代桩后直接编译真实通航实现。
- 第二次编译暴露验证夹具缺少 BarrierSystem 所需 TileData／SettlementData 字段、SiteMode、Mathf.Sqrt 和整数 Clamp；只补齐真实源码所需的最小夹具依赖，没有修改产品断言。
- 第一次行为运行在断言 48 失败：道路对照夹具仍保留一条更短斜向中路，未隔离道路成本变量。封闭该旁路后，同一断言验证道路真实改变路径选择；没有为通过测试而降低产品寻路要求。
- 十个历史验证工程为继续编译当前 EconomyManager，追加了明确标注的二节点 TradeRoutePathfinding 兼容桩。该桩只保留各历史版本施工前语义，不能代替 v19 的真实寻路验收。
- D191 后首轮历史回归中，v18、v17、v16、v15 缓存、v13、v12、v11、v9、v6、v7 共 10 个工程因兼容桩缺少 Mathf 引用及旧数学桩缺少整数 Clamp 而在编译阶段失败；其余 7 个通过。补齐验证夹具依赖后，17 个工程全部复跑通过，既有行为断言未改写。全部失败与成功均追加在受影响版本 runs 和 v19-runs.log。

## 实现复核

1. 陆路使用八方向 A*，对角成本为 1.4142135，两个正交侧格均可通行才允许对角移动。地形成本直接读取 BarrierSystem.CalculateBaseMovementCost，octile 启发式乘最小地形成本 0.3，避免高估。
2. 水路使用四方向 BFS，起讫点必须是可通行陆地中心，中间节点必须满足 RiverNavigability.IsBoatPassable；路径保留起点、连续水体和终点，经过海域为 Sea，仅河道为 River。新路线继续保持原 ClassifyRoute 的水运优先语义，但不再只写两个端点。
3. IsUsablePath 检查地图、真实中心、首尾节点、逐节点通行性与相邻连续性。EnsureTradeRoutes 对最近候选不可达时继续检查后续候选，而不是创建跨地形路线或提前终止。
4. 经济日步在确保路线前修复旧二节点、断裂或失效路径，复用原 fromRegionId／toRegionId 和 TradeRoute 表。修复成功按比例映射 currentNodeIndex，保留 caravanId、cargo、toSettlementId 与 moveProgress；失败写空节点和 currentEfficiency=0，后续日步可重试。
5. Caravan.MoveTick 拒绝空路径、显式阻断、NaN／Infinity 或非正效率，空路径不再被当作到达。TradeCenterDTO 继续持久化既有完整 nodeTileIndices，不新增第二路线表、第二商队队列或第二库存，SaveVersion 19 不变。

## Unity 测试源码与保留边界

EconomyConservationTests 新增真实中间节点、障碍绕行、不可达、连续水路、旧路线修复和在途商队状态保护测试源码。v19 接线检查只确认这些测试源码存在，真实 Unity Test Runner 尚未执行，不能记为 EditMode／PlayMode 通过。

独立 reviewer 因账户配额不可用，本轮未启动；没有独立审查报告或“无阻断”结论。本记录仅陈述主执行方实际验证。农业运输可达性产量倍率、其余农业革新、长周期数值平衡、纸币赎回／挤兑和完整物价货币模型仍未完成。独立 .NET 检查不替代 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器或发布验收；未提交、未推送、未公开发布。
