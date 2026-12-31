# D244 事件候选显著性评分与可审计抽取（2026-12-31）

> 承接 D242/D243 未做的“结构化故事筛选器/显著性评分”。按 `DESIGN_CHARTER.md §0.6–0.7` 与 `RESEARCH_NOTES_SYSTEM_DESIGN.md` 第 9 节执行。

## 1. 现有模块与缺口盘点

- 现有 `Simulation.Events/EventDirector.cs` 已有定义校验、条件评估、冷却（按事件+政权+行动者）、一次标记、待决队列上限、历史记录与确定性权重 `EvaluateWeight`。
- 现有 `Simulation.WorldState/GameWorld.ChoiceEvents.cs` 每日按政权收集候选，使用 `rng.Next(totalWeight)` 做纯权重轮盘，无“同类事件短时间重复”调节；候选评估失败只能从代码推断，没有逐候选评分明细。
- 参考 CK3 原文件反推：`on_action` 分派与事件体积分离、事件级 trigger/option trigger 分工清晰，但 CK3 长期被诟病“事件刷屏/同类重复、通知堆积”；Paradox 官方 Dev Diary #147 讨论过提高冷却、按角色随机屏蔽部分事件、消息设置分级等缓解办法；故事体（storylet）设计研究里，加权随机与 salience 选择是两种基本内容选择架构（Kreminski 2018；Yarn Spinner 2025）。

## 2. 设计目标（对应大宪章原则）

1. **过程优先/反抽象数值驱动（原则 5、11）**：显著性只影响“何时抽到哪个事件”，不改变条件、不修改世界数值、不绕过冷却与一次标记。
2. **确定性与可解释**：同输入同 roll 必同结果；每个候选输出基础权重、近窗口同分类数、待决同分类数、衰减百分比、有效权重与解释文本，可审计。
3. **与现有模块解耦**：评分/抽取为纯规则 `EventCandidateSelector`（只依赖 BCL），世界层只负责从 `EventDirector.History/Pending` 汇总近期统计并调用；不把 CK3 的事件脚本/宏语义搬进来。
4. **不照搬被诟病点**：不引入“随机让事件对某角色永久失效”的黑箱，也不依赖通知设置掩盖刷屏；用可见、可解释、可配置的同类衰减，保持正权重下限 1，避免稀有事件被永久压死。

## 3. 规则

新增 `MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventSalience.cs`：

- `EventSaliencePolicy`：
  - `repeatWindowDays = 180`：同分类已结算历史回溯窗口（天）；`<=0` 表示不按历史衰减。
  - `repeatDampenPercentPerEntry = 20`：每条同分类历史/待决记录降低 20%。
  - `maxRepeatDampenPercent = 60`：衰减上限 60%，避免候选被压到 0。
  - `minimumEffectiveWeight = 1`：正基础权重至少保留 1。
- 统计口径：同一政权内，`History` 中 `resolvedDay` 距今不超过窗口的同分类记录 + `Pending` 中该政权同分类待决事件。无分类（空/空白）不参与衰减。
- `effectiveWeight = max(minWeight, floor(baseWeight * (100 - dampen) / 100))`；`baseWeight <= 0` 保持 0，不进入抽取。
- `EventCandidateSelector.Score(candidates, recency, policy)` 输出逐候选 `EventCandidateScore`；`TotalWeight` 求和；`Pick(scores, roll)` 以 `roll ∈ [0,total)` 选中并清空旧 selected 标记，越界返回 null；`Select` 为组合入口。
- 世界层 `GameWorld.ChoiceEvents.cs` 增 `EventSalience` 策略属性与 `BuildEventCategoryRecency`，每日候选从 `EventDirector.EvaluateWeight` 取得基础权重后交给 `EventCandidateSelector.Score → rng.Next(totalEffectiveWeight) → Pick`，替换原先内联纯权重轮盘；RNG 仍每政权每日只消费一次。

## 4. 测试与验证

- EditMode 测试 `KnowledgeAndEventTests.EventSalience_DampensRepeatedCategoryAndExplainsSelection`：覆盖 20%/60% 衰减、权重下限、异分类不受影响、无分类不衰减、roll 边界、解释文本、确定性复现。
- 新增 `verifier/v72/EventSalienceCheck`：
  - 策略与评分：无重复/单历史/待决/上限/下限/零权重/空策略；多候选评分与总权重 4+10+6=20；解释文本含近窗口/待决计数。
  - 确定性选择：roll=0/4/13/14/-1、selected 标记、同输入同 roll 一致、空候选、全零权重。
  - 接线：`EventSalience.cs` 存在；世界层引用 `EventSaliencePolicy`、`EventCandidateSelector.Score/Pick`、`BuildEventCategoryRecency`、`rng.Next(totalEffectiveWeight)`；EditMode 测试已登记；`Events.json` 所有事件均有 category。

## 5. 未完成 / 后续

- 显著性策略尚为运行时属性，未写入 `Events.json`/Mod 配置；后续可做目录级覆盖与 Mod 支持。
- 未有 UI 展示评分明细；未引入基于角色特质/关系/当前事态的加权 salience（如 Indexter 的事件索引显著性），保持后续 D245+ 可选方向。
- 未做真实 Unity EditMode/PlayMode 运行与独立复核（D213 收口）；D215 兵种系统改进仍独立顺延。
