# v66 组织角色条件与主席议事验收（D238）

## 范围

- `EventRealmFacts.organizationRoles`（orgId → 角色集合）由 `BuildEventRealmFacts` 通过 `GetOrganizationsOfRealm` + `GetMemberRole` 填充。
- `EventConditionKind.TargetRealmHasOrganizationRole=27`：`condition.id` 角色键，要求目标在共享活跃组织内拥有该角色（去空白忽略大小写），缺失/空/非共有均不成立，支持 negate。
- 内容 `diplomacy.organization_chair_consultation`（条件含 `kind:27 id:chair`；`consult_chair/bypass_chair`），共 23 事件。
- 测试 `OrganizationRoleCondition_RequiresSharedOrganizationAndRole`。
- 边界：角色权限语义/投票/弹劾/竞选/席位等级、AI 独立决策、组织-同盟/战争联动、UI/真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种独立待办。

## 必须满足

1. 枚举值 `TargetRealmHasOrganizationRole=27`。
2. 条件：共享组织内角色匹配成立；去空白忽略大小写；错角色/空键/非共有组织/无角色映射/缺事实不成立；negate 生效。
3. 角色匹配事件权重 2，无角色或非共有组织权重 0。
4. `Events.json` 合法，含 `diplomacy.organization_chair_consultation`、`kind:27`、`id:"chair"`、`consult_chair/bypass_chair`，共 23 事件，无皇帝/可汗硬编码。
5. 世界层/条件评估/内容/EditMode 接线断言齐全；v66 Debug/Release `ORGANIZATION_ROLE_CONDITION_EVENT_CHECK_OK assertions=403 wiring=49`；v46–v65 仍通过；v33–v66 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v66-runs.log`。
