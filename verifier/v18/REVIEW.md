# v18 验证与复核记录

## 实际验证结果

- 实物农具最终真实源码验证：`AGRICULTURE_TOOLS_CORE_CHECK_OK assertions=72 wiring=12`，退出码 0。继承 v16 的 35＋6，并新增 37 项行为断言和 6 项接线断言。
- 直接编译执行真实 AgricultureYield、AgricultureProductionFactors、EconomyManager、TradeCenter、SettlementProduction 与相关内容源码；内容检查用 System.Text.Json 读取实际 Goods、Recipes、Innovations JSON，而不是复制一份验收用定义。
- 历史回归全部 exit 0：v16 `35+6`、v15 气候 `105+7`、v15 缓存 `17+3`、v14 `113+26`、v13 `258+36`、v12 `157+21`、v11 `121+15`、v10 `63+18`、v9 `81+12`、v8 `1055+14`、v6 `167+9`、v7 `174+13`、营地仓储 2215、采集营地 2214、SavePolicy 655。
- 架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1548`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。
- 首次历史复跑中，v6、v7、v9、v11、v12、v13、v17 七个验证工程因各自 AgricultureYield 桩缺少新 `AgriculturalLabor` 查询而编译失败。上述桩的农业产量原本恒为零，因此只补充同口径的零劳动查询，没有修改产品行为或历史断言；修正后七项全部通过，`RETRY_FAILURES=0`。失败与成功分别保留在受影响版本的 runs，未改写成首轮通过。

## 实现复核

1. Goods.json 与 GameWorld 缺省目录均定义设备类铁农具 72。`forge_farm_tools` 复用既有 SettlementProductionRuntime／SettlementProduction 主链，消耗铁 52 与加工木材 31，要求犁耕 921 和真实完工铁匠铺 200；革新 921 的 unlockRefs 指向配方键与货号 72。
2. AgricultureProductionFactors 以区域内有实际农业产出的地块劳动计算工具需求，每 50 名农民需要一套工具。200 名农民共享一套工具时覆盖率为 0.25，工具倍率为 1.125；同一库存不会按地块分别满额生效。
3. 区域工具倍率只放大既有 AgricultureYield 产出。零天数只预热缓存，无劳动、真实零 NPP、非法库存或非法天数不产生食物或工具磨损。
4. 磨损按实际投入使用套数计算，每组每年 0.20，生产后从既有 TradeCenter.inventory[72] 扣除；没有使用或没有工具时不扣库存。旧档没有新增字段，SaveVersion 19 不变，无工具时保持 v16 行为。
5. 轮作 102、犁耕 921 分别提供 0.10、0.15 知识加成；重犁 104 的 0.20 加成乘以真实工具覆盖率，零覆盖时实物效果为零。革新状态读取既有 InnovationTree.HasInnovation，无政权地块不读取政权革新，但仍可使用真实区域农具。
6. 本切片没有新增工具点数、第二农具库存、第二生产队列、第二革新表或独立聚落专属奖励。

## Unity 测试源码与保留边界

AgricultureYieldTests 新增区域共享、实际产量、磨损、零天数、真实不毛和革新组合测试；RecipeGateTests 新增材料、革新、铁匠铺门禁及真实入库测试；GoodsContentTests 与 InnovationUnlockRefTests 已纳入新货号。v18 接线检查只确认这些测试源码存在，真实 Unity Test Runner 尚未执行，不能记为 EditMode／PlayMode 通过。

独立 reviewer 因账户配额不可用，本轮未启动；没有独立审查报告或“无阻断”结论。本记录仅陈述主执行方实际验证。其余农业革新、运输可达性、完整路线寻路和长周期数值平衡仍未完成。独立 .NET 检查不替代 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器或发布验收；不声称公开发布。
