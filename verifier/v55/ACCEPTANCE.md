# v55 盟友目标策略与同盟事件验收（D227）

## 范围

- `EventTargetPolicy.AllyRuler = 10`、`EventConditionKind.TargetRealmAllied = 24`、`EventRealmFacts.isAlliedWithActor`。
- `EventConditionEvaluator` 支持 `TargetRealmAllied`（读取 TargetRealm 事实，缺失不成立，negate 正常）。
- 世界层 `BuildEventRealmFacts` 从 `DiplomacyManager.GetAlliancesOfRealm` 判定有效未过期同盟并填 `isAlliedWithActor`；`CollectChoiceEventTargets` 新增 `AllyRuler` 分支枚举有效同盟对方政权并交 `CollectForeignRulers`。
- 内容：`diplomacy.alliance_council`（`targetPolicy=10`、`maxTargets=3`、`kind=24`、`AllTargets` 效果、三个选项）。
- 测试：`KnowledgeAndEventTests.AllyCondition_RequiresAlliedRealmAndTargetPolicyIsAllyRuler`。
- 边界：未实现独立多国组织/议会成员模型；阵营与同盟共用 `Alliance`；未做事件 UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核；D215 兵种仍独立待办。

## 必须满足

1. `AllyRuler` 枚举值 10、`TargetRealmAllied` 枚举值 24。
2. 同盟事实为真时条件成立；非同盟/缺失目标政权事实时不成立；`negate` 切换结果。
3. 带 `AllyRuler` 与同盟条件的事件：同盟目标权重为 5、非同盟目标权重为 0；入队后目标清单与目标政权保留。
4. `Events.json` 合法，含 `diplomacy.alliance_council`（`targetPolicy: 10`、`maxTargets: 3`、`kind: 24`、`optionId: renew_oath`）且无皇帝/可汗硬编码。
5. 源码接线断言覆盖事件定义、条件评估、世界层同盟枚举与同盟事实、EditMode 测试；v55 Debug/Release `ALLIED_REALM_EVENT_CHECK_OK assertions=244 wiring=32`；v46–v54 仍通过；v33–v55 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v55-runs.log`。
