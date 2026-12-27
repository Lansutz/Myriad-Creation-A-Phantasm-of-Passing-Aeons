# v38 神格/神职/主保三分与样本修正 验收

## 范围

在 v37（D207）之上，按用户 D207 后的要求：

- **样本库修正**：`Religions.json` 403 正名为「道教」（张道陵、天师道）；v37 类型学样本 4 处修正（古埃及 Amen+hotep → Amenhotep；阿拉伯 nisba → al-Hāšimī；纳瓦特尔单一标签；新增古诺斯母名式 Loki Laufeyjarson，样本 29→30）。
- **格式普适化**：`NameFormatArchetypes.json` 14 条按结构命名并放宽来源（`compound_given`、`given_lineage_nisba`、`family_given` 合并复合名分支、`family_generation_given`、`given_double_family`、新增 `given_matronymic`；given 可复合、family 可承自父母、patronymic 可复合）。
- **语义三分与细化**：`SemanticConcepts.json` 167→293；`society.belief.nature` 神格 4 类 48 叶、`society.belief.office` 神职 5 类 60 叶、`society.belief.patronage` 主保对象 25 叶；旧混用 `office.wisdom/light/.../war/...` 退役；战争领域 `war_itself` / `war_god` / `army_god` 分立并细化 victory/strategy/valor/terror/slaughter/duel/border。
- **数据与代码**：`Deity` 增 `natureConceptId`、`patronageConceptId`；`ReligionDef` 注释区分神职/神格；`Religions.json` 30 条 nodeType 0/1 条目改写（24 条有主神职、佛教 4 + 原始崇拜空、民间信仰 601 无单一主神 + 6 条主保条目）；`FaithSystem` 随 `deities` 携带三字段。
- **验证**：新增 `verifier/v38/SemanticOfficeRefineCoreCheck`（继承 v37 全部检查 + `SemanticOfficeRefinementChecks`）；v33–v37 同步语义计数 293 与宗教断言；EditMode `NamingGrammarTests` 更新原型 id/用例并加普适性负例。

## 必须满足

1. 语义目录 293 / 可命名 86（86×10 < 293×6）；person 34、goods 53、settlement 20、polity 8、dynasty 13；锚点分布不变（goods 62、terrain 10、epithet 21、trait 1、religion 1）；`nature`/`office`/`patronage` 及其所有后代均不具名、无锚点、有 gloss、parent 可解析。
2. 节点计数：nature 52（4 类 + 48 叶：9/13/9/17）、office 65（5 类 + 60 叶：10/10/13/15/12）、patronage 25。
3. 战争三概念：`office.warfare.war_itself`（战争本体）、`war_god`（主宰战事）、`army_god`（军队守护）存在且 gloss 两两不同并分别含「战争本体 / 主宰战事 / 军队」；另有 victory/strategy/valor/terror/slaughter/duel/border。
4. 旧混用 id `society.belief.office.{wisdom,light,time,fate,storm,sun,sea,war,fertility,death,healing,craft,fire}` 不存在；对应属性迁到 `society.belief.nature.*`。
5. 25 个主保对象概念齐全，`patronage.thieves` 含「盗贼」与 Hermes 示例。
6. `Religions.json` 无「仙教」，403 `religionName == 道教`；30 条 nodeType 0/1 条目每条 deity 的 `officeConceptId` 属 office 叶、`natureConceptId` 属 nature 叶且非空、office != nature、可选 `patronageConceptId` 属 patronage 叶；民间信仰 601 恰有 6 条带 patronage 的条目；无任何 deity 概念进入命名空间。
7. 原型库仍 14 条，旧 id（dithematic/nasab_nisba/family_compound_given/given_family_two）不存在；`given_family` 接受复合 given + 继承家姓且 `ValidateFormat` 通过，`family_given` 接受家姓 + 复合 given；`theophoric` 要求 divine、`compound_given` 禁止 divine；30 个样本（含母名式）全部落原型且 14 原型全命中。
8. v33–v38 Debug/Release 通过；全量回归 42 工程通过；A2 `files=15 asmdefs=19 guids=1570`；轨迹入 `verifier/runs/v38-runs.log`。

## 保留边界

- 神职/神格/主保语义尚未进入姓名语法（`office:`/`nature:` 来源未做，列入 D209）；完整神祇群/节日/圣徒列表未做。
- 主保对象仅民间信仰 6 条样本使用，其他宗教留空（并非所有文明有主保观念）。
- 古埃及 Amenhotep、阿拉伯 al-Hāšimī、古诺斯母名式为类型学样本纠错，非内容数据；样本仍为结构示例。
- 未更新 `SaintDef`（仍无 patronage 字段）；未改 `Doctrines.json`；未新增 C# 源文件（无新 .meta）。
- 无独立复核、无真实 Unity COMPILE_OK／EditMode／PlayMode、无存档往返、无 WebGL/发布验收。
