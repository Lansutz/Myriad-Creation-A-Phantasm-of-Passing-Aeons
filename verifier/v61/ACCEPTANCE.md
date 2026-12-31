# v61 组织创设事件效果与共议组建验收（D233）

## 范围

- `EventEffectKind.OrganizationFound=18`；`ParseOrganizationEffectDetail` 解析 `"kind|name"`。
- 世界层 `ApplySingleChoiceEventEffect` 创建组织并加入目标政权；纳入 `IsRealmScopedChoiceEffect`；预检新增 `organization_exists` 原因码（并传递行动方组织 id 集合）。
- 内容 `diplomacy.organization_proposal`（`targetPolicy:7`、关系≥20、无共享组织取反；`found_organization` 成功 `kind:18 detail:"council|共议组织"`、`not_now`），共 17 事件。
- 测试 `OrganizationFoundEffect_ValidatesAndCreatesSharedOrganization`。
- 边界：AI 无独立组织创设决策；组织退出/解散玩法、投票/等级规则、UI/真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种独立待办。

## 必须满足

1. 枚举值 `OrganizationFound=18`。
2. 带组织创设效果的事件校验通过；已共享组织/关系不足时权重 0，关系达标且无共享时权重 3。
3. 组织创建并加入目标政权后 `HasSharedOrganization` 成立；重复创建获得新 id。
4. `Events.json` 合法，含 `diplomacy.organization_proposal`、`targetPolicy:7`、`kind:18`、`detail:"council|共议组织"`、`found_organization/not_now`，共 17 事件，无皇帝/可汗硬编码。
5. 世界层/预检/EditMode 接线断言齐全；v61 Debug/Release `ORGANIZATION_FOUND_EVENT_CHECK_OK assertions=329 wiring=44`；v46–v60 仍通过；v33–v61 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v61-runs.log`。
