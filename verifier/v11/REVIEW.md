# v11 验证与复核记录

## 实际验证结果

- 最终真实源码验证：`CARAVAN_SHELF_LIFE_CORE_CHECK_OK assertions=121 wiring=15`，退出码 0。
- 历史回归：v9 `81+12`、v6 `167+9`、v7 `174+13` 均通过；A2 为 `files=15 asmdefs=19 guids=1547`，Core←World←Simulation、UI Contracts 与 Save.Runtime 依赖方向保持。
- 两例 Unity EditMode 测试源码已加入 `EconomyConservationTests`，覆盖旧商队 DTO 恢复、实际多天衰减、损失守恒及到货不双重衰减；真实 Unity Test Runner 尚未执行。

## 失败与修正

1. 首次编译缺少 `SettlementData` 命名空间导入，修正验证工程后重跑。
2.  fallback 保质期用例最初误把 `spoilagePerDay=0.25` 当成每日剩余率 0.25；真实剩余率是 0.75。修正测试天数和数学预期，没有修改产品公式。
3. 非法货物测试发现 NaN／Infinity 会污染 `lostTotal`。产品现清理 NaN、Infinity 和负量，非法存量不计入真实损失或交付财富；正常有限货物仍按原指数口径衰减。
4. 真实 DailyTick 夹具最初没有路线节点对应地块，触发数组越界；补足 64 个真实 TileData 夹具。
5. 旧市场桩只创建 `market` 对象、不维护 `hasMarket`，接线断言改读该桩真正可观测的市场宿主；完整市场形成门槛继续由 v1 真实市场验证负责。
6. 满仓滞留夹具最初手工设容量 0，但 DailyTick 会按旧世界农业公式重建容量。改为实体分类仓储和真实耐储口粮占满食物容量，再验证到货不能入库、滞留货物继续衰减。
7. 静态接线首次缺少 `PROJECT_ROOT`，补齐环境变量后完整通过。以上失败、退出码和修正后结果均追加在 `verifier/runs/v11-runs.log`。

## 独立复核边界

独立 reviewer 启动因账户配额耗尽失败，没有独立审查报告或“无阻断”结论。本记录只陈述主执行方实际运行的行为验证，不伪造第二轮独立复审。

## 残余边界

- 商队移动、发车与铸币仍按 tick 近似；只有保质期按该 tick 的实际天数计算。
- 每 tick 顺序为移动／卸货 → 仍在途货物衰减 → 区域库存衰减。刚交付货物只走区域衰减，滞留货物仍留在商队并走在途衰减。
- 非法区域库存的清理不在本切片内；本切片只处理商队货物，未扩大为全经济 NaN 修复。
- 税收／国库流水持久化、纸币发行、金银准备金生产链和贬值政策消费者仍是独立欠账。
- 独立 .NET 验证不替代 Unity COMPILE_OK、EditMode／PlayMode、自然局长跑、WebGL、浏览器或发布验收。
