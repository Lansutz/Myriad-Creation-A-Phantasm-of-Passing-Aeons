# D234 组织退出/解散效果与组织生命周期事件

日期：2026-12-31（核心验证通过／未验收）

## 0. 目标

D232/D233 已让多国组织可被创建并被议事事件使用，但组织没有退出、解散的玩法入口（D233 已知边界）。本批补「组织退出」「组织解散」事件效果、共享组织查询 API、选项预检与两条组织生命周期事件，形成「组建 → 议事 → 退出/解散」闭环。

## 1. 管理器 API

- `DiplomaticOrganizationManager.GetSharedOrganizationIds(realmA, realmB)`：返回两政权共同所属的活跃组织 id 列表（排序）；非法政权或同一政权返回空列表。

## 2. 事件效果与预检

- `EventEffectKind.OrganizationLeave = 19`：行动方政权退出与 `TargetRealm` 共享的组织；`detail` 为空表示全部共享组织，非空时按 `kindKey`（忽略大小写）过滤。
- `EventEffectKind.OrganizationDissolve = 20`：行动方政权解散其领导（`leaderRealmId == actorRealm`）且与 `TargetRealm` 共享的组织；同样支持 `detail` 类型过滤。
- 两者纳入 `IsRealmScopedChoiceEffect`；世界层新增 `FindSharedOrganizations(actorRealmId, targetRealmId, kindFilter)`，执行分支分别调用 `RemoveMember` / `DissolveOrganization`。
- 预检（`EvaluateDiplomaticActionEffects/Effect` 改为实例方法以便读取组织管理器）：
  - `OrganizationLeave`：无合法共享组织返回 `no_shared_organization`；
  - `OrganizationDissolve`：共享组织中无行动方领导的返回 `not_organization_leader`。

## 3. 内容（共 19 事件）

- `diplomacy.organization_withdrawal`（退出组织）：`OrganizationMemberRuler(11)`、共享组织条件、条件 `IsRuler/TargetExists/TargetRealmSharesOrganization`；选项 `leave_organization`（确定性，效果 `kind:19 subject:Actor`，关系 -5/信任 -2）与 `stay_in_organization`（关系 +2、压力 +1）。
- `diplomacy.organization_crisis`（组织濒临瓦解）：`OrganizationMemberRuler(11)`、共享组织、关系 < 25；选项 `dissolve_organization`（确定性，效果 `kind:20 subject:Realm`，关系 -8/压力 -1；非领导政权时由预检 `not_organization_leader` 禁用）与 `mend_fences`（社交单检难度 22，成功关系 +6/信任 +3）。

## 4. 测试与验证

- EditMode：`KnowledgeAndEventTests.OrganizationLifecycleEffects_LeaveAndDissolveValidate`（枚举 19/20、共享组织 id 列表排序/空值、退出与解散后共享关系变化、含两效果事件校验）。
- 新增 `verifier/v62/OrganizationLifecycleEventCheck`：覆盖枚举值、`GetSharedOrganizationIds` 排序/边界、退出与解散、事件注册与权重（共享 3 vs 无共享 0）、内容 JSON 与源码接线；Debug/Release `ORGANIZATION_LIFECYCLE_EVENT_CHECK_OK assertions=345 wiring=45`。
- v33–v62 Debug/Release 全量与 A2 结果见 `verifier/runs/v62-runs.log`。

## 5. 未做

- 组织内部投票/等级/领导权更替规则与 AI 独立的组织撤出/解散决策（目前由事件选项触发）；
- 组织与同盟/战争的自动联动；事件 UI、真实 Unity COMPILE_OK/EditMode/PlayMode/整世界存档/WebGL/独立复核（D213 收口未关闭）；
- D215 兵种系统改进仍独立待办。
