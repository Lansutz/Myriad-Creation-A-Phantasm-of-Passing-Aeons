# v80 验收记录（D252 选项层优劣势来源接线）

- 日期：2027-01-01
- 命令：`dotnet run --project verifier/v80/ChoiceRollModeWiringCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 结果：Debug/Release 均 `CHOICE_ROLL_MODE_WIRING_CHECK_OK assertions=11 wiring=2`。
- 覆盖：显式优势+附加劣势抵消为普通并保留来源 id；多条优势仍为优势且不叠加；`diceOverride` 自带优势被显式抵消后清模式并重建分布（P(20)=0.05）；`EventOptionDefinition.additionalRollModes` 转换；越界值被 `EventDefinition.Validate` 拒绝；选项/事件定义源码接线。
- 未做：真实 Unity EditMode/PlayMode 执行（无 Unity 环境）、特质/关系来源生成器。
