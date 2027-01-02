# v84 验收记录（D256 属性迁移收尾与专长细化接入）

- 日期：2027-01-02
- 命令：`dotnet run --project verifier/v84/AttributeCompletionCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 结果：Debug/Release 均 `ATTRIBUTE_COMPLETION_CHECK_OK assertions=59 wiring=10`。
- 覆盖：新门槛 `BasicAttributeAtLeast/Below`、`AbilityGroupAtLeast/Below`、`SpecialtyAtLeast/Below`、`SpecialtyPracticeAtLeast/Below`、`PerkUnlocked`；旧 `AttributeAtLeast` 新快照下专长优先映射（Management 55）与旧快照回退；Charm→魅力；通用技能门槛；`EventActorFacts` 实践/专精节点复制；事件条件 28–36（基本能力/组/专长/实践/PerkUnlocked）与旧条件专长优先映射；选项/条件/对手字段校验与 `ToChoiceOption` 复制；拼点对手显式新体系字段与预览属性来源；`PlanCheckSystem` 新画像（Memory+Scholarship、专长+通用技能合并修正）、新检定、新拼点请求、`BuildActorSnapshot` 实践/节点；研究/密谋旧属性调用清除与源码接线；`TabletopCheck.cs` 旧“七维”措辞清除。
- 全量：v23–v84 共 60 个验证器 × Debug/Release = 120 项全部 exit=0（见 `verifier/runs/v84-runs.log`）；A2 `A2_VERIFY_OK files=15 asmdefs=19 guids=1591`、`A2_DIRECTION_OK`。
- 未做：真实 Unity EditMode/PlayMode/整世界存档/WebGL（D213 收口）；D215 兵种系统改进；状态来源自动并入选项 `additionalRollModes`。
