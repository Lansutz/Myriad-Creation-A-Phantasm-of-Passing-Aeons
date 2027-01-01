# D254 属性层校准：12 项基本能力检定（2027-01-01）

> 用户指出“属性不是七维、已经细化”。按现有代码盘点后，把 TRPG 检定对齐最新 M3 属性体系。

## 1. 盘点结果

- `BasicAbilities`：12 项基本能力，分四组（Physique: strength/coordination/endurance；Mind: memory/logic/inspiration；Diplomacy: eloquence/insight/charisma；Perception: observation/intuition/reaction），各组合成值取平均。
- `SpecialtyType` 6 项专长（Prowess/Military/Management/Social/Conspiracy/Scholarship）由 `SpecialtyDerivation.Derive = 100×√(basicNorm×trainingNorm)+talentBonus` 派生。
- 旧 `TabletopAttribute`（10 项：6 专长 + Charm + Overall/Rule/Command）被 Events.json 数字枚举（0..9）与规划系统引用，不能重排；D253 文档“七维”沿用旧枚举，表述滞后。

## 2. 设计

- 新文件 `TabletopBasicAbilities.cs`：
  - `TabletopBasicAbility`（12，顺序同 BasicAbilities 字段）；`TabletopAbilityGroup`（4）。
  - `TabletopBasicAbilityRules.GetValue/GetGroup/GetGroupValue`（组值直接读 BasicAbilities 的 Physique/Mind/Diplomacy/Perception）。
  - `BasicAbilityCheckProfiles.Build(abilities, ability, rules, situationalModifier, skillValue, diceOverride, rollMode, additionalRollModes)`：基本能力按 50 基准/10 除数换修正；可选专长派生值经 `rules.SkillModifier` 并入；优劣势走 D251 合并；显式来源抵消时覆盖 diceOverride 模式并重建分布。
- `CharacterConditionRollSources` 增 `BuildSources/Resolve(TabletopBasicAbility, ...)`：低健康→Physique 组（力量/协调/耐力），高压力→Mind+Diplomacy 组（记忆/逻辑/灵感/辩才/洞察/魅力）；Perception 组不追加。
- 旧 `TabletopAttribute` 保留兼容，不再作为新检定的主属性；本批未改 Events.json 的数字映射。

## 3. 测试与验证

- EditMode `BasicAbilityCheckProfiles_UseRefinedTwelveAbilitiesAndGroupConditionSources`。
- `verifier/v82/BasicAbilityLayerCheck`（含 UnityEngine 最小桩与真实 BasicAbilities/SpecialtyDerivation）：12 项取值、四组映射与合成值、属性修正/专长派生修正、优劣势抵消与 diceOverride 清理、基本能力状态来源分组、源码接线；Debug/Release `BASIC_ABILITY_LAYER_CHECK_OK assertions=28 wiring=2`。
- v33–v82 全量 Debug/Release 与 A2 随后执行。

## 4. 未完成

- 事件选项/规划 JSON 仍用旧 `attribute` 数字（专长层）；提供 `basicAttribute` 新字段或迁移映射表未做；`TabletopCheck.cs` 注释仍写“七维来自 CharacterData.GetEffectiveStats”，后续随迁移一起修正；真实 Unity 与 D215 顺延。
