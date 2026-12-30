# v59 宣战效果与边境最后通牒验收（D231）

## 范围

- `EventEffectKind.DiplomacyWar = 17`、`EventConditionKind.TargetRealmHasTruce = 25`、`EventRealmFacts.isTruceActive`。
- `BuildEventRealmFacts` 根据 `truceUntilDay/CurrentDay` 填充停战事实；`EventConditionEvaluator` 支持 `TargetRealmHasTruce`（缺失不成立、negate 正常）。
- 世界层 `ApplySingleChoiceEventEffect` 新增 `DeclareWar` 分支，纳入 `IsRealmScopedChoiceEffect`；选项预检新增 `already_at_war` / `truce_active` 原因码。
- 内容：`diplomacy.border_ultimatum`（`NeighborRuler`、关系<20、非战争、无停战、`issue_ultimatum`/`hold_back`，`kind:17`），共 15 事件。
- 测试：`KnowledgeAndEventTests.DiplomacyWarEffect_AndTruceConditionValidate`。
- 边界：未使用战争正当性/战争目标流程、未联动计划系统/军队动员；未做多国组织/议会、事件 UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核；D215 兵种仍独立待办。

## 必须满足

1. 枚举值 `DiplomacyWar=17`、`TargetRealmHasTruce=25`。
2. 停战条件在 `isTruceActive=true` 时成立、false/缺失时不成立且支持 `negate`；非战争条件在和平目标成立、战争目标不成立。
3. 带宣战效果的事件定义校验通过；邻国和平无停战目标权重为 4，停战期目标权重为 0。
4. `Events.json` 合法，含 `diplomacy.border_ultimatum`、`kind:17`、`kind:25`、`optionId: issue_ultimatum`、`detail:"边境最后通牒"`，无皇帝/可汗硬编码。
5. 世界层与 EditMode 接线断言齐全；v59 Debug/Release `WAR_ULTIMATUM_EVENT_CHECK_OK assertions=278 wiring=41`；v46–v58 仍通过；v33–v59 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v59-runs.log`。
