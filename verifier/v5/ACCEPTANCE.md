# v5 研究主链一致性验收

## 范围

- StartResearch 换到不同项目时清零旧项目研究点；重复开始同一项目保留当前进度。
- 既有 InnovationResearchSchedule 在日结时应用当前项目的学习难度与政权主文化亲和，并继续按 deltaDays 折算。
- GameWorld 向同一调度传入真实 cultures 表；不新增第二套研究调度。
- ResearchPlanExecutor 的实际验证速度与突破概率、预估时长一致，读取有效学识而非原始学识。
- 删除零调用的 MonthlyTickProgress 与 InnovationProgressConfig 旧月度模型；旧存档 DTO 仅作兼容保留，不宣称该模型仍在运行。
- 不重复修改 D156 已关闭的 deltaDays 修复，不把 TileData 与 SettlementData 的开发度量纲混用，不在没有新自然局长跑时调整基础研究速率或宣称 5000–7000 年校准完成。

## 验证边界

- ResearchConsistency 直接编译并执行真实 InnovationTree、InnovationResearchSchedule 与相关定义源码，覆盖换项、重复立项、学习难度、文化亲和和 90 日跳步。
- ResearchPlanExecutor 的有效学识由新增 Unity EditMode 行为测试覆盖；本独立工程只核对其真实源码接线，不把静态检查写成该测试已执行。
- 每次运行追加到 runs/v5-runs.log，包括失败运行。
- 本版本不冒充 Unity COMPILE_OK、EditMode/PlayMode、WebGL、浏览器、长周期数值校准或发布结果。
