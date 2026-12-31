# v76 验收记录（D248 持续事态应对方式取舍预览）

- 日期：2027-01-01
- 命令：`dotnet run --project verifier/v76/SituationApproachPreviewCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 结果：Debug/Release 均输出 `SITUATION_APPROACH_PREVIEW_CHECK_OK assertions=35 wiring=7`。
- 覆盖：
  1. 生命周期：未定义返回 null；未启动 isActive=false/disabledReason=situation_not_active 且列出全部选项不可用；启动后 active、默认基础漂移与无 current；结束 isActive=false/disabledReason=situation_ended 且选项不可用。
  2. 取舍：调停 effectiveDrift=-0.45、daysToFail=9、daysToResolve=-1；施压 effectiveDrift=0、两端 -1；国库 0.01 不够 vs 0.05 刚好可负担；零成本总是可负担。
  3. 当前：SetApproach 切换后 currentApproachKey/currentEffectiveDrift/isCurrent/canClearApproach 同步；调整到解决后结束状态正确。
  4. 天数：正漂移 0.5 从 4 到 8 预计 8 天解决、向失败 -1；零漂移两端 -1。
  5. 接线：核心类型/方法/EstimateDays 与世界层 GetSituationApproachPreview 读取 realm.treasury 委托，EditMode 测试登记。
- 全量回归：v33–v76 Debug/Release 全过（见 `verifier/runs/v76-runs.log`）。
- A2：`A2_VERIFY_OK files=15 asmdefs=19 guids=1591`；`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。
- 未做：真实 Unity EditMode/PlayMode 执行（无 Unity 环境）、UI 面板绘制、多来源漂移贡献与未来阶段事件估算。
