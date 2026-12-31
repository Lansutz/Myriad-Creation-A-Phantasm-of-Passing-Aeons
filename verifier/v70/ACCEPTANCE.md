# v70 验收（D242 持续事态事件效果与预检）

- 命令：`PROJECT_ROOT=$PWD dotnet run --project verifier/v70/SituationEffectsCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 输出：`SITUATION_EFFECTS_CHECK_OK assertions=14 wiring=4`
- 覆盖：枚举 25/26、EventDefinition 校验（缺 detail/非有限 amount 拒绝）、Events.json 26 条与 court.faction_tension/court.faction_compromise 的 SituationStart/Adjust 效果、世界执行与四项预检原因码、EditMode 与 D242 文档接线。
- 未完成：Approach、事态解决/失败编年史与故事筛选、UI、真实 Unity 验收。
