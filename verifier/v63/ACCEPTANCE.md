# v63 组织领导权移交与推举领袖验收（D235）

## 范围

- `DiplomaticOrganizationManager.SetLeaderRealm(organizationId, newLeaderRealmId)`（活跃组织 + 合法活跃成员才可接任）。
- `EventEffectKind.OrganizationTransferLeadership=21`：行动方把共享组织中自身领导的组织移交给目标政权，支持 detail kindKey 过滤；纳入 `IsRealmScopedChoiceEffect`；预检 `not_organization_leader` / `invalid_target_realm`。
- 内容 `diplomacy.organization_leadership`（`nominate_successor/remain_leader`），共 20 事件。
- 测试 `OrganizationLeadershipTransfer_RequiresMemberAndValidates`。
- 边界：组织投票/弹劾/等级席位、AI 独立领导决策、组织-同盟/战争联动、UI/真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种独立待办。

## 必须满足

1. 枚举值 `OrganizationTransferLeadership=21`。
2. 非成员/不存在组织/非法政权/已解散组织设置领导失败且不改动；活跃成员接任成功；快照恢复后已解散组织无领导。
3. 带领导权移交效果的事件定义校验通过；共享组织权重 2，无共享权重 0。
4. `Events.json` 合法，含 `diplomacy.organization_leadership`、`kind:21`、`nominate_successor/remain_leader`，共 20 事件，无皇帝/可汗硬编码。
5. 管理器/世界层/预检/内容/EditMode 接线断言齐全；v63 Debug/Release `ORGANIZATION_LEADERSHIP_EVENT_CHECK_OK assertions=360 wiring=46`；v46–v62 仍通过；v33–v63 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v63-runs.log`。
