# D256 属性迁移收尾与专长细化接入（2027-01-02）

> 用户要求“把没有改掉的东西全部改掉，这一轮必须完全解决”，并提醒“专长这个东西也进行过细化”。本轮把 D255 遗留的门槛/规划硬编码旧属性入口全部迁移，并把 P11.1 的专长细化（专长值 + 真实实践 + 专精节点）接入 TRPG 检定与事件条件。

## 1. 盘点：还剩什么，专长细化是什么

- D255 未迁移：`TabletopChoiceRequirement` 仍只按旧 `TabletopAttribute` 判定；`ResearchPlanSystem` 研究突破/学习仍硬编码 `TabletopAttribute.Scholarship`；`IntriguePlanSystem` 密谋收网选项仍只写旧 `Conspiracy`；`TabletopCheck.cs`/`CharacterConditionRollSources` 仍以“七维”描述旧属性层；拼点对手只能经旧 `targetAttribute` 映射。
- 专长细化（P11.1，`SpecialtyPerkDef`/`SpecialtyPerkSystem`）：每项专长不是单一 0–100 数字，而是（1）专长派生有效值（含特质修正）；（2）`specialtyExperience[6]` 真实实践累计；（3）`unlockedPerks` 专精节点——达到专长值与实践门槛后解锁一个**动词/战术**（`unlocksAction`/`unlocksTactic`），按 P11 设计不是平铺数值加成。D255 快照只带了（1），漏了（2）（3）。

## 2. 设计取舍

- **旧门槛语义纠偏**：旧 `AttributeAtLeast/AttributeBelow` 的阈值原本比较 0–100 派生值（如 `Management`）。新快照下映射后若选中项带专长则优先比较专长有效值（Management→管理专长 55），只有无专长映射（Charm→魅力）才比较基本能力值；旧快照仍走旧数组。新内容应显式用 `BasicAttributeAtLeast/Below`（基本能力）、`AbilityGroupAtLeast/Below`（四组均值）、`SpecialtyAtLeast/Below`（专长有效值）。
- **专长细化进入 TRPG**：快照新增 `specialtyPracticeValues[6]` 与 `unlockedPerks`；事件条件与选项门槛新增 `SpecialtyPracticeAtLeast/Below`（实践累计）和 `PerkUnlocked`（专精节点是否解锁，读 `perkId`）。专精节点保持“解锁动词/规则分支”原意，不加平铺 +X 修正，避免 perk 通胀。
- **规划入口新体系化**：`PlanCheckSystem` 增加基本能力重载（`BuildProfile/ResolveSingle/CharacterContestRequest`），角色画像=基本能力 + 可选专长 + 通用技能；研究突破/学习改 `TabletopBasicAbility.Memory + SpecialtyType.Scholarship`（沿用旧 Scholarship→记忆+学术映射）；密谋收网选项显式 `basicAttribute=insight, specialtySkill=conspiracy`，对手显式 `targetBasicAttribute/targetAbilityGroup/targetSpecialtySkill`，世界层快照填充实践与专精节点。旧重载与旧字段仅作兼容回退保留，不再有生产调用。
- **可解释性**：`TabletopChoicePreview` 增 `actorAbilitySource/targetAbilitySource`，记录实际采用 `basic:.../group:.../legacy:...` 来源。

## 3. 实现

- `TabletopChoice.cs`：`TabletopChoiceRequirementKind` 增 4–12；`TabletopChoiceRequirement` 增 `basicAttribute/abilityGroup/specialtySkill/perkId` 与新判定；快照增 `specialtyPracticeValues[6]/unlockedPerks` 与 Get/Set/AddPerk/HasPerk；选项增 `targetBasicAttribute/targetAbilityGroup/targetSpecialtySkill` 并用于拼点对手；预览增属性来源。
- `EventDefinition.cs`：`EventConditionKind` 增 28–36（基本能力/组/专长/实践/专精节点）；`EventConditionDefinition` 增新 token 与 `perkId`；`EventOptionDefinition` 增对手新字段；`Validate` 校验选项门槛、条件 token 与 `PerkUnlocked` 必填 `perkId`；`ToChoiceOption` 复制对手字段。
- `EventDirector.cs`：`EventActorFacts` 增 `specialtyPractice[6]/unlockedPerks` 与 GetSpecialty/GetSpecialtyPractice/HasPerk；`ToChoiceSnapshot` 复制；`EventConditionEvaluator` 旧 Attribute 条件在新事实下按专长优先映射，新增条件分支。
- `GameWorld.ChoiceEvents.cs` / `PlanCheckSystem.cs`：事件事实与规划快照填充专长实践和已解锁专精节点。
- `CharacterCheckProfiles.cs`：新增 `GetSpecialtyValue`（专长有效值统一来源），注释改为旧兼容层。
- `PlanCheckSystem.cs`：新增 `BuildProfile(..., TabletopBasicAbility, SpecialtyType?, skillId, ...)` / `ResolveSingle(...)` / `CharacterContestRequest` 新构造与 `usesBasicAbility/hasSpecialty` 字段，内部 `BuildBasicProfile`；旧入口保留。
- `ResearchPlanSystem.cs`：研究突破与学习两处调用迁移至 Memory+Scholarship；不再引用 `TabletopAttribute`。
- `IntriguePlanSystem.cs`：`plot.resolve` 选项与对手改显式新体系字段（保留旧字段作回退）。
- `TabletopCheck.cs` / `CharacterConditionRollSources.cs` / `CharacterSaveData.cs`：旧“七维/六维”表述更新为“旧兼容枚举 / 12 项基本能力 + 6 项专长”。

## 4. 测试与验证

- `verifier/v84/AttributeCompletionCheck`：59 assertions / 10 wiring，覆盖新门槛 9 类、旧门槛专长优先映射与旧快照回退、事实快照复制、事件条件新旧分支、选项/条件/对手字段校验、预览来源、`PlanCheckSystem` 新画像/新检定/新拼点请求/BuildActorSnapshot、研究/密谋迁移接线与旧措辞清除。Debug/Release `ATTRIBUTE_COMPLETION_CHECK_OK assertions=59 wiring=10`。
- EditMode 新增 `ChoiceRequirements_UseBasicAbilitySpecialtyPracticeAndUnlockedPerk`。
- 全量 Debug/Release 回归与 A2 结果见 `verifier/runs/v84-runs.log` 与验收记录。

## 5. 未完成 / 顺延

- 真实 Unity COMPILE_OK / EditMode / PlayMode / 整世界存档 / WebGL（D213 收口）仍无 Unity 环境执行；D215 兵种系统改进顺延。
- 事件/选项层尚未把低健康/高压力状态来源自动并入选项 `additionalRollModes`（D253 生成器已具备，接线属后续 UI/世界层批次）。
