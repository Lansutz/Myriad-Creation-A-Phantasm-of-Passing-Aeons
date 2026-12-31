# v65 组织成员角色与授职验收（D237）

## 范围

- 管理器 `SetMemberRole` / `GetMemberRole` / `GetMemberRealmIdsByRole`（活跃组织 + 活跃成员；按角色忽略大小写、去重排序）。
- `EventEffectKind.OrganizationAppointRole=23`（detail `"kindKey|roleKey"`，空 kindKey 不限；世界层仅行动方领导时 `SetMemberRole`）；预检 `missing_role_key` / `not_organization_leader` / `invalid_target_realm`。
- 内容 `diplomacy.organization_appointment`（`appoint_chair` / `appoint_observer` / `decline_appointment`），共 22 事件。
- 测试 `OrganizationMemberRole_AppointAndValidate`。
- 边界：角色权限语义/表决/弹劾/席位等级、AI 独立授职、组织-同盟/战争联动、UI/真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种独立待办。

## 必须满足

1. 枚举值 `OrganizationAppointRole=23`。
2. 创始人默认 `member`；非成员/不存在/已解散组织改角色失败且查询为空；角色可改并可按角色查询（忽略大小写）；快照恢复保留角色。
3. 共享组织事件权重 2，无共享权重 0。
4. `Events.json` 合法，含 `diplomacy.organization_appointment`、`kind:23`、`detail:"|chair"`、`detail:"|observer"`、`appoint_chair/appoint_observer/decline_appointment`，共 22 事件，无皇帝/可汗硬编码。
5. 管理器/世界层/预检/内容/EditMode 接线断言齐全；v65 Debug/Release `ORGANIZATION_ROLE_EVENT_CHECK_OK assertions=388 wiring=48`；v46–v64 仍通过；v33–v65 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v65-runs.log`。
