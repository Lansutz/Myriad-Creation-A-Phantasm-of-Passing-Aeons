# v77 验收记录（D249 事件通知分级）

- 日期：2027-01-01
- 命令：`dotnet run --project verifier/v77/NotificationTierCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 结果：Debug/Release 均 `NOTIFICATION_TIER_CHECK_OK assertions=17 wiring=4`。
- 覆盖：空/大小写/空白解析、非法拒绝、默认 standard、ambient 远端不升级、剩余 ≤2 天升级为 standard 且 configuredTier 保持、无过期日/未知剩余不升级、urgent 不降级、空定义 reason；`EventDefinition.messageTier` 字段与校验、`ChoiceEventInboxItem` 字段、世界层 Resolve 接线。
- 未做：真实 Unity EditMode/PlayMode 执行（无 Unity 环境）、UI 呈现与玩家自定义分级。
