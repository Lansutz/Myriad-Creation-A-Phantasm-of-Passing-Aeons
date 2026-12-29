# v56 事件外交动作效果验收（D228）

## 范围

- `EventEffectKind.DiplomacyEmbassy = 14`、`EventEffectKind.DiplomacyAlliance = 15`。
- 世界层 `ApplySingleChoiceEventEffect` 新增两分支：`EstablishEmbassy`（建交）与 `ProposeAlliance(..., AllianceType.DefensiveAlliance)`（防御同盟），限定 `_diplomacyManager` 存在、双方政权 id 合法且不同；`IsRealmScopedChoiceEffect` 纳入两者。
- 内容：`diplomacy.embassy_mission`（遣使通好，未建交且非战争，`open_embassy`/`open_embassy_with_gift`/`send_away`）与 `diplomacy.pact_negotiation`（同盟谈判，已建交、非战争、关系≥30，`sign_pact`/`send_gift`/`observe`），共 12 事件。
- 测试：`KnowledgeAndEventTests.DiplomaticActionEffects_ValidateOnDiplomacyEvent`。
- 边界：`DiplomacyAlliance` 固定防御同盟；未做宣战/计划联动、多国组织/议会模型、事件 UI、真实 Unity/PlayMode/整世界存档/WebGL/独立复核；D215 兵种仍独立待办。

## 必须满足

1. 枚举值 `DiplomacyEmbassy=14`、`DiplomacyAlliance=15`。
2. 带这两种效果的事件定义校验通过。
3. `TargetRealmHasDiplomacy` 与 `TargetRealmAtWar`（取反）按目标政权事实正确评估：已建交和平目标满足，未建交或战争目标不满足。
4. `Events.json` 合法，含 `diplomacy.embassy_mission` 与 `diplomacy.pact_negotiation`、`kind:14/15`、`optionId: open_embassy/sign_pact`，且无皇帝/可汗硬编码。
5. 世界层与 EditMode 接线断言齐全；v56 Debug/Release `DIPLOMATIC_ACTION_EVENT_CHECK_OK assertions=252 wiring=34`；v46–v55 仍通过；v33–v56 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v56-runs.log`。
