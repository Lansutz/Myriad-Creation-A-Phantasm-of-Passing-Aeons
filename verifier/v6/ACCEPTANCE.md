# v6 实体仓储、建造与税收守恒验收

## 范围

- 建筑内容表包含 36 条唯一定义；仓储类别、每级容量、升级前置、升级材料与升级工期由真实内容加载链接入。
- 真实世界开工同时核验国库与地块所属区域库材料；失败不产生施工记录，意外扣款失败回补已扣材料。
- 新仓储完工必须形成真实 Warehouse SettlementBlock 与 Warehouse FacilityData，并遵守聚落建筑／设施上限及未完工预留；设施创建失败回滚建筑节点。
- 升级锁定既有有效仓储节点，施工期间保留旧容量，完工只替换同一节点，不新增平行设施；拆除与读档后仍可找到真实承载物。
- 施工记录随既有主世界存档捕获和恢复；孤儿施工计划明确失败，不能伪造完工。
- 区域库按食物、盐、普通货物分别限制新增入库；容量由有效宿主建筑等级与 BuildingDef.capacityPerTier 派生，失效设施不计。
- 真实世界无仓储时采用食物 1000、普通货物 2000、盐 0 的临时分类基线；旧 DTO 缺省保持旧总容量口径，首次出现真实仓储后切换，降容量不删除超装库存。
- 国库金库按实际接受量入库；税收只从地方扣除实际发运量，国家库拒收部分留地方，发运与实收之差为运输损耗，只记录实际入库税收。
- 仓储不套用肥力、市场发展或行政秩序等通用建筑效果。

## 验证边界

- StorageVerticalSlice 直接编译并执行本轮真实 BuildingSystem、TradeCenter、TradeCenterDTO、TreasuryVault、TaxCollectionSystem、EconomyManager 及相关定义源码；外部 Unity／世界依赖使用明确的最小桩，不把该工程称作 Unity Test Runner。
- 内容 JSON 另做真实解析与定义一致性检查；Unity EditMode 测试源码必须同步覆盖内容加载与 AI 建材前提。
- 每次运行追加到 runs/v6-runs.log，包括编译失败、断言失败和成功运行。
- 本版本不冒充 Unity COMPILE_OK、EditMode／PlayMode、WebGL、浏览器或发布结果；这些仍需真实 Unity 环境另行验收。
