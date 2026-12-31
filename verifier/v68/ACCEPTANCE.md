# v68 验收（D240 持续事态/进度钟核心）

- 验证命令：`PROJECT_ROOT=$PWD dotnet run --project verifier/v68/EventSituationCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- Debug/Release 输出：`EVENT_SITUATION_CHECK_OK assertions=34 wiring=3`
- 覆盖：定义校验（id/有限值/区间/阈值严格递增）、同政权同定义唯一活跃、双向 Adjust 与阶段一次性触发、跨阈值与 Resolved/Failed 转变、Tick 日期单调与按日漂移、失败边界、确定性与快照隔离、EditMode 与设计文档接线。
- 未完成：Situations.json 目录/Mod 覆盖、GameWorld 每日推进与阶段事件入队、SituationStart/Adjust 效果、Approach、存档 `situations`、UI；真实 Unity 验收未做。
