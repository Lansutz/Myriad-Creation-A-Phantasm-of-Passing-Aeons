# D238 组织角色事件条件与与主席议事事件

日期：2026-12-31（核心验证通过／未验收）

## 0. 目标

D237 的成员角色此前只是数据与效果，没有条件读取入口。本批把角色接入事件条件：按「目标政权在与行动方共有的某活跃组织中拥有指定角色」判定，并与 D237 的授职事件形成前后链（授职 chair → 主席议事事件可触发）。

## 1. 事实与条件

- `EventRealmFacts.organizationRoles`：`Dictionary<int, HashSet<string>>`（组织 id → 该政权在这些组织中的角色键集合）；世界层 `BuildEventRealmFacts` 新增从 `Organizations.GetOrganizationsOfRealm(realmId)` + `GetMemberRole` 填充。
- `EventConditionKind.TargetRealmHasOrganizationRole = 27`：`condition.id` 为角色键（去空白、忽略大小写）。判定要求：目标政权事实中某组织角色集合包含该角色，且该组织 id 同时存在于行动方政权事实的 `organizationIds`（隐含共享活跃组织）；空角色键、缺失映射/事实不成立，支持 `negate`。

## 2. 内容（共 23 事件）

- `diplomacy.organization_chair_consultation`（与组织主席议事）：`OrganizationMemberRuler(11)`、权重 2、冷却 360 日、过期 45 日、优先级 3；条件 `IsRuler/TargetExists/TargetRealmSharesOrganization`、`TargetRealmHasOrganizationRole id="chair"`。
  - `consult_chair`：确定性，关系 +3、信任 +2。
  - `bypass_chair`：确定性，压力 +1、关系 -2。

## 3. 测试与验证

- EditMode：`KnowledgeAndEventTests.OrganizationRoleCondition_RequiresSharedOrganizationAndRole`（枚举 27、命中/去空白忽略大小写/错误角色/空键/非共有组织/缺映射/缺事实/negate）。
- 新增 `verifier/v66/OrganizationRoleConditionEventCheck`：覆盖枚举值、条件全部正反例、事件注册与权重（角色匹配 2、无角色/非共有组织 0）、内容 JSON 与源码接线；Debug/Release `ORGANIZATION_ROLE_CONDITION_EVENT_CHECK_OK assertions=403 wiring=49`。
- v33–v66 Debug/Release 全量与 A2 结果见 `verifier/runs/v66-runs.log`。

## 4. 未做

- 角色权限语义、组织投票/弹劾/竞选/席位等级；AI 独立组建/授职决策；
- 组织与同盟/战争的自动联动；事件 UI、真实 Unity COMPILE_OK/EditMode/PlayMode/整世界存档/WebGL/独立复核（D213 收口未关闭）；
- D215 兵种系统改进仍独立待办。
