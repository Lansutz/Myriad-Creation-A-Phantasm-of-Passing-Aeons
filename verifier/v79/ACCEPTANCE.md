# v79 验收记录（D251 多来源优势/劣势抵消）

- 日期：2027-01-01
- 命令：`dotnet run --project verifier/v79/RollModeSourcesCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 结果：Debug/Release 均 `ROLL_MODE_SOURCES_CHECK_OK assertions=14 wiring=2`。
- 覆盖：空/单优/单劣、双优保持优势但不叠加、一优一劣抵消、两劣一优仍抵消（验证非结合律问题）、来源 id 保留与 null/普通忽略、显式 rollMode 参与抵消、`BuildFromValues` 抵消/保持/默认、解析器与两个画像构建器接线。
- 未做：真实 Unity EditMode/PlayMode 执行（无 Unity 环境）、特质/关系/事件来源生成器。
