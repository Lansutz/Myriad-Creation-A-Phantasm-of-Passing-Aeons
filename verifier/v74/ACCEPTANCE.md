# v74 验收记录（D246 选项后果预览与检定透明化）

- 日期：2026-12-31
- 命令：`dotnet run --project verifier/v74/OutcomePreviewCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 结果：Debug/Release 均输出 `OUTCOME_PREVIEW_CHECK_OK assertions=39 wiring=6`。
- 覆盖：
  1. 单检：4 条 outcomePreviews 与 bands 一一对齐（bandId/outcome/概率/区间一致），四档概率和为 1；大成功回落成功分支；失败显示 failure 分支摘要与 effectId/effectAmount；成功率仍为成功+大成功概率。
  2. 无分支保底：四档分别回落 success/partial_success/failure。
  3. 确定选项：1 条 deterministic 概率 1 展示结果码/摘要；存在成功分支时优先展示分支与效果载荷。
  4. 拼点：contest_win/contest_loss 两条，概率与 successProbability 对齐且和为 1；正确映射成功/失败分支；Resolve 结果保留 preview。
  5. 接线：TabletopChoiceOutcomePreview/outcomePreviews/BuildOutcomePreview/FindBranch/contest 分支与 EditMode 测试登记。
- 全量回归：v33–v74 Debug/Release 全过（见 `verifier/runs/v74-runs.log`）。
- A2：`A2_VERIFY_OK files=15 asmdefs=19 guids=1591`；`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。
- 未做：真实 Unity EditMode/PlayMode 执行（无 Unity 环境）、UI 控件绘制、被动/团体检定、优势/劣势骰。
