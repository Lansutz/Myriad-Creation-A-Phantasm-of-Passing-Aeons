# v39 神职/神格进入姓名语法（D209）验收

## 范围

按 `SEMANTICS_ROADMAP.md` D209，把 D208 的神职/神格语义接进姓名生成：

- **宗教上下文**：`NameGrammarContext` 增 `religionId`、`primaryOfficeConceptId`、`primaryNatureConceptId`、`patronageConceptId`；`PersonNaming.ApplyFaithContext` 写入；`PersonNaming.GenerateNamePart` 增带 `NameGrammarContext` 重载；`CharacterManager.FaithResolver` + `BuildNameContext(faithId)` 从 `FaithSystem.chiefDeityOffice`/`Deity` 取主神神职/神格/主保；`GenerateName(cultureId, type, faithId = -1)` 传给主要出生/建国/配偶/宫廷调用点；`GameWorld.Core` 注入 `_characterManager.FaithResolver = GetFaithSystem`。
- **office:/nature: 语素来源**：`NameGrammar` 接受 `office:<conceptId>`、`nature:<conceptId>`，只允许出现在 `compound:` 段内；必须是 `society.belief.office.*`/`society.belief.nature.*` 的叶子，不能是分类节点、退役混合 id 或普通概念；须与上下文的 `primaryOfficeConceptId`/`primaryNatureConceptId` 一致；词形来自语言 `Lexicon.csv`（不要求 `IsNameable`），这些概念仍不进命名空间。
- **原型兼容**：`NameFormatArchetypes.json` 的 `compoundSegmentKinds` 纳入 `office`/`nature`；`NameFormatArchetypeCatalog` 将两者视为神性语素：theophoric 的 `requiredConcepts: society.belief.divine` 由其满足，compound_given 的 `forbiddenConcepts: society.belief.divine` 同样禁止。14 条原型总数不变。
- **内容**：Laethis `Lexicon.csv` 35→41 行（creator=Ael、light=Lux、war_god=Bell、wisdom=Vid、healing=Med、fortune=Fel）。
- **验证**：新增 `verifier/v39/ReligionNamingCoreCheck`；v33–v38 同步 Laethis 词库 41 行、`GenerateName` 新签名与带上下文调用断言；EditMode `NamingGrammarTests` 新增 `ReligionContext_GatesOfficeAndNatureTheophoricMorphemes`；类型学样本 30→32。

## 必须满足

1. 语义目录 293 / 可命名 86 不变；`office`/`nature` 叶子不可命名；Laethis 词库 41 行且固定 6 个神职/神格词形；`Religions.json` 100 为 office=creator、nature=light。
2. `office:`/`nature:` 单独作槽位来源被拒；只在 compound 内且仅限对应分支叶子；分类节点、退役 id、错分支、非神职概念、语言缺词形均被拒；`compound:office:creator+lexicon:quality.glory` 与 `compound:nature:light+lexicon:quality.great` 合法。
3. 原型：含 office/nature 的复合 given 命中 `person.theophoric`、不命中 `person.compound_given`；带 `given_patronymic` 的这类格式合法；14 条原型不变、全部仍被样本命中。
4. 上下文：缺失上下文拒绝并生成失败（不造神名）；主神神职不同拒绝；office 槽不接受 nature 词形；真实 faith 100 的 creator+light 生成 AelGlor；PersonNaming 上下文入口确定性复现，无上下文入口返回空。
5. 真实接线：`NameGrammarContext`、`PersonNaming`、`CharacterManager`、`GameWorld` 源码断言与 EditMode 源码断言通过。
6. v39 Debug/Release 7903＋157；v33–v38 Debug/Release 全过（3630＋107 / 5129＋120 / 5366＋125 / 6354＋140 / 6920＋147 / 7832＋150）；15 个验证器工程 Debug 全过；A2 files=15 asmdefs=19 guids=1570；轨迹入 `verifier/runs/v39-runs.log`。

## 保留边界

- 未改 `SaintDef`；`patronage` 仅作为上下文携带，尚无姓名/称号消费者。
- `office:/nature:` 按设计只允许出现在 compound 段，不支持单槽位直接取神职/神格。
- 未补完整神祇群/节日/圣徒；未做 D210（家庭上下文/派生/姓前显示）、D211、D212。
- 未做真实 Unity COMPILE_OK / EditMode / PlayMode、存档往返、WebGL 与独立复核。
