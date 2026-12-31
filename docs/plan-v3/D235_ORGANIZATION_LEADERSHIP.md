# D235 组织领导权移交与推举领袖事件

日期：2026-12-31（核心验证通过／未验收）

## 0. 目标

D232–D234 的组织线已有组建、议事、退出、解散，但领导权固定为创始政权/手动设置，缺少玩法层入口。本批补管理器领导权规则、领导权移交事件效果、选项预检与「推举组织领袖」事件。

## 1. 管理器规则

- `DiplomaticOrganizationManager.SetLeaderRealm(organizationId, newLeaderRealmId)`：组织须活跃、新领导须为合法政权且是当前活跃成员；否则返回 false 且不改动。对应 `GetLeaderRealm` 仅对活跃组织返回领导政权。

## 2. 事件效果与预检

- `EventEffectKind.OrganizationTransferLeadership = 21`：行动方政权把其在（与 `TargetRealm` 共享的）组织中拥有的领导权移交给目标政权；`detail` 为空表示全部共享组织，非空按 `kindKey` 过滤。
- 纳入 `IsRealmScopedChoiceEffect`；世界层执行：对每个匹配的共享组织，仅当 `GetLeaderRealm == actorRealm` 时调用 `SetLeaderRealm(id, targetRealmId)`。
- 预检：与退出/解散共用组织门禁；若共享组织中无行动方领导的组织，返回 `not_organization_leader` 并禁用选项；目标非法/同政权仍是 `invalid_target_realm`。

## 3. 内容（共 20 事件）

- `diplomacy.organization_leadership`（推举组织领袖）：`OrganizationMemberRuler(11)`、权重 2、冷却 720 日、过期 60 日、优先级 3；条件 `IsRuler/TargetExists/TargetRealmSharesOrganization`；选项 `nominate_successor`（确定性，效果 `kind:21 subject:TargetRealm`，关系 +6/信任 +4；非领导政权时被预检禁用）与 `remain_leader`（压力 +1、关系 -1）。

## 4. 测试与验证

- EditMode：`KnowledgeAndEventTests.OrganizationLeadershipTransfer_RequiresMemberAndValidates`（枚举 21、非成员/不存在/已解散组织接任失败、成员接任成功、定义校验）。
- 新增 `verifier/v63/OrganizationLeadershipEventCheck`：覆盖枚举值、`SetLeaderRealm` 全部边界、快照恢复后已解散组织无领导、事件注册与权重、内容 JSON 与源码接线；Debug/Release `ORGANIZATION_LEADERSHIP_EVENT_CHECK_OK assertions=360 wiring=46`。
- v33–v63 Debug/Release 全量与 A2 结果见 `verifier/runs/v63-runs.log`。

## 5. 未做

- 组织内部投票/表决、多成员竞选/弹劾、等级与席位规则；AI 独立决定移交/接任领导；
- 组织与同盟/战争的自动联动；事件 UI、真实 Unity COMPILE_OK/EditMode/PlayMode/整世界存档/WebGL/独立复核（D213 收口未关闭）；
- D215 兵种系统改进仍独立待办。
