# v21 三圃制土地管理增量验收

## 范围

本版本在 v20 农业真实运输之上新增 D193：三圃制 103 必须作为轮作制 102 之后的一次真实土地管理增量，进入既有 AgricultureProductionFactors → EconomyManager → TradeCenter.inventory[0] 产量链。休耕 101、轮作 102 和三圃 103 是连续前置，不得把同一演进链重复包装成三份独立全加成。SaveVersion 保持 19。

## 必须满足

1. 三圃效果必须读取当前地块 ownerRealmId 的真实 InnovationTree.HasInnovation；无政权、无革新树和其他政权不能获得该政权的三圃效果。
2. 三圃只在轮作已经完成时增加一次 0.15 增量；孤立三圃标记不得绕过轮作前置，原四参数 InnovationMultiplier 调用与 D190 既有结果保持不变。
3. 三圃只放大既有劳动—土地—资产—工具产量，不能创造劳动、肥力、NPP、人口、工具或库存；真实零产出、零天数和不可达地块仍不交付、不磨损。
4. 农具区域共享覆盖、重犁实物覆盖、农业运输 0–1 倍率和同一食物库存保持原口径；不新增第二革新状态、第二产量公式或第二库存。
5. 内容验收确认 103 属于农业领域、直接前置为 102 且提供 three_field_system 能力；Unity 测试源码覆盖轮作前置、单次增量及与既有工具／革新的组合，源码存在不等于 Test Runner 已运行。
6. verifier 直接编译真实 AgricultureProductionFactors、EconomyManager 及 v20 全部相关源码，继承 v20 的 147＋23，新增行为、内容、政权隔离和接线检查，并复跑 19 个历史工程与 A2。
7. 所有失败、修正和成功运行均追加到 verifier/runs；不得把独立 .NET 检查写成 Unity、WebGL、浏览器或发布通过。

## 不在本切片内

本切片只关闭三圃制 103 未进入既有农业产量的问题，不关闭马轭畜力、灌溉／梯田水土条件、化肥实物投入、作物／畜牧／磨坊等其他领域接线、长周期数值平衡或货币欠账。独立 reviewer、真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器和发布验收仍需分别实际完成。
