# D253 角色状态优劣势来源（2027-01-01）

> 承接 D251/D252 的优劣势来源管线；按大宪章 §0.6–0.7 补上第一类真实来源生成器。

## 1. 现状与缺口

- D251 有来源合并规则、D252 有选项层字段，但还没有任何系统真正产出优/劣势来源；角色低健康与高压力目前只通过属性修正或日结算体现，检定上无“带病/高压”的可见劣势。

## 2. 设计

- 新文件 `CharacterConditionRollSources.cs`（纯规则，不依赖完整 CharacterData）：`CharacterConditionRollSourceInput { health=100, stress=0 }`、`CharacterConditionRollSourcePolicy { lowHealthThreshold=30, highStressThreshold=60 }`（阈值可配置）。
- 规则：身体性属性 `Prowess/Command` 在 `health ≤ 阈值` 时得 `condition_low_health` 劣势；心智/社交性属性 `Social/Charm/Management/Conspiracy/Scholarship` 在 `stress ≥ 阈值` 时得 `condition_high_stress` 劣势；Overall/Rule/Military 不自动追加；不自动给优势；空输入安全。
- `BuildSources(attribute, input, policy)` 返回来源列表；`Resolve(...)` 交 D251 `TabletopRollModeRules.Resolve` 得到合并结论（来源 id 保留）。

## 3. 测试与验证

- EditMode `ConditionRollSources_LowHealthHitsPhysicalAndHighStressHitsMentalOnly`。
- `verifier/v81/ConditionRollSourcesCheck`：健康边界 30、压力边界 60、跨类不影响、综合属性不追加、空输入、合并结论、自定义阈值、固定来源 id、源码接线；Debug/Release `CONDITION_ROLL_SOURCES_CHECK_OK assertions=18 wiring=1`。
- v33–v81 全量 Debug/Release 与 A2 随后执行。

## 4. 未完成

- 尚未把来源自动送入事件选项评估/世界层（调用方仍须显式传 `additionalRollModes`）；特质/关系/关系网络尚未生成来源；优势来源尚未产出；UI 展示抵消原因未做；真实 Unity 与 D215 顺延。
