# v52 限时记忆旗标验收（D224）

## 范围

- `EventDirector._memoryFlags` 改 `Dictionary<string,int>`（键 `realmId|characterId|flag`；0 永久、>0 到期日）。
- `SetMemoryFlag(..., expiresDay = 0)` 旧 3 参保持永久语义；重复写入覆盖到期日并返回 false、新键返回 true；非法参数返回 false。
- `HasMemoryFlag/GetMemoryFlags(..., currentDay = -1)` 传当前日时按 `currentDay <= expiresDay` 过滤；不传时只查存在。
- 新增 `GetMemoryFlagExpiry`（不存在 -1、永久 0、限时到期日）与 `ExpireMemoryFlags(day)`（移除 `day > expiresDay` 限时旗标并返回数量，永久旗标与 `day <= 0` 不受影响）。
- 世界层 `TickChoiceEvents` 每日 `ExpireMemoryFlags(absoluteDay)`；`SetMemoryFlag` 效果 `amount > 0` 解释为持续天数：`expiresDay = absoluteDay + round(amount)`。
- `EventSystemSaveData` 保留 `memoryFlags` 全键列表（旧档/旧验证器兼容），新增 `memoryFlagExpiries`（`key`、`expiresDay`），仅限时旗标写入；旧档缺此列表按永久恢复。
- 内容：`diplomacy.border_incident` 条件增 `MemoryFlagAbsent(Realm, border_incident_settled)`，`joint_patrol` 成功写 `SetMemoryFlag(Realm, border_incident_settled, 420)`。
- 测试：`KnowledgeAndEventTests` 增 `TimedMemoryFlag_ExpiresAndPersistsWithExpiry`。
- 边界：未做旗标手动移除/批量清除 API；每目标分别检定、多国组织事件、UI 控件绘制未做；真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## 必须满足

1. 限时旗标到期日当天 `HasMemoryFlag(day=expiresDay)` 为真、次日为假；`GetMemoryFlags(day)` 过滤过期项。
2. `ExpireMemoryFlags` 仅在 `day > expiresDay` 时清理限时旗标，永久旗标始终保留；`day <= 0` 不清理。
3. 重复写入同一旗标返回 false 并刷新到期日；`GetMemoryFlagExpiry` 返回 -1/0/到期日。
4. `Capture` 同时保留 `memoryFlags` 键列表与 `memoryFlagExpiries`；`Restore` 还原到期日；旧档仅 `memoryFlags` 按永久恢复。
5. 世界层每日清理，`SetMemoryFlag` 效果按 `amount` 计算持续天数。
6. 内容 JSON 合法并含 `border_incident_settled` 与 `amount: 420`；无皇帝/可汗硬编码。
7. v52 Debug/Release `TIMED_FLAG_EVENT_CHECK_OK assertions=210 wiring=26`；v46–v51 仍通过；v33–v52 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v52-runs.log`。
