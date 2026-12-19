# v4 采集生成独立审查修正验收

## 范围

- 候选人口按 AnchorGenerator 返回的地块与块索引精确移除，不再假定目标永远位于列表末尾。
- 既有块、生成块和生成记录之后追加的块同时存在时，只能移除生成块；记录消费后重复移除必须失败且不改动人口。
- 同一地块存在多个生成记录时，移除低索引块必须同步修正尚未消费记录，后续候选仍能移除自己的目标人口；采集转换参数必须与可移除记录的字典契约一致。
- 公开 GenerateSettlements 入口与完整地形的生成路径一致，服从采集基线、数量上限与人口清理。
- 非 Custom 预设清除采集基线；CreateStandard/Create 与默认预设一样经过 Normalize。
- 默认营地名称编号与实际 campId 一致；恢复营地时重建 NonSerialized 锚点引用。
- 保留 v3 原验收范围；v3 仅做产品签名兼容，不吸收上述新增断言。

## 验证边界

- GenerationReview 直接编译并执行真实 AnchorGenerator 与相关世界数据源码，静态接线只用于 GameWorld、CampManager 和 Unity 测试存在性。
- 新增 Unity 测试源码不等于 Unity Test Runner 已执行；本版本不冒充 COMPILE_OK、EditMode/PlayMode、WebGL、浏览器或发布结果。
- 每次运行追加到 runs/v4-runs.log，包括失败运行。
