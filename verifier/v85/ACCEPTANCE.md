# v85 验收记录（D257 专长技能树层，2027-01-02）

## 结果

- 验证器：`verifier/v85/SpecialtyTreeCheck.csproj`（`AssemblyName=SpecialtyTreeCheck`）
- Debug：`SPECIALTY_TREE_CHECK_OK assertions=32 wiring=4`，exit=0
- Release：`SPECIALTY_TREE_CHECK_OK assertions=32 wiring=4`，exit=0
- 全量回归：v23–v85 共 61 个验证器 × Debug/Release = 122 项全部 exit=0（日志 `verifier/runs/v85-runs.log`）
- A2：`A2_VERIFY_OK files=15 asmdefs=19 guids=1591`；`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`，exit=0

## 覆盖内容

- 19 棵树数量、唯一 token/显示名、六专精树计数（3/4/3/3/4/2）、树→父专精映射（含 Combat→Prowess、Strategy→Military、ForeignAffairs→Social、Finance→Management、Medicine→Scholarship、Incitement→Conspiracy 抽样）。
- 25 个合法 `specialtySkill` 名（6 父专精 + 19 树）全部通过 `TabletopAbilitySelectionRules.IsValidSelection` 与 `TryParse`；非法 `luck` 被拒；`Resolve` 解析 logistics→Military/Logistics，父专精 `military` 不标记树；`MapLegacy` 旧 `Scholarship + medicine` 树覆盖生效。
- 富快照下 `BuildPreview`：logic 50 + logistics（军事专长 45）→ `skillValue=45`、修正=`AttributeModifier(50)+SkillModifier(45)`、`actorSpecialtySkill="logistics"`；快照 `GetSpecialtyTreeValue` 读父专长。
- 门槛：`SpecialtyAtLeast` 树 token finance 55 通过/56 不通过；`SpecialtyPracticeAtLeast` administration 用父管理实践 200 通过。
- 事件：19 树 token 逐一通过 `EventDefinition.Validate`（选项 + 条件）；非法名被拒；`EventActorFacts` 的 `GetSpecialtyTree` 与 `EventConditionEvaluator` 按父值判定 strategy 45/46 与 finance 55。
- 数据：`SpecialtyPerks.json` 8 个节点的 `specialtySkill` 均合法且父专精与 `specialty` 字段一致。
- 源码接线：`EventDefinition.cs` 白名单含 foreign_affairs/survival/logistics；`SpecialtyPerkDef.cs` 含 ForSpecialtySkill 与 specialtySkill；`SpecialtyPerkSystem.cs` 含 TryUnlockTree 与 ForSpecialtySkill；`TabletopChoice.cs` 含 GetSpecialtyTreeValue 与 actorSpecialtySkill。

## 未验收 / 顺延

- 真实 Unity COMPILE_OK / EditMode / PlayMode、整世界存档、WebGL（D213 收口）无 Unity 环境执行；本轮新增的两条 EditMode 测试仅静态落盘（已顺带修复 `KnowledgeAndEventTests.cs` 自 D217 后测试脱离类体的既有结构问题，使全部测试回到类内）。
- 19 树独立实践/存档列、UI 展示、Events.json 旧内容改写、D215 兵种改进顺延。
