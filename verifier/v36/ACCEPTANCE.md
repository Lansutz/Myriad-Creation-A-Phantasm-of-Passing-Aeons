# v36 头衔↔名字双向桥、派生后缀与神祇名单 验收

## 范围

在 v35（D205 姓名类型学）之上，按用户 D205 后的纠正与「同步进行」要求，一次处理四件事：

- **纠正**：头衔（皇帝/可汗）不是语义概念——`SemanticConcepts.json` 删 `society.roles.emperor`、`society.roles.khagan`，`society.roles.king` 撤 `title` 锚点回归纯概念；`anchorKind = title` 整类撤销（148 概念 / 86 可命名 / person 34 / polity 8 / dynasty 13）。
- **头衔↔名字**：`Content.Modding/TitleFormDef.cs`（+meta）；`LanguageDef.titleForms` + `titlePattern`；`NameGrammar` 新增 `title:<titleId>` 来源；`TitleDef`/`TitleDefinition`/`TitleManager` 透传 `titleName`；`Titles.json` 15 条增 `titleName`；`Simulation.Generation/TitleNaming.cs`（+meta）承载 `FindTitleWord`/`ComposeRulerTitle`；`RealmTitleEvolution.GetRulerTitleDisplay` 删除按 titleId 硬编码中文词的 `TitleWord` switch，经 `ContentRegistry.Cultures` + `ContentResolvers.Languages` 取语言词形/模式，否则退回 `titleName` + `{base}之{title}`；Laethis `Language.json` 增 `titleForms`（`title_king → Rik`）与 `titlePattern = "{title} {base}"`。
- **派生后缀**：`NameSlotDef.suffix`（默认 `""`）；`NameGrammar.GenerateParts` 追加后缀、`ValidateSlotValue` 先剥离后缀再校验基值、`ValidateFormat` 拒绝 >12 字符或含空白的后缀；样本：俄语男女、冰岛男女、赫梯（`pool:city` + `ili`）、希腊（`ides`）、蒙古（`iin`）、泰米尔（`.`）、Laethis 词库词 + `ric`；新增日本（源頼朝）、朝鲜（金敏俊）；凯尔特 `Cingetorix` 的 `rix` 改由 `title:title_king` 供词。
- **神祇名单缺口**：`ReligionDef` 增 `chiefDeity`/`deities`；`GameWorld.Core` 建 faith 运行态时复制进 `FaithSystem`；`Religions.json` 7 根 + 23 个 faith 节点声明两字段（24 条有主神；佛教三系、原始崇拜/民间信仰刻意留空）。
- **验证**：v36 `TitleAffixDeityCoreCheck` 继承 v35 全部检查并新增 `TitleAffixDeityChecks`；v33/v34/v35 同步内容计数、title 锚点负面断言与 `title:title_king` 示例；EditMode `NamingGrammarTests` 17→20 项；文档见 research §19、`NAMING_SEMANTICS_SYSTEM.md` §5.6、`SYSTEM_MASTER_PLAN.md` P3.6、`DECISIONS.md` D206、`PROJECT.md`。

不新增平行系统、不改 SaveVersion、不改 Laethis 的 `Lexicon.csv`/`NameFormats.json`/词池（既有主格式与 v34 person 断言不变）。

## 必须满足

1. 语义目录：`society.roles.emperor/khagan` 不存在；`society.roles.king` 存在但 `!IsNameable`；目录中无 `anchorKind = "title"`；148 概念 / 86 可命名（86×10 < 148×6）/ person 34 / polity 8 / dynasty 13 / goods 53 / settlement 20；锚点 goods 62、terrain 10、epithet 21、trait 1、religion 1。
2. `title:` 源：Laethis `title:title_king` 合法（词形 `Rik`）、`title:title_duke` 不合法；`title:title_king` 作 `given` 生成「Rik Velsor」，`Rex` 被拒。
3. `TitleNaming`：`FindTitleWord(laethis,"title_king")=="Rik"`、`title_duke` 为空；`ComposeRulerTitle("拉希斯人","title_king","王",laethis)=="Rik 拉希斯人"`；无语言 →「拉希斯人之王」；有词形无模式 →「拉希斯人 Rex」；`titlePattern="{title} of {base}"` →「Rex of 拉希斯人」；无词形有模式 → 通用称谓词 + 模式。
4. 接线：`RealmTitleEvolution.cs` 含 `TitleNaming.ComposeRulerTitle`/`ResolveLanguage(primaryCultureId)`/`titleDef.titleName`，不含 `title_emperor`/`title_khagan`/`TitleWord(`；`TitleDef`/`TitleDefinition` 含 `public string titleName`；`TitleManager` 含 `titleName = def.titleName`；`LanguageDef` 含 `List<TitleFormDef> titleForms` 与 `string titlePattern`；`Titles.json` 15 条都有非空 `titleName`（王/皇帝/大汗/公爵…）；`Laethis/Language.json` 含 `title_king`/`Rik`。
5. suffix：`ValidateFormat` 对 13 字符后缀与含空白后缀报错；`GenerateParts` 取值含后缀（如 `Antonovich`）；`ValidatePersonName` 接受「带正确后缀 + 真实基名」，拒绝缺后缀或基名不符；俄语男「Ivan Antonovich Petrov」、女「Olga Antonovna Petrova」、冰岛男「Bjorn Eriksson」、女「Astrid Eriksdóttir」、赫梯「Hattusili」（`Hattus` 被拒）、希腊「Perikles Xanthippides」、蒙古「Tsakhiagiin Elbegdorj」（`Tsakhiag` 被拒）、泰米尔「K. Duraisamy」、日本「源頼朝」、朝鲜「金敏俊」、Laethis 词库 `Morric` 均实跑；类型学样本 ≥ 28。
6. 神祇：`ReligionDef` 有 `chiefDeity` 与 `List<Deity> deities`；`GameWorld.Core` 含 `faithSystem.chiefDeity = value.chiefDeity` 与 `faithSystem.deities.AddRange(value.deities)`；`Religions.json` 45 条中 nodeType 0/1 的 30 条都声明两字段，24 条有主神（`deities[0].name == chiefDeity` 且有 `domain`），6 条故意为空且 `deities` 长度为 0；逐条断言 104/105/102/103/120=雅威、201/202/203=安拉、301/302/303 空、401=昊天上帝、403=太上老君、501/504=阿胡拉·马兹达、503=祖尔万、601 空。
7. 历史同步：v33 Debug/Release 2347＋107、v34 3846＋120、v35 4083＋125；v36 Debug/Release 4339＋138；40 个工程（33 项历史 + v28/v31–v36）Debug 全过；A2 `files=15 asmdefs=19 guids=1567`；轨迹入 `verifier/runs/v36-runs.log`。

## 保留边界

- 未做 Kosename 截短/改写派生、变格基形（冰岛属格、俄语 -ович 前辅音处理）、性别化姓氏词尾；冰岛/赫梯样本是结构近似（research §19.1 标注置信度）。
- 神名尚未进入姓名语法（无 `deity:` 类来源；`society.belief.divine` 仍只锚 `religion:100`）；未补完整神祇群/节日/圣徒。
- Laethis 主格式与词库未改；`titleForms` 仅 `title_king→Rik`，其余 14 个头衔与 14 个近义词位无词形；其他语言仍只有 Laethis。
- `AnchorGenerator` 仍硬编码；`goods` 域物产命名、`CharacterData.fullName` 姓前格式、王朝/政体/氏族命名、亲属上下文注入未做。
- 无独立复核、无真实 Unity COMPILE_OK／EditMode／PlayMode、无整世界存档往返、无自然局长跑、无 WebGL/浏览器/发布验收。
