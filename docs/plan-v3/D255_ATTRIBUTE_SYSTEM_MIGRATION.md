# D255 属性体系全面迁移（2027-01-02）

> 按用户要求把所有 TRPG 检定相关部分重新按 12 项基本能力新体系发布，同时保留旧枚举 0..9 数值兼容。

## 1. 设计：新体系怎么合理

- **主属性层**：一次检定的主属性来自 12 项基本能力之一（或四组均值、或全 12 项总体均值）。这是角色天赋/身体/心智的直接读数，按 50 基准/10 除数换算修正。
- **技能层**：6 项专长（Prowess/Social/Military/Management/Conspiracy/Scholarship）来自 `SpecialtyDerivation` 的 0–100 派生值，作为技能值经 `rules.SkillModifier` 叠加；通用技能（research/study 等 `skills` 字典）继续以额外技能修正并入，合计后按 `rules.ClampModifier` 限制。
- **兼容映射**：旧 `TabletopAttribute`（0..9）不重排；选项可显式写新字段，否则按固定映射解析为“基本能力 + 专长”。
- **回退兼容**：`TabletopChoiceActorSnapshot.hasBasicAbilityValues` 为 false 的旧快照仍走旧 `CharacterCheckProfiles` 路径（旧验证器与旧调用方不破）；世界层事件事实与规划快照填充新快照后自动走新体系。

## 2. 实现

- 新文件 `TabletopAbilitySelection.cs`：`TabletopAbilitySelectionKind`、`TabletopAbilitySelection.GetAttributeValue(12项数组)`、`TabletopAbilitySelectionRules.TryParseBasicAttribute/TryParseGroup/TryParseSpecialty/MapLegacy/Resolve/IsValidSelection`。
- `TabletopBasicAbilities.cs` 增 `BasicAbilityCheckProfiles.BuildFromValues(...)`（主属性 + 专长技能 + 额外通用技能 + D251 优劣势合并）。
- `TabletopChoice.cs`：快照增 `basicAbilityValues[12]/hasBasicAbilityValues/specialtyValues[6]` 与 Get/Set；选项增 `basicAttribute/abilityGroup/specialtySkill`；`BuildPreview` 在富快照下按 `Resolve` 选基本能力/组/总体并合并专长+通用技能；拼点对手同样映射。
- `EventDefinition.cs`：事件选项增三字段、校验（非法名称拒绝）、`ToChoiceOption` 复制。
- `EventDirector.cs`：`EventActorFacts` 增 `basicAbilities[12]/hasBasicAbilities/specialties[6]`，`ToChoiceSnapshot` 复制。
- `GameWorld.ChoiceEvents.cs`：`BuildEventActorFacts` 填 12 项基本能力与 6 项专长有效值。
- `PlanCheckSystem.cs`：`BuildActorSnapshot` 填新快照。
- `Events.json`：22 个选项与 2 处条件补 `basicAttribute`/`specialtySkill`（保留旧 `attribute`）。
- 验证器：新增共享桩 `verifier/shared/BasicAbilitiesStub.cs`，为 33 个含 `TabletopChoice.cs` 的旧验证器补齐新依赖，并修正回归脚本改为捕获 dotnet 真实退出码（此前管道 `tail` 掩盖了 D252 起旧验证器的编译错误）。

## 3. 测试与验证

- EditMode `ChoiceEngine_MigratesLegacyAttributesToBasicAbilitiesAndSpecialties`。
- `verifier/v83/BasicAttributeMigrationCheck`：旧 Social→辩才 90(+4)+社交专长 60(+6)=+10；显式 basicAttribute 覆盖；显式 specialtySkill；组均值 60；overall 全均值；旧快照回退；事件字段复制与非法校验；EventActorFacts 快照复制；旧枚举映射（Scholarship/Rule）；Events.json 迁移字段有效；世界/选项接线。Debug/Release `BASIC_ATTRIBUTE_MIGRATION_CHECK_OK assertions=19 wiring=2`。
- v33–v83 全量 Debug/Release（正确退出码）与 A2 随后执行。

## 4. 未完成

- 规划选项/门槛条件（`TabletopChoiceRequirement`、`PlanRequirement`、ResearchPlan/IntriguePlan 的硬编码 `TabletopAttribute` 调用）仍走旧属性枚举入口（会由快照回退路径或旧 `BuildProfile` 直接计算），尚未逐一改为基本能力；`TabletopCheck.cs` 旧注释仍写“七维”；真实 Unity 与 D215 顺延。
