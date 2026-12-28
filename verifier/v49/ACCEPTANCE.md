# v49 外交关系联动验收（D221）

## 范围

- 目标策略：`EventTargetPolicy.NeighborRuler=8`（地块四邻接政权君主）、`HostileRuler=9`（交战政权君主）；`PickForeignRuler` 统一排序/存活/非自身过滤与当日确定性 RNG。
- 邻接缓存：`GameWorld.ChoiceEvents.EnsureChoiceEventNeighbors(day)` 每日一次扫描陆地地块右/下邻双向写入邻接表（`AddNeighborPair`），`ResetChoiceEventRuntime` 清空，`IsNeighborRealm` 查询。
- 关系事实：`EventRealmFacts` 增 `relationToActor/hasDiplomaticRelations/isAtWar/isNeighbor`；`BuildEventRealmFacts(targetRealm, realm)` 从 `DiplomacyManager.GetRelation/AreAtWar` 与邻接缓存填充。
- 条件：`TargetRealmRelationAtLeast=18`、`TargetRealmRelationBelow=19`、`TargetRealmAtWar=20`、`TargetRealmHasDiplomacy=21`、`TargetRealmIsNeighbor=22`；缺目标政权事实为假。
- 效果：`DiplomacyRelation=12`、`DiplomacyTrust=13` 对 `outcome.realmId` 与 `outcome.targetRealmId` 调用 `DiplomacyManager.ModifyRelation/ModifyTrust`。
- 内容：`diplomacy.envoy_visit` 补关系/信任效果；新增 `diplomacy.border_incident`（`targetPolicy=8`，条件 `IsRuler/TargetExists/TargetRealmIsNeighbor/TargetRealmRelationBelow<25`，联合巡查单检、遣使抗议、退让安抚、当廷对质拼点），`Events.json` 共 8 事件。
- 测试：`KnowledgeAndEventTests` 增 `TargetRealmDiplomaticFacts_DriveRelationAndWarConditions`；无新增脚本/资产，A2 GUID 数不变。
- 边界：未做多目标同时结算、多国组织事件、关系阈值分级/NPC 主动结盟、UI 控件绘制；真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## 必须满足

1. 五类关系/战争/邻接条件按 `selectedRealm` 事实判定，`TargetRealm` 缺事实时为假。
2. `NeighborRuler/HostileRuler` 与 `DiplomacyRelation/DiplomacyTrust` 枚举值稳定为 8/9/12/13。
3. 邻接缓存按日构建、清空与查询存在；世界层构建目标政权事实时传入 `actorRealm` 并填充关系字段。
4. 外交效果仅作用于不同目标政权且管理器存在，调用既有 `ModifyRelation/ModifyTrust`。
5. 内容 JSON 合法、含 `diplomacy.border_incident`、`targetPolicy:8`、`kind:22`、`kind:19`、`kind:12`、`kind:13`；无皇帝/可汗硬编码。
6. 接线断言覆盖 v49 验证器全部 17 条 wiring。
7. v49 Debug/Release `DIPLOMATIC_REALM_EVENT_CHECK_OK assertions=138 wiring=17`；v48 同步新签名后仍 `FOREIGN_REALM_EVENT_CHECK_OK assertions=123 wiring=13`；v33–v49 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v49-runs.log`。
