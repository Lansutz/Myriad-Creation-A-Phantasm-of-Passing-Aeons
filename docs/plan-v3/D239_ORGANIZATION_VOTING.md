# D239 组织表决权重、动议核算与权重调整事件

日期：2026-12-31（核心验证通过／未验收）

## 0. 目标

补组织内部表决的基础模型：成员表决权重（默认 1、可调）、总权重与简单多数动议核算（纯函数，不依赖存档票据），并新增领导政权调整成员权重的效果与事件。

## 1. 数据模型与管理器

- `DiplomaticOrganizationMember.votingWeight`（默认 1f；Capture/Restore 深拷贝保留）。
- `OrganizationVoteResult`：`organizationId/supportWeight/opposeWeight/abstainWeight/totalWeight/supportMembers/opposeMembers/abstainMembers/passed`。
- `DiplomaticOrganizationManager`：
  - `SetMemberVotingWeight(organizationId, realmId, weight)`：仅活跃组织活跃成员、`weight` 必须为非负有限数（NaN/Infinity/负值拒绝）；成功返回 true。
  - `GetMemberVotingWeight`：活跃组织内活跃成员权重，否则 0。
  - `GetTotalVotingWeight`：活跃成员有效权重之和（已解散返回 0）。
  - `TallyMotion(organizationId, supportRealmIds, opposeRealmIds)`：每个活跃成员按权重计票；同时出现在赞成与反对时按赞成计；弃权计入总权重与弃权统计但不参与胜负；`passed = supportWeight > 0 && supportWeight > opposeWeight`（平票不通过；已解散/空赞成不通过）。

## 2. 事件效果与预检

- `EventEffectKind.OrganizationSetVotingWeight = 24`：行动方作为组织领导政权，设置 `TargetRealm` 的组织表决权重。
  - `detail` 格式 `"kindKey|weight"`（无分隔符时整串作 weight，kindKey 为空不限类型；weight 用不变文化解析）。
  - 纳入 `IsRealmScopedChoiceEffect`；世界层仅对行动方领导的匹配共享组织调用 `SetMemberVotingWeight`。
- 预检：权重非法（NaN/Infinity/负数/非数字）返回 `invalid_voting_weight`；无可匹配的领导政权共享组织返回 `not_organization_leader`；目标非法/同政权仍是 `invalid_target_realm`。

## 3. 内容（共 24 事件）

- `diplomacy.organization_weighting`（调整组织表决权）：`OrganizationMemberRuler(11)`、权重 2、冷却 360 日、过期 45 日、优先级 2；条件 `IsRuler/TargetExists/TargetRealmSharesOrganization`。
  - `increase_weight`：`detail:"|2"`，关系 +3（领导政权时可用）。
  - `reduce_weight`：`detail:"|0.5"`，关系 -3、压力 +1（领导政权时可用）。
  - `keep_weights`：确定性，压力 +1（非领导政权也可选）。

## 4. 测试与验证

- EditMode：`KnowledgeAndEventTests.OrganizationVotingWeight_AndMotionTallyValidate`（枚举 24、默认权重、拒绝非法值、总权重、赞成/反对/弃权计票、平票不通过、重叠票按赞成、快照恢复、已解散行为、定义校验）。
- 新增 `verifier/v67/OrganizationVotingEventCheck`：覆盖枚举值、权重/总权重/动议核算全部边界、快照与解散、事件注册与权重、内容 JSON 与源码接线；Debug/Release `ORGANIZATION_VOTING_EVENT_CHECK_OK assertions=428 wiring=50`。
- v33–v67 Debug/Release 全量与 A2 结果见 `verifier/runs/v67-runs.log`。

## 5. 未做

- 组织投票/弹劾/竞选流程（谁可发起、投票期、票数持久化）、法定人数与超级多数规则、席位等级；AI 独立表决/调整权重决策；
- 组织与同盟/战争的自动联动；事件 UI、真实 Unity COMPILE_OK/EditMode/PlayMode/整世界存档/WebGL/独立复核（D213 收口未关闭）；
- D215 兵种系统改进仍独立待办。
