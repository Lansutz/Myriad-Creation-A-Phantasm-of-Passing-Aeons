# v20 验证与复核记录

## 实际验证结果

- 农业运输最终源码验证：`AGRICULTURE_TRANSPORT_CORE_CHECK_OK assertions=147 wiring=23`，退出码 0。继承 v19 的 106＋16，并新增 41 项行为断言和 7 项接线断言。
- 直接编译执行真实 AgricultureTransportAccessibility、TradeRoutePathfinding、BarrierSystem、RiverNavigability、AgricultureYield、AgricultureProductionFactors、EconomyManager 与相关源码；路径成本、运输倍率、区域入库、共享农具需求与磨损均运行真实实现，不以本版本替代桩绕开。
- D192 后 18 个历史工程全部 exit 0：v19 `106+16`、v18 `72+12`、v17 `295+40`、v16 `35+6`、v15 气候 `105+7`、v15 缓存 `17+3`、v14 `113+26`、v13 `258+36`、v12 `157+21`、v11 `121+15`、v10 `63+18`、v9 `81+12`、v8 `1055+14`、v6 `167+9`、v7 `174+13`、营地仓储 2215、采集营地 2214、SavePolicy 655。
- 架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1549`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。新增 AgricultureTransportAccessibility 脚本及 meta 存在，GUID 扫描未发现重复。

## 失败、修正与历史兼容边界

- v20 首轮真实源码检查已通过 147＋23；随后首轮 18 项历史回归有 12 项编译失败，主要是历史 csproj 尚未编译新增 AgricultureTransportAccessibility、十个历史 TradeRoutePathfinding 兼容桩缺少 TryCalculatePathCost，以及 v15 气候 TileData 桩缺少 passable。
- 为继续编译当前 EconomyManager，11 个历史 csproj 加入真实 AgricultureTransportAccessibility；十个历史寻路桩增加明确标注的零成本兼容方法。该方法只保留各历史版本施工前的中性运输语义，不能代替 v20 的真实成本、寻路和交付验收。
- 第二轮历史回归剩 v18、v16、v15 缓存三项编译失败：Program 夹具已经显式设置 passable，但对应 TileData 桩仍缺字段。本次只补齐三个验证桩的 `public bool passable`，18 项随后全部通过；没有删除或放宽历史行为断言，也没有出现行为断言失败。
- 所有首轮失败、兼容修正、最终 18 项回归、v20 复跑和 A2 均追加到 verifier/runs；v15、v16、v18、v19 等受影响版本也保留各自运行记录。

## 实现复核

1. TradeRoutePathfinding.TryCalculatePathCost 逐段验证真实连续路径。陆路复用八方向、1.4142135 对角成本、斜角通行约束和 BarrierSystem 地形／道路成本；水路按真实连续路径步数累计，包含上下船步。断裂、越界、不可通行及非法成本均失败。
2. AgricultureTransportAccessibility 将可达性与实际路径成本转换为 0–1 倍率：区域中心成本 0、倍率 1；一次本地短途集运成本 1 已含在基础单产中；额外成本按 `1/(1+max(0,cost-1)/12)` 衰减，不额外增产。12 点校准常数继续标记 TODO_M05，待自然局长跑校准。
3. EconomyManager 的首次、滚动及失效后缓存同时刷新单产与运输倍率。只有正单产且正运输倍率的地块计入区域共享农具需求、产生工具磨损并向同一 TradeCenter.inventory[0] 交付；不可达地块不交付、不磨损，路径恢复并失效缓存后可重新生产。
4. 营地 AgricultureYield.ComputeForLabor 的本地生产继续直接进入既有本地链，不支付区域运输倍率；没有新增第二食物库存、第二运输队列或平行生产公式。
5. GameWorld 年度气候与 WorldMapSimulationSystem 全量／实际增量重算均先重算真实 passability 再使农业缓存失效。SaveSystem 在全部地块和实体恢复完成后执行同一收尾，不在旧档回填前提前覆盖通行状态。SaveVersion 19 不变。

## Unity 测试源码与保留边界

AgricultureYieldTests 新增真实路径成本、道路改善、不可达不交付与不磨损等 Unity 测试源码；v20 接线检查只确认源码存在，真实 Unity Test Runner 尚未执行，不能记为 EditMode／PlayMode 通过。

独立 reviewer 因账户配额不可用，本轮未启动；没有独立审查报告或“无阻断”结论。本记录仅陈述主执行方实际验证。本切片只关闭农业运输可达性与真实通行初始化；其余农业革新、长周期数值平衡、纸币赎回／挤兑、跨区域汇率和完整物价货币模型仍未完成。独立 .NET 检查不替代 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器或发布验收。本次收尾未进行新的提交或推送，未公开发布。
