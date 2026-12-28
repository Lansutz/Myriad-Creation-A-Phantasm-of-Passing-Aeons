# v46 知识分层与事件选项框架验收（D217 / D218）

## 范围

- **D217 个人认识层**：`CharacterAcquaintance`（首见日/末见日/见面次数/来源）；`CharacterAcquaintanceSystem.Meet` 双向写入、拒绝自己与死者、`Knows` 判断、`MeetCourt` 只让君主个人认识配偶/在任官职/行政区划持有人且不写政权知识；`CharacterData` 关系写入自动补认识，`KnowsCharacter` 兼容正式关系；`CharacterSaveData` 五段并行数组往返与旧档空段兼容。
- **D217 政权人物知识头衔挂接**：`KnownCharacterInfo.viaTitle` 与存档桥保留；`RealmCharacterKnowledge` 提供君主/配偶/官职/行政区划头衔挂接与 `SyncAll`；`CharacterManager` 初始统治者/配偶走头衔挂接，显贵与初始宫廷侍从不再自动写入政权知识；`OfficeSystem` 补缺与 `GameWorld.Simulation.AssignAdminHolders` 写入头衔挂接并让君主个人认识；`SaveSystem` 读档 `SyncAll` 补齐。
- **D217 地理地图知识分层**：`MapKnowledgeLayer`（`Reach=1/Route=2/Settlement=4/Political=8`）；旧 `MarkKnown/IsKnown/KnownCount` 保持 `Reach` 兼容语义；新 API 可分层标记/查询/`GetKnownLayers`/`RevealRadius(layer)`/`KnownCount(layer)`；`SeedOwnership` 自有地块为 `Reach|Settlement|Political`、邻地仅 `Reach`；存档 `bitsBase64` 保留旧 `Reach`，`layers` 保存其余层，旧档只恢复 Reach。
- **D218 事件定义与运行态**：`EventDefinition`（作用域/目标策略/权重/冷却/过期/一次标记/优先级/条件/选项/校验）；`EventDirector`（定义注册、条件评估与权重、冷却/一次标记、待决去重、上限 12/单政权 3 与高优先级替换、选项评估委托 `TabletopChoiceEngine`、结果分支与效果按 `resultCode`/`*` 收集、历史 64 条、Capture/Restore）。
- **D218 世界接线、内容与存档**：`EventCatalog` 加载 Base+Mods `Events/Events.json` 并按 id 覆盖；`GameWorld.ChoiceEvents` 每日调度（priority 31）每政权至少间隔 30 日，确定性 RNG 选事件与目标，支持玩家/AI 结算与通用效果（恶名/压力/威望/金/好感/认识/政权知识/编年史/国库/稳定）；`SaveData.choiceEvents` 持久化待决/冷却/一次标记/历史；4 个种子事件（`court.petition`、`realm.treasury_crisis`、`court.scholar_offer`、`court.rumor`）JSON 通过分支/效果对应检查。
- **测试**：新增 EditMode `KnowledgeAndEventTests.cs`（认识与正式关系分离、地图知识分层往返、EventDirector 条件选项与冷却）及其 `.meta`；新增脚本/目录/JSON 全部 `.meta`。
- **边界**：事件 UI 收件箱面板、完整事件内容库、事件链/前置事件、跨政权外交目标未做；兵种 D215 独立待办；真实 Unity 编译/EditMode/PlayMode/整世界存档/WebGL/独立复核未做。

## 必须满足

1. 认识双向且保留首见日、更新末见日、递增次数与来源；拒绝自己/死者；认识不自动建立正式关系或好感。
2. `CharacterSaveData` 认识五段数组 Capture/Restore 往返一致，旧档缺段安全为空；已知人物 `viaTitle` 往返保留。
3. 政权人物知识头衔挂接来源区分君主/配偶/官职/行政区划并在读档后按当前头衔补齐；显贵/初始侍从不再自动进入政权知识。
4. 地图知识四层互不串层；旧 API 固定 Reach；自有/邻地播种与旧档迁移符合设计。
5. `EventDirector` 条件（trait/属性/技能/压力/恶名/威望/金/官职/君主/存活/认识目标/国库/目标存在，带取反）正确；同事件+政权+角色待决不重复；队列上限与优先级替换正确；过期移除不自动结算。
6. 选项评估复用 `TabletopChoiceEngine`；玩家与 AI 走同一可用集合；结果按 `resultCode` 或 `*` 命中效果；未知选项/未满足前置不会消费待决；成功后写冷却、一次标记与历史。
7. 捕获/恢复后待决、冷却、一次标记、历史与下一个实例号延续。
8. 世界接线每日评估、每政权 ≥30 日间隔、确定性可复现；效果白名单不按事件 id 硬编码分支；编年史写入走既有 `Chronicle.Add`。
9. 内容 JSON 4 个种子事件定义合法、选项分支与效果 resultCode 一一对应、无文明/皇帝/可汗硬编码。
10. v46 Debug/Release `KNOWLEDGE_EVENT_CORE_CHECK_OK assertions=79 wiring=9`；v33–v45 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v46-runs.log`。