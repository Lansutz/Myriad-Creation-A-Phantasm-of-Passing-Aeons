# v20 农业运输可达性与真实通行初始化验收

## 范围

本版本在 v19 真实商路之上新增 D192：农业劳动—土地—资产—工具—革新形成的既有产量，必须再经过生产地块到所属区域真实中心的路径可达性与实际路径成本约束，才进入 TradeCenter.inventory[0]。不得按直线距离、roadLevel 或区域抽象属性直接赠送产量。SaveVersion 保持 19。

## 必须满足

1. 区域中心本地生产的路径成本为 0，可达性为 1；其他地块必须复用 TradeRoutePathfinding 得到真实连续路径，并逐段计算陆路地形／道路成本或水路实际步数成本。
2. 可达性只位于 0–1：本地与短路径不额外增产，路径成本增加时单调不增，不可达、非法路径或非法成本为 0。任何运输倍率都不能凭空创造劳动、肥力、NPP、资产或工具。
3. 不可达地块不能向区域食物库存交付，也不能计入区域共享农具需求或造成工具磨损；路径恢复并使农业缓存失效后可重新交付。
4. 道路只能通过 BarrierSystem.CalculateBaseMovementCost 改变实际路径和成本来改善可达性；相同地形上的直线距离或 roadLevel 本身不是倍率来源。
5. 既有营地 AgricultureYield.ComputeForLabor 的本地采集不经过区域运输倍率；区域农业仍使用同一 TradeCenter 库存，不新增第二运输队列、第二食物库存或平行生产公式。
6. GameWorld 年度气候、WorldMapSimulationSystem 全量／实际增量重算和 SaveSystem 旧档恢复完成后，必须调用 BarrierSystem.CalculatePassability 重算真实 passable，并使农业缓存失效；不得在世界初始化早期覆盖随后回填的旧档地块。
7. 运输状态与既有农业单产使用同一滚动缓存失效节奏；零天数只预热，不入库、不磨损。Unity 测试源码覆盖成本、不可达、道路、恢复、缓存与真实初始化接线；源码存在不等于 Test Runner 已运行。
8. verifier 直接编译真实 AgricultureTransportAccessibility、TradeRoutePathfinding、BarrierSystem、RiverNavigability、AgricultureYield、AgricultureProductionFactors、EconomyManager 与相关源码，继承 v19 全部检查，并复跑受影响历史回归和 A2。
9. 所有首次失败、修正和成功运行均追加到 verifier/runs；不得把独立 .NET 检查写成 Unity、WebGL、浏览器或发布通过。

## 不在本切片内

本切片只关闭农业运输可达性与真实通行初始化，不关闭其余农业革新、长周期数值平衡、纸币赎回／挤兑、跨区域汇率或完整物价货币模型。独立 reviewer、真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器和发布验收仍需分别实际完成。
