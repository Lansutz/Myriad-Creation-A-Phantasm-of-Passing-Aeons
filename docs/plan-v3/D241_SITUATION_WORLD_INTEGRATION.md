# D241 持续事态目录、世界推进与存档接入

> 承接 D240 持续事态核心；资料依据见 `RESEARCH_NOTES_SYSTEM_DESIGN.md`。本批只做“定义目录 → 每日推进 → 阶段事件入队 → 存档”闭环，事件选项推动/应对方式/UI 留待 D242。

## 一、资料校准后的接入原则

1. **真实性是可解释的因果，不是堆数值**：事态进度只作测量，阶段事件引用真实事件定义；不新增抽象“稳定/支持率”总修正。
2. **低耦合**：目录只做纯数据加载与引用校验；世界层只编排每日 Tick 与延迟事件入队；规则核心不依赖 Unity/World。
3. **反刷屏**：阶段阈值单调只触发一次；阶段事件经既有 `ScheduledChoiceEvent` 队列与待决上限，不直接弹窗。
4. **确定性**：核心无随机；世界层以政权执政者为 actor 调度，不引入额外随机数。
5. **可模组化**：`Situations.json` 遵循 `Events.json` 的 Base + Mods 同名覆盖模式；新事态不改 C#。

## 二、实现

- **`SituationCatalog`**：加载 `StreamingAssets/Base/Events/Situations.json` 与 Mods 同名文件，按 situation id 覆盖；`Validate` 过滤坏定义；跨定义校验阶段 `eventId` 是否存在于 `EventCatalog`（缺失只告警）。
- **内容**：`MyriadCreation/Assets/StreamingAssets/Base/Events/Situations.json` 放 2 条基础事态：`court.faction_dispute`（朝堂派系争议）与 `diplomacy.border_standoff`（边境对峙），阶段分别引用现有 `court.rumor`/`court.petition` 与 `diplomacy.border_incident`/`diplomacy.border_ultimatum`。
- **世界接线**：
  - `GameWorld.EventSituations` 懒加载 `EventSituationDirector`。
  - `EnsureChoiceEventDefinitions` 同时注册 `SituationCatalog.All.Values` 到事态管理器。
  - `TickChoiceEvents` 在收集延迟事件之前调用 `TickEventSituations(absoluteDay)`：`EventSituations.Tick` 产生 `Stage` 转变时，按 `eventId` 寻找事件定义与目标政权执政者，经 `ChoiceEvents.Schedule` 排入延迟队列（dueDay=当日，随后被 `CollectDueScheduled` 取出进入待决收件箱）。
  - `ResetChoiceEventRuntime` 清空事态运行态与注册标记。
- **存档**：`EventSystemSaveData.situations` 保存事态状态列表；`SaveSystem` 捕获时 `world.EventSituations.Capture()`、恢复时 `Restore`（旧档无字段则为空）、无存档时 `Clear`。
- **内容注册**：`ContentRegistry.Initialize` 在 `EventCatalog.Initialize` 后调用 `SituationCatalog.Initialize`。

## 三、验证

- 新增 `verifier/v69/SituationWorldCheck`：校验 `Situations.json` 可解析、2 条事态区间/阈值合法、阶段事件 id 均存在于 `Events.json`；源码接线检查目录/注册/世界 Tick/SaveSystem 捕获恢复/D241 与资料笔记存在。
- 回归：v68 仍通过；EditMode 原有事态测试仍在；A2 架构校验通过。

## 四、未做（D242+）

- 事件选项效果 `SituationStart` / `SituationAdjust` 与预检。
- Approach 应对方式与每时段成本（接到现有财政/组织系统）。
- 事态解决/失败写编年史与故事筛选；事件收件箱/UI 展示事态关联与漂移因素分解。
- 真实 Unity COMPILE_OK / EditMode / PlayMode / 存档往返实跑仍未做（D213 遗留）。
