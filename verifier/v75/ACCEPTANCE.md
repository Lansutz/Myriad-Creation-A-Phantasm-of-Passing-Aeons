# v75 验收记录（D247 优势/劣势骰与选项/事件接线）

- 日期：2026-12-31
- 命令：`dotnet run --project verifier/v75/RollModeCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 结果：Debug/Release 均输出 `ROLL_MODE_CHECK_OK assertions=34 wiring=5`。
- 覆盖：
  1. 分布：普通 d20 P(20)=0.05；优势 P(20)=39/400、P(1)=1/400、P(10)=19/400、均值 13.825；劣势 P(1)=39/400、P(20)=1/400、P(10)=21/400、均值 7.175；分布归一；优势+3 范围 4..23、均值 16.825、加值只加一次；2d6 优势均值提高且归一。
  2. 掷点：同种子优势逐次 >= 劣势且范围合法；同种子可复现；优势+3 掷点范围 4..23。
  3. 选项预览：Advantage/Disadvantage 写入 preview 与 actorProfile.dice；优势成功率 > 普通 > 劣势；EffectiveDice 保留模式；后果预览与优势 band 同源；拼点双方模式分别应用且同属性下行动方优势/对手劣势胜率 > 0.5；EventOptionDefinition.ToChoiceOption 复制双方模式。
  4. 接线：TabletopDice/TabletopChoice/EventDefinition 关键成员与 EditMode 测试登记。
- 全量回归：v33–v75 Debug/Release 全过（见 `verifier/runs/v75-runs.log`）。
- A2：`A2_VERIFY_OK files=15 asmdefs=19 guids=1591`；`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。
- 未做：真实 Unity EditMode/PlayMode 执行（无 Unity 环境）、多来源自动抵消、事件 JSON 实际使用、被动/团体检定。
