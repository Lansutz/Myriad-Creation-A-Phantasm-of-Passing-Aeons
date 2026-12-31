# D240 持续事态（Event Situation）设计与进度钟核心

> 本文为《Myriad Creation》事件系统续作的设计记录，遵循 `docs/plan-v3/DESIGN_CHARTER.md`（下称“大宪章”）。
> 本批先落持续事态的纯规则核心与验证；目录、世界接线、存档与内容待 D241 接入。

## 一、问题：为什么不能继续加“弹窗+数值”

结合外部资料与现有实现，当前事件系统有两个结构性风险：

1. **事件与过程脱节**。玩家/论坛对 CK3 事件系统的长期批评集中在：事件频繁弹出却与政权正在做的事无关；结果过于琐碎，不改变局面；大量机制围绕事件而非过程展开（Paradox 论坛“Let's talk about event and activity spam”等讨论）。我们近几批事件已经引入关系/信任/威望等效果，但如果每件事都靠一次性选项结算，会滑向同一问题。
2. **瞬时数值替代过程**。大宪章原则5明确反对“数值只作度量不能作原因”，原则11要求“历史是计划与被中断的计划”，长周期变化应以 Plan / 过程承载，并带参与者、需求、中断与失败后果。一次性给稳定度、关系或票权加减，只能度量结果，不能承载过程。

可借鉴的成熟设计：

- **Blades in the Dark 进度钟（progress clock）**：把复杂障碍拆成若干段，一次行动通常不能填满；时钟可以双向拉扯（tug-of-war clock），既可被推动也可被反推；时钟应描述“障碍/事态”而非具体手段。
- **Stellaris 的 Situation（Dev Diary #245）**：持续事态有进度、每月按回应上下浮动、设阶段（到阶段触发事件）、可选应对方式（Approach）、到两端结算，支持线性与在中间开始的双向条。
- **EU4 的 Disaster**：开始条件、推进条件、到 100 触发灾难及后续事件，结束条件需逆转起因；“进度会因前提不满足而回落或停滞”。
- **Civilization VII Emergent Narrative**：以“条件+效果”的叙事事件并打标签回指过去的选择；启示是我们需要“事态记忆/阶段事件”，而不是无状态随机弹窗。

## 二、设计：持续事态作为“过程”的事件载体

本批定义**持续事态（Situation）**：一个挂在政权上的进度钟，表达一个尚未结束、可被多方拉扯的议题（危机、谈判、组织议事、改革争议等）。

### 2.1 数据与规则

- `SituationDefinition`（纯数据）：`id`、`minProgress`、`maxProgress`（默认 8 段）、`startProgress`、`dailyDrift`、`stages`（升序阈值 `threshold` + `eventId`）。
- `SituationState`（可存档）：`definitionId`、`realmId`、`progress`、`lastTriggeredStage`、`startedDay`、`lastTickDay`、`isActive`。
- `EventSituationDirector`（纯规则）：
  - `Register`：严格校验 id 唯一、数值有限、区间合法、阈值位于 `(min, max)` 且严格递增。
  - `Start(defId, realmId, day, initial?)`：同一政权同一事态只能有一个活跃实例；起始位于 min 不立即失败。
  - `Adjust(defId, realmId, delta)`：事件选项/外部动作推进或反推时钟；NaN/Infinity 忽略。
  - `Tick(day)`：按经过天数乘以 `dailyDrift` 推进；同日/倒退日期不推进；只遍历活跃状态（O(活跃事态数)）。
  - 阈值穿越：从上次已触发阶段之上向上穿越时触发 `Stage` 转变（单调只触发一次，避免上下拉扯刷事件）；到达 `maxProgress` 产生 `Resolved` 并停用；若 `startProgress > minProgress` 且降到 `minProgress` 产生 `Failed` 并停用。
  - `Capture`/`Restore`/`Clear`：状态深拷贝快照，支持存档往返。
- 确定性：无随机、同一输入序列必得同一结果；阶段事件只给出 `eventId`，由世界层决定如何入队/延迟/去重。

### 2.2 与大宪章原则的对应

| 原则 | 本设计对应 |
| --- | --- |
| 原则5 反抽象数值驱动 | 不用一次选项直接改终局数值；进展以可见的进度钟与时间承载，阶段事件描述具体变化。 |
| 原则7 性能是设计约束 | `Tick` 只遍历活跃事态；注册与调整按字典 O(1)；不每帧全表重算。 |
| 原则8 系统耦合、架构解耦 | 纯规则位于 `Simulation.Events`，不依赖 World/Unity；世界层通过转变列表接入。 |
| 原则9 偶然性来自机制 | 本核心无内置随机，随机只应由条件层（事件选项检定/内容）注入。 |
| 原则10 干预只改条件 | 干预通过推动/反推进度或阶段事件的条件实现，不直接写终局结果。 |
| 原则11 过程优先 | 事态是“正在进行中的计划/危机”，有起始日、阶段、解决/失败；可被中断和反推。 |

### 2.3 后续路线（D241+）

1. **目录与内容**：新增 `StreamingAssets/Base/Events/Situations.json` 与 `SituationCatalog`（支持 Mods 覆盖，同 Events.json 约定），补 1–2 个示例事态（如组织宪章争议、边境对峙）。
2. **世界接线**：`GameWorld` 持有 `EventSituationDirector`；每日 `TickChoiceEvents` 推进；`Stage` 转变经 `EventDirector.Schedule` 入队为延迟事件；`Resolved`/`Failed` 写编年史；事件选项新增 `SituationStart`/`SituationAdjust` 效果。
3. **应对方式（Approach）**：参考 Stellaris，每个事态可有若干应对方式，带来每日漂移修正与物质/政治成本（先接到现有财政/组织系统，避免新造抽象数值）。
4. **存读档**：`EventSystemSaveData` 增加 `situations`，由世界层 Capture/Restore，补往返测试与 v 验证器。
5. **UI**：事态面板显示进度、阶段、预计漂移与当前应对方式；事件收件箱标出关联事态。

## 三、D240 本批交付

- 新增 `MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventSituation.cs`。
- 新增 `verifier/v68`：覆盖定义校验、启动/重复启动、双向调整与阶段一次性、跨阈值、每日漂移与日期单调、失败边界、确定性与快照隔离、文档/测试接线。
- 新增本设计文档；后续 D241 再接目录、世界与存档。
