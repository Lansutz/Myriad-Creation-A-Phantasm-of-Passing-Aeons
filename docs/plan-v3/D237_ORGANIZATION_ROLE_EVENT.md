# D237 组织成员角色与组织内授职事件

日期：2026-12-31（核心验证通过／未验收）

## 0. 目标

组织成员已有 `roleKey` 字段但无管理 API，也没有任何玩法入口改变成员在组织中的角色。本批补成员角色读写/按角色查询、组织授职效果与预检，并新增「组织内授职」事件。

## 1. 管理器 API

- `SetMemberRole(organizationId, realmId, roleKey)`：组织须活跃、政权须为活跃成员；成功修改并返回 true，否则 false。
- `GetMemberRole(organizationId, realmId)`：活跃组织内成员角色，缺失/已解散返回空串。
- `GetMemberRealmIdsByRole(organizationId, roleKey)`：按角色键（去空白、忽略大小写）返回活跃成员政权 id 列表（去重排序）。

## 2. 事件效果与预检

- `EventEffectKind.OrganizationAppointRole = 23`：行动方作为领导政权，为 `TargetRealm` 授予组织内角色。
  - `detail` 格式 `"kindKey|roleKey"`：`kindKey` 为空表示不限组织类型；无 `|` 时整串作 `roleKey`；`ParseOrganizationRoleDetail` 解析。
  - 纳入 `IsRealmScopedChoiceEffect`；世界层执行：对匹配的共享组织且 `GetLeaderRealm == actorRealm` 时调用 `SetMemberRole(id, targetRealmId, roleKey)`。
- 预检：`roleKey` 为空返回 `missing_role_key`；匹配共享组织中无行动方领导的组织返回 `not_organization_leader`；目标非法/同政权仍是 `invalid_target_realm`。

## 3. 内容（共 22 事件）

- `diplomacy.organization_appointment`（组织内授职）：`OrganizationMemberRuler(11)`、权重 2、冷却 360 日、过期 45 日、优先级 3；条件 `IsRuler/TargetExists/TargetRealmSharesOrganization`。
  - `appoint_chair`：确定性，效果 `kind:23 subject:TargetRealm detail:"|chair"` + 关系 +3；非领导政权时被预检禁用。
  - `appoint_observer`：确定性，效果 `kind:23 detail:"|observer"` + 关系 +1。
  - `decline_appointment`：确定性，压力 +1（任何成员均可选）。

## 4. 测试与验证

- EditMode：`KnowledgeAndEventTests.OrganizationMemberRole_AppointAndValidate`（枚举 23、默认 member 角色、非成员/已解散失败、角色修改、按角色查询大小写不敏感、定义校验）。
- 新增 `verifier/v65/OrganizationRoleEventCheck`：覆盖枚举值、角色 API 全边界、快照恢复保留角色、事件注册与权重、内容 JSON 与源码接线；Debug/Release `ORGANIZATION_ROLE_EVENT_CHECK_OK assertions=388 wiring=48`。
- v33–v65 Debug/Release 全量与 A2 结果见 `verifier/runs/v65-runs.log`。

## 5. 未做

- 角色权限语义（主席/观察员表决权、席位等级）、组织投票/弹劾/竞选制度；AI 独立授职决策；
- 组织与同盟/战争的自动联动；事件 UI、真实 Unity COMPILE_OK/EditMode/PlayMode/整世界存档/WebGL/独立复核（D213 收口未关闭）；
- D215 兵种系统改进仍独立待办。
