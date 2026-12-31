# D245 事件显著性策略配置化、分组键与目录/Mod 覆盖（2026-12-31）

> 承接 D244 显著性评分；按大宪章原则 6（可高度编辑/模组化）与 §0.6–0.7 执行。

## 1. 盘点与资料

- D244 已把显著性抽取纯规则放在 `Simulation.Events/EventSalience.cs`，但 `GameWorld` 里的策略是硬编码属性，事件也没有跨分类的“同主题抗重复池”字段；这违反原则 6 的 data-driven/Mod 可编辑要求。
- CK3 原文件把事件权重/冷却写在事件定义与脚本值里（`cooldown = { years = 5 }`、`weight_multiplier`、`random_events` 权重），并由 Mod 覆盖同名文件；其问题是权重/缩放散落、难以统一解释（见 `RESEARCH_NOTES_SYSTEM_DESIGN.md` 第 8–9 节）。我们的做法是把**全局显著性策略**放进事件数据根节点统一解析，并给事件一个可选 `salienceGroup`，不复制 CK3 的脚本权重表达式。

## 2. 设计

1. **策略数据化**：`Events.json` 根节点新增 `saliencePolicy` 对象（`repeatWindowDays`、`repeatDampenPercentPerEntry`、`maxRepeatDampenPercent`、`minimumEffectiveWeight`）。Base 定义默认值；Mod 同名 `Events/Events.json` 若带 `saliencePolicy` 则覆盖（与现有按 eventId 覆盖同一加载流程）。
2. **策略校验/克隆**：`EventSaliencePolicy` 加 `[Serializable]`、`Clone()`、`CopyFrom(other)`、`Validate(out error)`；范围：窗口/衰减/下限非负，衰减上限 0..90。目录加载坏策略只告警并保留旧策略，不阻断启动。
3. **目录暴露**：`EventCatalog.SaliencePolicy` 只读暴露当前策略；`Reset()` 重置为默认策略；`EventCatalog.LoadFile` 解析并校验 `saliencePolicy`（即使 Mod 文件没有 events 只带 policy 也能覆盖）。
4. **分组键**：`EventDefinition.salienceGroup` 可选；世界层统计近期/待决与候选输入统一经 `GetEventSalienceKey`：非空 `salienceGroup` 优先，否则回落 `category`。示例：`court.faction_tension` 与 `court.faction_compromise` 共享 `court.faction` 分组。
5. **世界层同步**：`GameWorld.ChoiceEvents.EnsureChoiceEventDefinitions` 在首次注册定义时 `EventSalience.CopyFrom(EventCatalog.SaliencePolicy)`；`ResetChoiceEventRuntime` 后重新加载会重新同步。

## 3. 测试与验证

- EditMode 新增 `EventSaliencePolicy_ConfigCloneAndValidation`：Clone 独立、CopyFrom 全字段/null 安全、非法窗口/负衰减/上限>90/负下限被拒，以及按分组键的 recency 只影响同组候选。
- 新增 `verifier/v73/EventSalienceConfigCheck`：策略 API 11 项断言、`Events.json` 配置字段与 `salienceGroup` 示例、目录/世界层接线与 EditMode 测试登记；Debug/Release 均 `EVENT_SALIENCE_CONFIG_CHECK_OK assertions=29 wiring=7`。
- 回归 v33–v73 Debug/Release 全过、A2 正常。

## 4. 未完成

- Mod 只覆盖部分 `saliencePolicy` 字段（缺字段会按 0 解析）——当前文档要求 Mod 覆盖时写全对象。
- UI 尚不显示策略/评分明细；角色特质/关系/当前事态的加权 salience 仍待后续；真实 Unity 验收仍在 D213 收口。
