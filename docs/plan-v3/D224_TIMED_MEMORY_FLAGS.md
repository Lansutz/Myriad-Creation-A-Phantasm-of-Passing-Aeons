# D224 限时记忆旗标与过期清理

> 状态：核心与无 Unity 验证通过；真实 Unity/PlayMode/UI 未做（D213）。  
> 续接：`D219_EVENT_CHAINS_AND_INBOX.md`、`D223_MULTI_TARGET_CHAINS.md`。

## 1. 问题

D219 的记忆旗标是永久布尔状态，没有生命周期：一次事件写入的旗标永远不会消失，事件条件无法表达「近期发生过某事，过一段时间后失效」，也缺少过期清理（D220 文档已列为未做项）。

## 2. 设计

### 2.1 旗标到期日

- `EventDirector` 内部 `_memoryFlags` 由 `HashSet<string>` 改为 `Dictionary<string, int>`（键仍为 `realmId|characterId|flag`，`characterId < 0` 为政权级；值 `0` 为永久，`>0` 为到期日）。
- `SetMemoryFlag(realmId, characterId, flag, expiresDay = 0)`：旧 3 参调用保持永久语义；重复写入同一键覆盖到期日并返回 false（保持旧 `HashSet.Add` 语义），新键返回 true。
- `HasMemoryFlag(..., int currentDay = -1)`、`GetMemoryFlags(..., int currentDay = -1)`：传 `currentDay >= 0` 时按 `currentDay <= expiresDay` 过滤；不传时只查存在（兼容旧调用）。
- 新增 `GetMemoryFlagExpiry(realmId, characterId, flag)`：不存在 -1、永久 0、限时到期日。
- 新增 `ExpireMemoryFlags(day)`：`day > expiresDay` 的限时旗标移除并返回数量；永久旗标不受影响；`day <= 0` 直接返回 0。
- 清理时机：世界层 `TickChoiceEvents` 每日在 `director.Expire(absoluteDay)` 之后调用 `director.ExpireMemoryFlags(absoluteDay)`，即事件事实构造前先清过期旗标。

### 2.2 效果与存档

- `EventEffectDefinition` 的 `SetMemoryFlag`：`amount` 在旧内容中为 0（永久）；现在 `amount > 0` 解释为持续天数，世界层 `ApplySingleChoiceEventEffect` 计算 `expiresDay = absoluteDay + round(amount)` 传给 `SetMemoryFlag`。
- `EventSystemSaveData` 仍保留 `List<string> memoryFlags`（全部键，含限时旗标，维持旧档/旧验证器兼容），新增 `List<EventMemoryFlagExpiryRecord> memoryFlagExpiries`（`key`、`expiresDay`），仅限时旗标写入；`Capture/Restore` 往返保留到期日，旧档没有 `memoryFlagExpiries` 时恢复为永久旗标。

### 2.3 内容

`diplomacy.border_incident`（边境摩擦）：

- 条件新增 `MemoryFlagAbsent`（`subject=Realm`，`id=border_incident_settled`）；
- `joint_patrol` 成功效果追加 `SetMemoryFlag`（`subject=Realm`，`detail=border_incident_settled`，`amount=420`）：联合巡查成功后 420 日内不会再次触发该事件，到期后自动回到候选池（事件冷却 300 日，因此限时旗标真正承担了额外 120 日的抑制）。

## 3. 验证与边界

- `verifier/v52`（`TimedFlagEventCheck`）：永久/限时写入、到期日当天与次日查询、按日读取过滤、`ExpireMemoryFlags` 只清限时、重复写入覆盖到期日、捕获/恢复保留到期日、旧档仅 `memoryFlags` 按永久恢复、非法参数保护、内容与 26 条接线断言。
- `KnowledgeAndEventTests` 增 `TimedMemoryFlag_ExpiresAndPersistsWithExpiry`。
- 边界：未做按事件链分支的旗标批量清除/手动移除 API；未做每目标分别检定、多国组织事件、可交互 UI 控件；真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。
