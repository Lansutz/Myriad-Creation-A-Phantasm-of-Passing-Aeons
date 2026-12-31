# D243 持续事态应对方式、漂移分解与结果编年史

> 承接 D242；资料见 `RESEARCH_NOTES_SYSTEM_DESIGN.md` 第 6 节（Stellaris Approach/tooltip 贡献因素、策略游戏真实取舍与反馈三时刻、透明盒模拟器、FDG 2025 故事筛选）。

## 一、设计目标

1. **真实取舍而不是免费加速**：每个应对方式有持续漂移修正与逐日物质成本（先接现有 `RealmData.treasury`，不造新抽象资源），付不起时自动退回基础方式，避免负国库或黑箱。
2. **可解释进度**：核心提供 `GetDriftBreakdown`（基础漂移 + 当前应对方式），UI/调试可直接列出“谁在推、推了多少”，对应 Stellaris tooltip 贡献因素与透明盒模拟器原则。
3. **反刷屏与故事接口**：事态 `Resolved`/`Failed` 写入既有编年史；`SituationTransition` 保留结构化字段（definitionId/realmId/kind/stage/eventId/progress/day）供后续故事筛选与显著性排序。
4. **确定性**：核心无随机；成本扣除与世界入队均为确定性每日顺序。

## 二、实现

- **核心（EventSituation.cs）**：
  - `SituationApproachDefinition { key,name,summary,driftDelta,treasuryPerDay }`；`SituationDefinition.approaches`（校验 key 非空唯一、漂移有限、成本有限且 ≥0）。
  - `SituationState.approachKey`（存档/快照深拷贝保留）。
  - `EventSituationDirector`：`TryGetApproach`、`SetApproach`（仅活跃事态、未知/非活跃拒绝、空串清空）、`GetActiveDrift`（基础+应对）、`GetDriftBreakdown`、`GetActiveStates`；`Tick` 使用有效漂移。
- **事件效果**：`EventEffectKind.SituationSetApproach=27`，detail `"situationId|approachKey"`；校验 detail 非空，纳入行动方政权类效果。预检新增 `unknown_approach`，继承 `missing_situation_id/unknown_situation/situation_not_active`。
- **世界层（GameWorld.ChoiceEvents.cs）**：
  - `TickEventSituations` 在 Tick 前按当前应对方式扣 `treasuryPerDay`；国库不足自动 `SetApproach(...,"")`。
  - `Tick` 后 `Resolved`/`Failed` 以 `"situation.<id>.resolved|failed"` 写入编年史；`Stage` 仍经 `ChoiceEvents.Schedule` 入延迟队列。
  - 选项预检解析 `"situationId|approachKey"`，未知 approach 返回 `unknown_approach`。
- **内容**：
  - `Situations.json`：`court.faction_dispute` 增 `compromise`（-0.2/日，0.05 财政/日）与 `pressure`（+0.25/日，0.05/日）；`diplomacy.border_standoff` 增 `negotiate`（-0.125/日，0.05/日）与 `mobilize`（+0.125/日，0.1/日）。
  - `Events.json` 的 `court.faction_compromise`：`broker_compromise` 追加 `SituationSetApproach "court.faction_dispute|compromise"`，`press_advantage` 追加 `...|pressure`（事件总数保持 26）。

## 三、验证

- EditMode 增 `SituationApproaches_DriftBreakdownCostAndValidation`。
- 新增 `verifier/v71/SituationApproachesCheck`：定义校验（重复 key/负成本/NaN 漂移）、设置/清空/非活跃/已解决拒绝、有效漂移与漂移分解、Tick 按有效漂移、快照保留 approachKey、内容 approaches 与事件效果 27、世界接线（预检/成本扣除/编年史）。
- 回归 v33–v71、A2。

## 四、未做（D244+）

- Approach 的 UI 选择面板与每项取舍预览（成本/漂移/阶段）。
- 编年史结构化筛选器（故事筛选模式/显著性评分）独立模块；目前只写入编年史文本条目。
- 真实 Unity COMPILE_OK/EditMode/PlayMode/存档往返/WebGL 验收（D213 遗留）。
