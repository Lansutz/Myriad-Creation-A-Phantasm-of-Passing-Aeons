# v72 验收记录（D244 事件候选显著性评分与可审计抽取）

- 日期：2026-12-31
- 命令：`dotnet run --project verifier/v72/EventSalienceCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 结果：Debug/Release 均输出 `EVENT_SALIENCE_CHECK_OK assertions=31 wiring=6`。
- 覆盖：
  1. 策略：无重复、单历史 20%、单待决 20%、上限 60%、正权重下限 1、零权重 0、空策略不衰减。
  2. 评分：多候选逐项 effectiveWeight/recent/pending/dampen/解释文本与总权重 20。
  3. 抽取：roll=0/4/13/14/-1 边界、selected 标记、同输入同 roll 确定性一致、空候选、全零权重。
  4. 接线：`EventSalience.cs` 存在；`GameWorld.ChoiceEvents` 暴露 `EventSaliencePolicy EventSalience`、调用 `EventCandidateSelector.Score/Pick`、`BuildEventCategoryRecency`、`rng.Next(totalEffectiveWeight)`；EditMode 测试名已登记；Events.json 全部事件有 category。
- 全量回归：v33–v72 Debug/Release 全过（见 `verifier/runs/v72-runs.log`）。
- A2：`A2_VERIFY_OK files=15 asmdefs=19 guids=1591`；`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。
- 未做：真实 Unity EditMode/PlayMode 执行（本环境无 Unity）、策略 JSON/Mod 配置、UI 明细展示、特质/关系/事态加权 salience。
