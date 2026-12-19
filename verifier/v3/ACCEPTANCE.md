# v3 采集基线与初始开发度验收

## 范围

- 默认自然开局使用既有 CampManager 生成可演化采集营地；成熟沙盒保持村镇、农场和庄园生成。
- 初始开发度由人口与选址条件推导；采集候选不预置市场、港口、堡垒或成熟生产聚落。
- 采集营地使用真实植物采集、狩猎、捕鱼和既有仓储，不把农业产出伪装成采集。
- 植物产出同时受剩余植被和接收容量约束；实际收获才扣植被，耗尽后不得按 NPP 当场重置。
- 候选人口转入 CampData 后不得在地块人口块中双写；被数量上限裁掉的候选也不得留下人口；营地沿用既有永久度和聚落演化链。
- 保留 v1、v2 历史验收；每次运行追加到 runs/v3-runs.log。

## 验证边界

- ForagerCamp 与 GenerationBaseline 直接编译并执行真实产品源码；轻量夹具只替代 Unity 和无关领域类型。
- Unity 测试源码位于 WorldGenerationSmokeTests、SettlementLifecycleTests、EcosystemTests。
- 独立 .NET 检查不冒充 Unity COMPILE_OK、EditMode/PlayMode、WebGL、浏览器或发布验收。
- 长期城市形成年份与 5000–7000 年校准带不在本版本已通过结论内。
