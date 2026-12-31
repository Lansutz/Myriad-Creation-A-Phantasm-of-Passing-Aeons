# v62 组织退出/解散效果与生命周期事件验收（D234）

## 范围

- 管理器 `GetSharedOrganizationIds(actor, target)`；`EventEffectKind.OrganizationLeave=19`（按 detail kindKey 过滤退出行动方）、`OrganizationDissolve=20`（仅行动方领导的共享组织可解散）。
- 两者纳入 `IsRealmScopedChoiceEffect`；世界层 `FindSharedOrganizations`、`RemoveMember`、`DissolveOrganization`；预检原因码 `no_shared_organization` / `not_organization_leader`。
- 内容 `diplomacy.organization_withdrawal`（`leave_organization/stay_in_organization`）与 `diplomacy.organization_crisis`（`dissolve_organization/mend_fences`），共 19 事件。
- 测试 `OrganizationLifecycleEffects_LeaveAndDissolveValidate`。
- 边界：组织投票/等级/领导权规则、AI 独立撤出/解散决策、组织-同盟/战争自动联动、UI/真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种独立待办。

## 必须满足

1. 枚举值 `OrganizationLeave=19`、`OrganizationDissolve=20`。
2. `GetSharedOrganizationIds` 返回排序的共同活跃组织；无共享/同政权/非法政权返回空；退出一个、解散另一个后共享列表相应变化。
3. 带两效果的选项定义校验通过；共享组织事件权重 3，无共享权重 0。
4. `Events.json` 合法，含 `diplomacy.organization_withdrawal`、`diplomacy.organization_crisis`、`kind:19/20`、`leave_organization/stay_in_organization/dissolve_organization/mend_fences`，共 19 事件，无皇帝/可汗硬编码。
5. 管理器/世界层/预检/内容/EditMode 接线断言齐全；v62 Debug/Release `ORGANIZATION_LIFECYCLE_EVENT_CHECK_OK assertions=345 wiring=45`；v46–v61 仍通过；v33–v62 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v62-runs.log`。
