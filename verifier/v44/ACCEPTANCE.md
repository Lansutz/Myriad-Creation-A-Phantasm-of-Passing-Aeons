# v44 规划大系统 TRPG 检定/拼点核心验收（D216）

## 范围

按用户 2026-12-27 手写第③项及后续澄清「主要是角色之间的拼点，优先完成，贯穿规划大系统（科研/研究/学习/计谋等），支持单项与多轮/多方，人物属性与技能提供点数抽取区间与区间概率」。

- **骰点与分布**：`TabletopDiceExpression` 解析 `NdM±K`（`d20` 视为 `1d20`，限制 1–100 枚、2–1000 面），`BuildDistribution` 逐点精确卷积；`TabletopDistribution` 提供 `ProbabilityOf/Between/Below`。
- **单项检定**：`TabletopCheckRules`（默认 1d20、属性 50 基准每 10 点 ±1、技能 0–100 每 10 点 +1、总修正夹取 [-10,10]、差值 ≥10 大成功、差值 -5..-1 部分成功）；`TabletopCheckProfile` 输出点数范围/均值/修正分解；`TabletopCheckEngine` 输出 `critical_success/success/partial_success/failure` 四段可达区间与精确概率，`isSuccess` 只认成功与大成功。
- **角色画像**：`CharacterCheckProfiles` 用 `CharacterData.GetEffectiveStats`（七维 + 特质/心疾修正）与 `skills[skillId]` 生成修正；支持 `Overall/Rule/Command` 合成能力。
- **角色拼点**：`TabletopContestEngine` 支持 2 人到多方单轮与先胜 N 局系列赛；平局按整轮重掷；给出每方单轮严格胜率、平局率、归一胜率与系列赛胜率（精确状态 DP），实战 RNG 与概率共用同一分布。
- **统一入口与持久化**：`PlanCheckSystem` 由 `GameWorld.PlanChecks` 懒加载暴露，RNG 由 `(world.randomSeed, world.currentDay, stable checkId hash, checkIndex)` 派生；`Plan/PlanSaveData/PlanSystem` 持久化 `lastCheckId/lastCheckBand/lastCheckTotal/lastCheckTarget/lastCheckSuccessProbability/lastContestWinnerId/lastContestRounds/lastContestWinProbability`。
- **真实消费者**：
  - 科研突破 `ResearchPlanSystem.TryDailyBreakthrough`：1d1000 单项检定；`targetBucket = clamp(round(oldChance * 1000), 1, 1000)` 保持旧有每日突破概率，难度 `1001 - targetBucket + profile.modifier` 抵消画像修正，属性/技能仍进入画像并让研究技能 +100 时旧公式 ×1.5；成功后快照写入研究计划。
  - 学习 `ResearchPlanSystem.Learn`：单项 `Scholarship + study` 检定，难度 `7 + 2*(targetLevel-1) + costTier`（`researchCost` 100/500/2000 分四档 0–3）；失败不掌握。
  - 密谋 `IntriguePlanSystem.Execute`：军队戒备仍先判负；否则发起人 `Conspiracy + intrigue` vs 目标 `Conspiracy + counter_intrigue` 的三局两胜拼点；发起人胜 `intrigue_success` 完成，败 `intrigue_exposed` 失败且发起人恶名 +15，并写入编年史与计划快照。
- **未做/边界**：文化演化与事件队列尚未接线（可复用同一 `PlanCheckSystem/TabletopCheckEngine`）；D215 兵种改进仍顺延；默认规则数值为可配置通用基线，未接入内容 JSON；未做真实 Unity COMPILE_OK/EditMode/PlayMode、整世界存档往返、WebGL、独立复核；`IntriguePlanTests` 的旧确定论断言已按新拼点语义改为终局断言，未在 Unity 中实跑。

## 必须满足

1. `2d6+3` 分布范围 5..15、均值 10、和 1、P(7)=3/36、P(<7)=3/36；`1d20` 每面 0.05；非法骰式拒绝。
2. 属性 50/60/40 → 0/+1/-1，技能 7.25/12.5/100 → 0/+1/+10，总修正夹取 [-10,10]。
3. `1d20+6` vs 10：可达 7..26、均值 16.5；四段可达区间按高到低不重叠且连续，概率和 1；大成功 7/20、成功 10/20、部分成功 3/20、失败 0；完整成功概率 17/20。
4. 对称 1d20 双方拼点：严格胜率各 0.475、平局 0.05、归一 0.5、三局两胜各 0.5；三方对称归一各 1/3、系列赛各 1/3；不等修正胜负平与系列赛概率和均为 1，系列赛放大强方优势。
5. 同 seed/checkId/index 复现同一单项检定与拼点结果；`LastSingleCheck/LastContest` 记录最近结果；`RecordSingleCheck/RecordContest` 写计划快照且双方系列赛概率按 contestantId 对齐。
6. 接线断言：科研突破无 `Random.value`、使用 `1d1000` 与 `RecordSingleCheck`；学习有 `study` + 难度函数；（D216b 起同步为选项层）密谋使用 `TabletopChoiceOption` + `ResolveChoiceByAi` + `RecordChoice` + `intrigue_exposed` + `ModifyNotoriety`；计划快照字段贯通 Plan/PlanSaveData/PlanSystem。
7. v44 Debug/Release `TABLETOP_PLAN_CHECK_OK assertions=100 wiring=9`；v33–v45 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1581`；运行轨迹入 `verifier/runs/v45-runs.log`（含 v44 回归）。