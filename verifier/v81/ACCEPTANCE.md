# v81 验收记录（D253 角色状态优劣势来源）

- 日期：2027-01-01
- 命令：`dotnet run --project verifier/v81/ConditionRollSourcesCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 结果：Debug/Release 均 `CONDITION_ROLL_SOURCES_CHECK_OK assertions=18 wiring=1`。
- 覆盖：健康边界 ≤30 给 Prowess/Command 劣势、压力边界 ≥60 给 Social/Scholarship 等心智属性劣势、两类互不串扰（低健康不影响社交、压力不影响体魄）、Overall/Rule 不自动追加、空输入安全、合并结论含来源 id、自定义阈值、固定来源 id、源码接线。
- 未做：真实 Unity EditMode/PlayMode 执行（无 Unity 环境）、自动接入事件评估。
