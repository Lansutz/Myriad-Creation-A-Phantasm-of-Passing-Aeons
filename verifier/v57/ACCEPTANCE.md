# v57 同盟类型参数化与解除同盟效果验收（D229）

## 范围

- `EventEffectKind.DiplomacyBreakAlliance = 16`；`DiplomacyAlliance(15)` 与 `DiplomacyBreakAlliance(16)` 的 `detail` 支持 `non_aggression/defensive/offensive/total/faction`（大小写与连字符兼容，空/未知回落 defensive），`detail="all"` 依次解除五类同盟。
- 世界层新增 `ResolveAllianceEventType`，`ApplySingleChoiceEventEffect` 按解析类型调用 `ProposeAlliance` / `BreakAlliance`，`IsRealmScopedChoiceEffect` 纳入解除同盟。
- 内容：`diplomacy.pact_negotiation.sign_pact` 显式 `detail:"defensive"`；新增 `diplomacy.faction_summit`（`detail:"faction"`，关系≥80）与 `diplomacy.alliance_crisis`（`detail:"all"`，关系<50），共 14 事件。
- 测试：`KnowledgeAndEventTests.DiplomaticBreakAllianceEffect_ValidatesAndUsesDetailType`。
- 边界：选项可见性未预检运行时同盟门槛；`dissolve_alliance` 解除全部类型；未做宣战/计划联动、多国组织/议会模型、事件 UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核；D215 兵种仍独立待办。

## 必须满足

1. `DiplomacyBreakAlliance` 枚举值 16；带 `all`/`faction` detail 的事件定义校验通过。
2. 同盟条件与关系条件事实：关系 60 的盟友满足同盟条件、不满足 `<50` 与 `≥80`；关系 85 的盟友满足 `≥80`。
3. `Events.json` 合法，含 `diplomacy.faction_summit`、`diplomacy.alliance_crisis`、`kind:16`、`detail:"faction"`、`detail:"all"`、`optionId: propose_faction/dissolve_alliance`，且无皇帝/可汗硬编码。
4. 世界层与 EditMode 接线断言齐全；v57 Debug/Release `ALLIANCE_TYPE_ACTION_EVENT_CHECK_OK assertions=259 wiring=36`；v46–v56 仍通过；v33–v57 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v57-runs.log`。
