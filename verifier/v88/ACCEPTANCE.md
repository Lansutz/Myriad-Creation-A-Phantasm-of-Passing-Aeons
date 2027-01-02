# v88 验收记录（D260 兵种分类学重设计，2027-01-02）

## 结果

- 验证器：`verifier/v88/UnitClassificationCheck.csproj`（`AssemblyName=UnitClassificationCheck`，纯核心，不依赖 Unity）
- Debug：`UNIT_CLASSIFICATION_CHECK_OK assertions=194`，exit=0
- Release：`UNIT_CLASSIFICATION_CHECK_OK assertions=194`，exit=0
- 回归：`verifier/v86` Debug/Release `UNIT_COMBAT_CHECK_OK assertions=193 data=14`；`verifier/v87` Debug/Release `CULTURE_UNIT_LINKAGE_CHECK_OK assertions=290`（均 exit=0）
- 全量回归：v23–v88 共 64 个验证器 × Debug/Release = 128 项全部 exit=0（日志 `verifier/runs/v88-runs.log`）
- A2：`A2_VERIFY_OK files=15 asmdefs=19 guids=1597`；`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`，exit=0
- EditMode：新增 `MyriadCreation/Assets/Tests/EditMode/UnitQualityRulesTests.cs`（3 用例：阈值/档名、连续修正与边界、质量与职能分离 + Army.QualityGrade 派生），`UnitCombatRulesTests`/`UnitCultureLinkageTests`/`UnitContentTests` 已同步 D260 语义；无 Unity 环境，未执行 Test Runner。

## 覆盖内容（194 断言）

1. **三轴结构**：`UnitTacticalRole` 8 项、无 `EliteInfantry`、`UnitCombatRules.RoleCount==8`；`UnitQualityGrade` 5 档且顺序 `Militia/Recruit/Regular/Veteran/Elite`；反射确认 `UnitDef` 无 `qualityGrade`/`quality` 字段（质量不在兵种模板，属于编制层）。
2. **真实 `Units.json`**：14 条加载进 `UnitCatalog`；逐条断言名称、职能、兵科、`countersRole` 指针、`requiredInnovations`；102 名“钢甲步兵”、role=1 HeavyInfantry、counters=4 ShockCavalry、革新 203，且保留 armor=6/brace=0.35；全部 14 条兵科与职能一致（步兵 0..2 / 骑兵 3..5 / 海军 6..7）；8 个职能全部覆盖；原文不含 `EliteInfantry`/“精锐”。新克制编号：100→2、101/102→4、110→0、111→1、200..203→2、210→0、300→7、301/302→6、303→-1。
3. **组成/混编只按职能**：101+102 权重全部进入 HeavyInfantry 桶、其他 7 个职能桶为 0；101+102 不再获得双职能 +3% 混编；被弩手（111）反重装时按同一 HeavyInfantry 池计算 10×60×0.35/(10×80+10×120)=0.105；201 冲击骑面对 101+102 的克制合并压力 >0.3 且不超 45% 封顶；101+110 仍 +3%；五职能混编（100/101/102/110/200/201）封顶 +12%（102 不额外计一职能）。
4. **文化链路**：Laethis（ethos_scholarly + 4 传统）对 101/102 均 ×1.15（levy .15）、102 陆战伤亡 ×0.95；steppe（warlike + pastoral_riding）对 102 ×1.20（levy .15 + warfare .05）、对 201 ×1.15（cavalry .10 + warfare .05）；证明文化映射按新 HeavyInfantry 归属作用于 102。
5. **质量规则**：-10/0/19.99/NaN→Militia，20/39.99→Recruit，40/59.99→Regular，60/79.99→Veteran，80/100/500→Elite；五档中文名 民兵/新兵/常备/老兵/精锐；战力 0→0.85、50→1.00、100→1.15、越界钳制；79→80 差值 0.003（连续无跳变）；组织损失 0→1.0、50→0.75、100→0.5；溃退训练项 0→+0.10、50→0、100→-0.10；追击 0→0.8、50→1.0、100→1.2；102 在任何训练等级下仍是 HeavyInfantry、仍克制 ShockCavalry。
6. **源码接线**：`GameEnums.cs` 含 `enum UnitQualityGrade` / `Elite = 4` 且无 `EliteInfantry`；`Army.cs` 含 `QualityGrade` 派生、`PowerMultiplier`/`GetGradeName`/`RetreatModifier`/`PursuitEfficiencyMultiplier` 调用且无旧公式；`CombatManager.cs` 组织损失走 `OrganizationDamageMultiplier` 且无旧公式；`GameWorld.Core.cs` 兜底 102 名“钢甲步兵”、HeavyInfantry、克制编号 4、无 `EliteInfantry`；`UnitQualityRules.cs` 含 20/40/60/80 阈值常量。

## 未验收 / 顺延

- 真实 Unity `COMPILE_OK`/EditMode/PlayMode、整世界存档、WebGL 无环境执行；`Army.cs`/`CombatManager.cs`/`GameWorld.Core.cs` 改动与 `UnitQualityRulesTests.cs` 只经源码断言与人工复查，未被 Unity 编译。
- 每团/每营质量下沉到 roster、战功/荣誉/传统给特定编制加质量、军团番号/精英编制状态未做；当前全军共享一个 `Army.training`/`QualityGrade`。
- AI 招募/补员/避战未读取 `QualityGrade`；UI 未展示质量档与来源；海战未接 `UnitQualityRules`；兵种名本地化与 D215 剩余命名/海战编制/战斗宽度顺延。
- D259 文档中“精锐步兵（102）不算征召”的旧表述已随 D260 失效：102 现为 HeavyInfantry，Laethis 的 `levy` 0.15 对其生效；v87 断言已同步（1.15/1.20/1.35），历史文档不改写，以 D260 文档和研究笔记 §24 为准。
