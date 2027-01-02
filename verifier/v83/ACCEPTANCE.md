# v83 验收记录（D255 属性体系全面迁移）

- 日期：2027-01-02
- 命令：`dotnet run --project verifier/v83/BasicAttributeMigrationCheck.csproj -c Debug|Release -p:PROJECT_ROOT=$PWD`
- 结果：Debug/Release 均 `BASIC_ATTRIBUTE_MIGRATION_CHECK_OK assertions=19 wiring=2`。
- 覆盖：富快照下旧 Social→辩才 90(+4)+社交专长 60(+6)=+10；显式 basicAttribute 覆盖旧映射；显式 specialtySkill；abilityGroup=physique 均值 60；overall 全 12 项均值；旧快照回退旧路径；EventOptionDefinition 字段复制与非法 basicAttribute/abilityGroup 拒绝；EventActorFacts→ChoiceSnapshot 复制基本能力与专长；旧 Scholarship/Rule 映射；Events.json 迁移选项名有效；选项引擎与世界事实源码接线。
- 未做：真实 Unity EditMode/PlayMode 执行（无 Unity 环境）、规划条件与硬编码旧属性入口迁移。
