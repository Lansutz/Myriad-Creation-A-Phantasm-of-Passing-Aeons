# v78 验收记录（D250 被动检定与团体检定）

- 日期：2027-01-01
- 命令：`dotnet run --project verifier/v78/GroupPassiveCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 结果：Debug/Release 均 `GROUP_PASSIVE_CHECK_OK assertions=20 wiring=3`。
- 覆盖：被动检定精确/优势+5/劣势-5 部分成功/大成功/概率一致/自定义规则；团体所需成功数 0..5；2 人 0.75、3 人 0.5、混合独立概率与空集；固定修正多数成功/少数失败/全员成功/空团失败/单人等同单项；参与者 id；规则字段与被动复用 outcome 的接线。
- 未做：真实 Unity EditMode/PlayMode 执行（无 Unity 环境）、接入事件/规划门槛。
