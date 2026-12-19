# v26 水力磨粉稳定配方、真实河流与库存守恒验收

## 范围

本版本在 v25 化学肥料之后处理 D198：让随包水力磨粉革新 106 与既有磨坊建筑 103 进入真实聚落加工链，同时修复同一产物存在多条配方时，日步重复按产物 id 执行首条配方的缺陷。沿用 RecipeCatalog、SettlementProduction、SettlementProductionRuntime、BuildingSystem、SettlementMarket 与 TradeCenter.inventory，不进入 AgricultureYield，不新增第二生产队列或镜像库存。SaveVersion 保持 19。

## 必须满足

1. GoodsRecipe 新增向后兼容的 priority 与 requiresRiver 内容字段；缺省 priority=0、requiresRiver=false，旧配方和旧 JSON 行为不变。priority 较大者先执行，同优先级严格保持 RecipeCatalog 目录顺序，不能依赖不稳定排序或字典顺序。
2. SettlementProduction 增加按稳定 recipeId 的带门禁 TryCraft／ProcessRegionalRecipe 入口。事务必须直接执行已经选中的配方对象，不能进入事务后重新按 outputGoodsId 取首条。旧 outputGoodsId 重载保持原首条配方选择和无门禁三参调用行为。
3. 配方革新解锁在有稳定 recipeId 时按 Recipe／key 判定；无稳定 key 的旧动态配方才回退产物 id。新增水磨配方的同货号 unlockRefs 不得锁死未配置革新的手工配方。
4. 保留 mill_wheat：小麦 0×1→面粉 100×1 与 mill_rice：稻谷 10×1→米 101×1；两者 requiredInnovation=0、requiredBuilding=0、priority=0、requiresRiver=false，无政权聚落继续基础生产。
5. 新增 watermill_wheat 与 watermill_rice：分别消耗同一谷物 1.0、产出对应加工品 2.0，priority=10、requiresRiver=true、requiredInnovation=106、requiredBuilding=103。革新 106 保留轮轴 807 直接前置，并以 kind=Recipe、对应货号和精确 recipeId 的 unlockRefs 指向两条配方。产出系数是待自然局长跑校准的游戏抽象，不得伪装成实测历史出粉率。
6. 水磨建造和运行共同要求真实 TileData：地块存在、为陆地且 isRiver=true；非陆地、不存在地块、海岸、降水或墒情均不能冒充水磨河流。既有 BuildingSystem.CanBuildBuilding 拒绝无河流磨坊；运行时缺当前政权革新 106、缺同地块完工磨坊 103 或无河流均不得新增水磨投入／产出。旧档完工磨坊失去有效河流后停止水磨，但建筑与手工生产不被删除。
7. 每个聚落每日对每条稳定配方最多执行一次。水磨先于手工消耗真实原料；原料仅够一批时只执行水磨，原料够两批时水磨与手工各执行一次。缺革新、缺建筑、缺河流、缺原料、容量失败或事务失败不得部分扣料；既有成品续传和区域实际接收入库仍沿用既有守恒事务。
8. 日步交付价值仍按本次实际 delivered 与产物 baseValue 记录；同一产物的多条配方只记录各次真实交付，不重复形成财富或市场。水磨效果不得接入 AgricultureYield、NPP、农田资产倍率或化肥覆盖。
9. Unity 测试源码覆盖手工兼容、稳定配方 id、同产物优先级、每配方一次、革新／政权／完工建筑／河流门禁、建造门禁、旧档河流失效及实际库存；源码存在不等于 Test Runner 已执行。
10. verifier v26 直接编译真实 GoodsRecipe、RecipeCatalog、SettlementProduction、SettlementProductionRuntime、BuildingSystem 及 v25 相关源码，从随包 JSON 加载真实配方；继承 v25 的 352＋58 并新增内容、行为和接线检查。复跑全部历史工程与 A2，所有失败、兼容修正和成功均追加到 verifier/runs，不覆盖 v25。

## 不在本切片内

本切片不模拟水轮流量、落差、季节性径流、磨坊维护、劳力分配、传动零件或真实出粉率实验；不关闭作物／畜牧其他消费者、牲畜全生命周期、长周期平衡或货币欠账。独立 reviewer、真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器和发布验收仍需分别实际完成。
