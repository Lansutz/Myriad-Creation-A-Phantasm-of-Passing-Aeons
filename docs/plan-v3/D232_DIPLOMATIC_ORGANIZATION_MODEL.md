# D232 多国组织模型与组织议事事件

日期：2026-12-30（核心验证通过／未验收）

## 0. 目标

D230/D231 收尾后，「独立多国组织/议会成员模型」仍是事件线长期未做项。双边 `Alliance` 无法表达多个政权共同参加的议事/联盟组织；本批新增独立组织模型、管理器与存档接入，并在事件系统中提供组织成员事实、目标策略与共享组织条件，最后新增「多国组织议事」示例事件。组织所有键均为通用字符串，不内置现实专名或皇帝/可汗等头衔文本。

## 1. 数据模型（State 层）

- `DiplomaticOrganizationMember`：`realmId`、`joinedDay`、`roleKey`（调用方约定，如 member/chair/observer）、`isActive`。
- `DiplomaticOrganization`：`organizationId`、`kindKey`、`nameKey`、`founderRealmId`、`leaderRealmId`、`foundedDay`、`isActive`、`members` 列表。

## 2. 管理器（Systems 层）

`DiplomaticOrganizationManager`：
- `CreateOrganization(kindKey, nameKey, founderRealmId, leaderRealmId, day, organizationId=0)`：创始人必须合法；未指定 id 时自增；默认把创始人加为 member；触发 `OrganizationCreated`。
- `AddMember`（幂等，重新激活已退出成员）、`RemoveMember`（标记成员无效）、`DissolveOrganization`（整组织失活并触发 `OrganizationDissolved`）、`IsMember`。
- 查询：`GetOrganizationsOfRealm(realmId, includeInactive=false)`、`GetOrganizationIdsOfRealm`、`HasSharedOrganization`、`GetLeaderRealm`、`GetMemberRealmIds`（活跃成员去重排序）。
- 存档：`Capture()` 深拷贝、`Restore(list)` 校验 id 并重算下一个 id、`Clear()`。

世界层 `GameWorld.Organizations` 懒加载并在世界初始化时新建；`SaveData.diplomaticOrganizations` 捕获/恢复（旧档为 null 则清空组织表）。

## 3. 事件接入

- `EventRealmFacts.organizationIds`（`HashSet<int>`）：`BuildEventRealmFacts` 始终按 `Organizations.GetOrganizationIdsOfRealm` 填充（行动方与目标政权事实都带）。
- `EventConditionKind.TargetRealmSharesOrganization = 26`：目标政权与行动方政权至少共享一个活跃组织；双方组织集合为空或目标事实缺失时不成立，支持 `negate`。
- `EventTargetPolicy.OrganizationMemberRuler = 11`：枚举与行动方同属活跃组织的其它政权，再按既有 `CollectForeignRulers` 取其执政者。
- 内容：`diplomacy.organization_council`（多国组织议事，共 16 事件）：`targetPolicy=11`、权重 4、冷却 180 日、过期 30 日、优先级 4；条件 `IsRuler`、`TargetExists`、`TargetRealmSharesOrganization`；选项 `propose_motion`（社交单检，成败改关系/信任）与 `listen`（确定性关系 +2、信任 +1）。
- 已知边界：当前基础玩法/世界生成尚未主动创建组织，本批只提供模型/API/事件入口；组织何时由玩法或后续 AI 创建仍需后续接入。

## 4. 测试与验证

- EditMode：`DiplomaticOrganization_MembershipSharedConditionAndRestore`（枚举值、成员增删、解散、快照隔离、恢复后 id 递增、共享组织条件真/假/缺失）。
- 新增 `verifier/v60/OrganizationEventCheck`（基于 v59）：覆盖组织管理器全部 API、快照/恢复/清空、条件评估与 negate、带组织条件事件注册与权重（共享 4 vs 无共享 0）、行动方无组织权重 0、内容 JSON 与源码接线；Debug/Release `ORGANIZATION_EVENT_CHECK_OK assertions=319 wiring=43`。
- v33–v60 Debug/Release 全量与 A2 结果见 `verifier/runs/v60-runs.log`。

## 5. 未做

- 组织创建/解散的玩法与 AI 决策、组织与同盟/战争的自动联动、组织等级/投票/议事冷却等深度规则；
- 事件 UI 控件绘制、真实 Unity COMPILE_OK/EditMode/PlayMode/整世界存档/WebGL/独立复核（D213 收口未关闭）；
- D215 兵种系统改进仍独立待办。
