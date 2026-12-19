# v19 真实商路寻路与旧路线修复验收

## 范围

本版本在 v18 实物农具验收之上新增 D191：既有 EnsureTradeRoutes 创建的新商路必须包含连续、可通行的真实地块节点；陆路读取地形、坡度、海拔、通行状态与道路成本，水路复用 RiverNavigability 的真实连通水体。旧二节点或失效路线在经济日步中确定性修复，商队继续沿同一 TradeRoute 和 Caravan 主链移动。SaveVersion 保持 19。

## 必须满足

1. 新建商路不能只写起点、终点就跨越中间地形；每个相邻节点必须满足地图邻接，首尾节点分别等于两个真实区域中心。
2. 陆路拒绝不存在、非陆地或不可通行节点；有障碍时选择真实可通行绕行，完全不可达时不创建路线，并继续检查其他候选目的区域。
3. 陆路成本读取既有 BarrierSystem 口径，道路能够改变实际路径成本；不能仅凭直线距离或 roadLevel 加成宣称寻路完成。
4. 水路复用 RiverNavigability.IsBoatPassable，路径包含起讫陆地中心及中间连续可航行水体，运输方式按真实经过河流／海域确定。
5. 旧二节点、端点错误、断裂或失效路线在经济日步中修复；修复不更换 fromRegionId／toRegionId，不复制或清除在途货物，不重置商队 id、目的聚落和移动进度语义。
6. 找不到路径的旧路线必须停止移动与新车发车，路径恢复后可重算；空节点路线不得被当成已经到达。
7. TradeRoute.CalculateEfficiency、InitiateTrades、MoveCaravans 与既有 TradeCenterDTO 继续消费同一路径，不新增第二路线表、第二商队队列或第二库存。
8. Unity 测试源码覆盖完整路径、障碍绕行、不可达、真实水路、旧路线修复与在途状态保护；源码存在不等于 Test Runner 已运行。
9. verifier 直接编译真实 TradeRoutePathfinding、BarrierSystem、RiverNavigability、TradeRoute、Caravan、EconomyManager 与相关源码，继承 v18 全部行为与接线检查，并复跑受影响历史回归和 A2。
10. 所有首次失败、修正和成功运行均追加到 verifier/runs；不得把独立 .NET 检查写成 Unity、WebGL、浏览器或发布通过。

## 不在本切片内

本切片只关闭商路节点缺失与旧路线跨越地形的问题，不关闭农业运输可达性产量倍率、其余农业革新、长周期数值平衡、纸币赎回／挤兑或完整物价货币模型。独立 reviewer、真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器和发布验收仍需分别实际完成。
