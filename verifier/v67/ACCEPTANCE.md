# v67 组织表决权重与权重调整验收（D239）

## 范围

- `DiplomaticOrganizationMember.votingWeight` 默认 1 且随快照/恢复保留；`OrganizationVoteResult`。
- 管理器 `SetMemberVotingWeight`（仅活跃组织活跃成员、拒绝负数/NaN/Infinity）、`GetMemberVotingWeight`、`GetTotalVotingWeight`、`TallyMotion`（简单多数，平票不通过，弃权计入总权重不计胜负，重叠票按赞成）。
- `EventEffectKind.OrganizationSetVotingWeight=24`（detail `"kindKey|weight"`，世界层仅行动方领导时设置）；预检 `invalid_voting_weight` / `not_organization_leader` / `invalid_target_realm`。
- 内容 `diplomacy.organization_weighting`（`increase_weight` `|2`、`reduce_weight` `|0.5`、`keep_weights`），共 24 事件。
- 测试 `OrganizationVotingWeight_AndMotionTallyValidate`。
- 边界：投票/弹劾/竞选流程、法定人数/超级多数/席位等级、AI 独立决策、组织-同盟/战争联动、UI/真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种独立待办。

## 必须满足

1. 枚举值 `OrganizationSetVotingWeight=24`。
2. 默认权重 1；负/NaN/无穷/非成员/已解散拒绝；总权重正确；赞成 1 vs 反对 2 不通过、1 vs 1 不通过、1 vs 0.5 通过、无赞成不通过、重叠票按赞成；快照恢复保留权重。
3. 共享组织事件权重 2，无共享权重 0。
4. `Events.json` 合法，含 `diplomacy.organization_weighting`、`kind:24`、`detail:"|2"`、`detail:"|0.5"`、`increase_weight/reduce_weight/keep_weights`，共 24 事件，无皇帝/可汗硬编码。
5. 管理器/世界层/预检/内容/EditMode 接线断言齐全；v67 Debug/Release `ORGANIZATION_VOTING_EVENT_CHECK_OK assertions=428 wiring=50`；v46–v66 仍通过；v33–v67 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v67-runs.log`。
