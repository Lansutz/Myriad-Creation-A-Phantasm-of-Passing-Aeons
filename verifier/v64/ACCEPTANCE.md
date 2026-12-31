# v64 组织领导权争夺与领导权之争验收（D236）

## 范围

- `EventEffectKind.OrganizationSeizeLeadership=22`：行动方夺取目标政权领导且与之共享的组织（detail 可过滤 kindKey）；纳入 `IsRealmScopedChoiceEffect`；世界层 `GetLeaderRealm == targetRealmId` 时 `SetLeaderRealm(id, actorRealm)`。
- 预检：共享组织门禁 + `target_not_organization_leader` / `invalid_target_realm`。
- 内容 `diplomacy.organization_challenge`（`challenge_leadership` Contest 社交 vs 社交 `winsNeeded=2`、`bide_time`），共 21 事件。
- 测试 `OrganizationSeizeLeadership_ContestEffectValidates`。
- 边界：组织投票/表决/竞选/席位等级/弹劾、AI 独立夺权决策、组织-同盟/战争联动、UI/真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种独立待办。

## 必须满足

1. 枚举值 `OrganizationSeizeLeadership=22`。
2. 成员可接任领导且共享组织关系保留；拼点选项定义校验通过。
3. 共享组织事件权重 2，无共享权重 0；Contest 选项 `BuildPreview` 给出 2 项系列赛概率且 `0 < successProbability < 1`。
4. `Events.json` 合法，含 `diplomacy.organization_challenge`、`kind:22`、`challenge_leadership/bide_time`、`winsNeeded:2`，共 21 事件，无皇帝/可汗硬编码。
5. 世界层/预检/内容/EditMode 接线断言齐全；v64 Debug/Release `ORGANIZATION_CHALLENGE_EVENT_CHECK_OK assertions=370 wiring=47`；v46–v63 仍通过；v33–v64 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v64-runs.log`。
