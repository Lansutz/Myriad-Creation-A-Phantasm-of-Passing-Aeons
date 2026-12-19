# v26 验证与复核记录

## 实际验证结果

- 水力磨粉最终源码验证：`WATER_MILLING_CORE_CHECK_OK assertions=415 wiring=67`，Debug 与 Release 均退出码 0。继承 v25 的 352＋58，并新增 63 项行为断言和 9 项内容／接线检查。
- 验证工程直接编译执行真实 GoodsRecipe、RecipeCatalog、SettlementProduction、SettlementProductionRuntime、BuildingSystem、AgricultureProductionFactors、AgricultureYield、EconomyManager 及继承源码。真实 RecipeCatalog 从随包 Recipes.json 加载手工与水磨配方，不是以注册桩替代目录行为。
- 行为验证覆盖稳定 id 与旧产物 id 兼容、手工无门禁基线、水磨革新／政权／建筑／河流门禁、优先消耗、每条配方一次、实际扣料与产出、区域接收入库、交付价值、未完工磨坊、无水旧档、河流恢复与再次消失、建筑记录保留，以及既有建造入口。
- D198 后 24 个历史工程全部 exit 0：v25 `352+58`、v24 `295+46`、v23 `262+41`、v22 `231+35`、v21 `164+26`、v20 `147+23`、v19 `106+16`、v18 `72+12`、v17 `295+40`、v16 `35+6`、v15 气候 `105+7`、v15 缓存 `17+3`、v14 `113+26`、v13 `258+36`、v12 `157+21`、v11 `121+15`、v10 `63+18`、v9 `81+12`、v8 `1055+14`、v6 `167+9`、v7 `174+13`、营地仓储 2215、采集营地 2214、SavePolicy 655。
- 架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1549`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。本切片没有新增 Unity 脚本或 meta，GUID 总数不变。

## 失败与修正

- 首轮继承编译发现 v26 桩中的 SettlementMarketEmergence 命名空间无法供真实运行时解析；第二次又暴露 EconomyManager 对 LawHost 的既有 using。最终把市场形成桩对齐真实 World.Settlement，并保留 LawHost 空锚点，没有为通过验证修改产品命名空间。
- 继承验证随后以 352＋58 通过，证明加入 Runtime 后的真实源码可编译。专项首轮出现 C# out 变量明确赋值错误：两个目录查询合在一个条件里导致 waterRice 可能未赋值；拆成两个独立断言后通过，产品行为未改。
- 第一轮 24 项历史回归仅 v14 的接线文本失败，其 113 项生产事务行为断言已全部通过。v14 原检查只识别 `TryCraftCore(market, outputGoodsId…)`；现同时识别新事务的 `TryCraftCore(market, recipe…)`，并继续要求转料失败恢复原库存键。第二轮 24 项全部通过。
- v10／v14 轻量桩只补 recipeId、priority、requiresRiver、按 id 查询、key 解锁查询和河流判定接口；v25 桩只补 key 解锁重载。没有放宽真实产品门禁、库存守恒或旧手工配方断言。
- v25 原工程和验收文件未覆盖；v26 使用独立 Program、Stubs、WaterMillingCoreCheck.csproj、ACCEPTANCE、REVIEW 和运行日志。所有上述失败、修正与成功均追加到 verifier/runs/v26-runs.log。

## 实现复核

1. GoodsRecipe 新增 priority 与 requiresRiver，旧 JSON 缺省值不变。RecipeCatalog 继续负责稳定 id 规范化与首条产物索引；SettlementProductionRuntime 用稳定插入排序执行高优先级配方，同优先级保留目录顺序。
2. SettlementProduction 新 string recipeId 入口直接解析一次配方，并将同一对象传入 ProcessRegionalRecipeCore 与 TryCraftCore；旧 int outputGoodsId 入口保留 DynamicGoodsRegistry 回退和原行为。配方 key 存在时按 key 检查革新引用，否则保留旧货号查询。
3. Recipes.json 保留两条手工基础配方，新增两条 priority=10 的水磨配方。水磨使用既有谷物、磨坊 103 与革新 106；Innovations.json 的 106 保留轮轴 807 前置并添加两条精确 Recipe unlockRefs。
4. BuildingSystem.CanSupportWaterMill 只接受真实河流陆地，既服务 CanBuildBuilding，也由 Runtime 每日传入生产事务。无内容目录回退磨坊补充同一革新 106。河流变化不删建筑，SaveVersion 19 不变。
5. 水磨只在配方加工链内改变实际投入与产出；AgricultureYield、EconomyManager 农业倍率和 NPP 未接水磨字段。区域与聚落仍各持实货，续传与交付只按实际接受量结算。

## 保留边界

新增及修改的 Unity 测试源码尚未由真实 Test Runner 执行；独立 reviewer 因账户配额不可用未启动，没有独立审查结论。本切片不包含水轮流量、落差、季节径流、磨坊维护、劳力分配、传动零件或实测出粉率，不关闭其他作物／畜牧消费者、牲畜全生命周期、长周期平衡或货币欠账。独立 .NET 检查不替代真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器或发布验收。本切片未提交、未推送、未公开发布。
