# 语言—命名—语义系统（D203 + D204 + D205 + D206 + D207 + D208 + D209 + D210）

> 挂靠：`SYSTEM_MASTER_PLAN.md` §9.4 P3.6（内容/本地化/尾巴）＋ S11 文化；证据见 `docs/plan-v3/research/NAMING_SEMANTICS_FACTS.md`；决策见 `DECISIONS.md` D203、D204、D205、D206、D207、D208、D209、D210。
> 状态：**核心验证器通过（verifier v33、v34、v35、v36、v37、v38、v39），尚未经过真实 Unity COMPILE_OK／EditMode／PlayMode**。本文件只写已落地的切片实际存在的东西。

## 0. 问题

切片前，语言只有 `LanguageDef` 的 4 个名字词池（male/female/family/city）与 `PlaceNameGenerator` 硬编码地貌后缀；`CharacterManager.GenerateName` 与 `AnchorGenerator.GenerateName` 直接拼字符串。没有：

- 跨语言共享的**语义概念层**（什么词存在、哪个词能拿来起名）；
- 语言自己的**词形表**（概念 → 该语言的词）；
- 可配置的**姓名格式模板**与**合法组合校验**（顺序、必填、性别、亲属来源、避讳）。

这三层就是本切片补的东西。**不做**：第二套命名/语义系统；不替代 `Goods.json`、`PlaceNameGenerator`、`Epithet`、`CharacterManager` 的既有数据结构。

## 1. 四层结构与真源

| 层 | 真源文件（Base） | 代码 | 职责 |
|---|---|---|---|
| 语义概念目录 | `Language/SemanticConcepts.json` | `SemanticConceptCatalog`（静态，`Initialize/Reset` 由 `ContentRegistry` 调用；Mods 同名文件按 `conceptId` 覆盖） | 概念 id、语义场层级（`parentId`）、模拟锚点、命名空间白名单、权重 |
| 语言词库 | `Language/<语言>/Lexicon.csv` | `LexiconDef`（`LanguageDef.lexicon`，由 `ContentDefinitionIndex.PackLexicon` 载入） | 概念 → 该语言的词形（`conceptId,form,wordClass`） |
| 姓名格式 | `Language/<语言>/NameFormats.json` | `NameFormatDef`/`NameSlotDef`（`LanguageDef.nameFormats`，由 `ContentDefinitionIndex.LoadNameFormats` 载入） | 槽位序列、取词来源、分隔符、性别、必填、重复上限 |
| 姓名格式原型 | `Language/NameFormatArchetypes.json` | `NameFormatArchetypeDef`/`NameFormatArchetypeSlotDef` + 静态 `NameFormatArchetypeCatalog`（`Initialize/Reset` 由 `ContentRegistry` 调用；Mods 同名文件按 `archetypeId` 覆盖） | 从文明样本抽象出的可复用格式骨架（14 条，按结构命名、来源放宽面向普适；D207 建立、D208 普适化），`NameFormatDef.archetypeId` 指向它、`Matches` 逐槽核对、加载期告警（见 §5.7/§5.8） |
| 姓名语法 | — | `NameGrammar`（`Simulation.Generation`，纯函数） | `StructureMatches`/`Compose`/`ValidateFormat`/`ValidateSource`/`ValidatePersonName`/`Generate`/`GenerateParts`（D204）；`compound:` 复合语素来源（D205）；`title:` 头衔词形来源与槽位 `suffix` 派生后缀（D206）；`ValidateFormat` 追加原型一致性校验（D207）；`office:`/`nature:` 宗教语素来源（只允许在 compound 段内、须与宗教上下文主神神职/神格一致，D209）；`derivation` 派生方式 none/suffix/root/truncate（D210） |
| 头衔词形与称谓 | `Language/<语言>/Language.json` 的 `titleForms`/`titlePattern`；`Base/Title/Titles.json` 的 `titleName` | `TitleFormDef`（`LanguageDef.titleForms`）、`TitleNaming`（`Simulation.Generation`） | 语言对头衔的叫法（`titleId → word`）、统治者称谓拼装模式、通用称谓词兜底（D206，见 §5.6） |
| 神格/神职/主保对象语义 | `Language/SemanticConcepts.json` 的 `society.belief.nature.*`（神格）/`society.belief.office.*`（神职）/`society.belief.patronage.*`（主保对象）；`Religion/Religions.json` 的 `faithType`/`chiefDeityOffice`/`deities` | `Deity{officeConceptId, natureConceptId, patronageConceptId, importance}`、`ReligionDef.chiefDeityOffice/faithType`、`FaithSystem.chiefDeityOffice/type`（`GameWorld.Core` 复制）、`FaithType.Dualistic` | 神祇以神格/神职/主保语义概念 id 而非专名入库；神格与神职分属两支（D207 建立、D208 三分细化，见 §5.7/§5.8） |
| 宗教命名上下文 | `Language/<语言>/Lexicon.csv`（新增神职/神格词形行） | `NameGrammarContext{religionId, primaryOfficeConceptId, primaryNatureConceptId, patronageConceptId}`、`PersonNaming.ApplyFaithContext`、`CharacterManager.FaithResolver/BuildNameContext`、`GameWorld.Core` 注入 | 人物所属信仰的主神神职/神格进入姓名生成上下文（D209，见 §5.9） |
| 家庭上下文与派生姓名 | `Lexicon.csv` 第 4 列 `alternateForms`（可省）、`NameFormats.json` 槽位 `derivation` | `NameSlotDef.derivation`/`NameDerivations`、`NameGrammar.ApplyDerivation/NormalizeRoot/AlternateFormsFor`、`PersonNaming.ApplyFamilyContext/GetDisplayStyle`、`CharacterManager` 出生取名与 `CharacterData.fullName` 显示顺序 | 父/母名姓、同辈名进入命名；词位替代形支撑昵称与属格基形；姓前式显示不改存储字段（D210，见 §5.10） |

依存方向：`Content.Modding`（概念/词位/格式定义 + 目录）← `Simulation.Generation`（`NameGrammar`）← 内容；`NameGrammar` 不依赖 Unity 状态，`Random` 同 seed 同结果（同 D203 验证器与 EditMode 测试）。

## 2. 语义概念目录与命名空间白名单

`SemanticConceptDef` 字段：

| 字段 | 含义 |
|---|---|
| `conceptId` | 点分概念 id，如 `economy.metal.gold`、`nature.landform.valley`、`economy.labor.slave` |
| `parentId` | 上位概念（空 = 顶层语义场） |
| `semanticField` | 顶层语义场：`nature` / `kin` / `society` / `economy` / `polity` / `quality` / `action` |
| `gloss` | 中文释义（仅供编辑与校验阅读） |
| `anchorKind` / `anchorId` | **模拟锚点**（必须对得上真实内容实体）：`goods` → `Goods.json` 的 `goodsId`；`terrain` → `PlaceNameGenerator` 的 10 个地貌语义键；`epithet` → `Epithets.json` 的 `id`；`trait` → `Traits.json` 的 `traitId`；`religion` → `Religions.json` 的 `religionId`；空 = 纯概念。**D206 起 `title` 不再是锚点**（头衔是独立系统，见 §5.6） |
| `nameScopes` | 可进入的命名域（白名单 `NamingScopes`：`person` / `dynasty` / `settlement` / `polity` / `goods`）；空 = 不具名 |
| `nameWeight` | 1..10 命名权重；0 = 不具名（D204 起被 `PlaceNameGenerator.PickTerrainSemantic` 作聚落地貌词干抽词权重消费） |

**硬规则**（v33 全量断言）：

1. 每个概念有 `semanticField` 与 `gloss`；`parentId` 必须可解析；层级无环；顶层根恰好是 7 个语义场。
2. **进入命名空间 ⇔ 有模拟锚点 + 声明 `nameScopes` + 权重 1..10**；不具名概念权重必须为 0。
3. 锚点必须对得上真实游戏内容：`goods` 锚点必须是 `Goods.json` 现存 `goodsId`；`terrain` 锚点必须是 `PlaceNameGenerator` 现存地貌键；`epithet`/`trait`/`religion` 锚点必须分别是 `Epithets.json`（`id`）、`Traits.json`（`traitId`）、`Religions.json`（`religionId`）的现存 id（D205 起，verifier v33–v36 全量断言）；**目录中不得出现 `title` 锚点**（D206）。
4. **命名空间不过于繁荣**：293 个概念里 86 个进入命名空间（< 60%，86×10 < 293×6），五个域分别：`goods` 53、`settlement` 20、`person` 34、`polity` 8、`dynasty` 13（一个概念可属多域，故域计数之和 > 86）。锚点分布：`goods` 62、`terrain` 10、`epithet` 21、`trait` 1、`religion` 1（D206 删称号概念 2 个、撤 king 锚点后 148/86；D207 增 19 个 office 节点后 167/86；D208 拆分为神格 53、神职 66、主保对象 26 节点并细化，目录 167→293、可命名仍 86）。
5. 反面清单（有锚点但**刻意不具名**）：`economy.labor.slave`（奴隶是贸易品）、`economy.material.fertilizer`（化学肥料）、7 个矿石（`economy.ore.*`）。仍是纯概念（无锚点、不具名）的有：`kin.term.*`、`society.roles.priest/smith/farmer/freeman`、`society.people`、`society.belief`（分类节点）、`polity.*`、`quality.fate/new/old/high`、`action.cross/dwell` 等——语义系统有词汇，但没有命名空间。

当前 62 条物产**全部**各有 1 个 `goods` 锚点概念（53 条可具名 + 9 条只作锚点不具名）；10 个地貌键全部有 `terrain` 锚点概念且全部可具名（聚落/政体命名）。D205 引入、D206 校正后的可命名概念（对照表见 research 文档 §18 与 §19.2）：品质 12 个（courage/mercy/patience/fortune/love/peace/holiness/beauty/protection/wisdom/poetry/piety）、既有 quality.justice/great/glory/freedom、图腾兽 2 个（wolf/lion）、神名要素 `society.belief.divine`（religion:100）、祈使动词 `action.give`（trait generous_2）、既有 action.guard/fight/build。曾经的称号概念 `society.roles.emperor/khagan` 已删除、`society.roles.king` 已回归纯概念（D206：头衔不属语义目录，见 §5.6）。

## 3. 语言词库

`Lexicon.csv`（`conceptId,form,wordClass`）把概念绑到该语言的词形。Laethis 现有 35 条：10 地貌（`nature.landform.valley→Vael`、`mountain→Karn`…）、4 水系、3 家畜、3 金属（`economy.metal.gold→Aur`、`iron→Irc`、`silver→Silv`）、2 纺织/食物/材料、5 质量词、2 社会角色、4 亲属词。

- 每个词位必须绑定已存在的概念；同一概念在同一语言只有 1 个词位（v33 断言）。
- 词库**可以**收录非具名概念（`kin.term.father→Faed` 等普通词汇）；但**只有进入命名空间的概念词形才允许被姓名格式当作取词来源**（见 §4）。D203 时 `quality.great(Mor)`、`quality.glory(Glor)`、`quality.freedom(Frith)`、`society.roles.king(Rik)` 在 Laethis 词库里只是普通词（不具名），D205 给它们挂上 epithet/title 锚点后，它们直接成为可作语素的真内容——Laethis 词库本身未增删（仍 35 条）。

## 4. 姓名格式与合法组合

`NameFormatDef`：`formatId`、`archetypeId`（D207：所依据的抽象格式原型，空 = 未声明）、`languageId`、`scope`（命名域）、`gender`（`any/male/female`）、`primary`、`separator`、`slots[]`。
`NameSlotDef`：`role`、`source`、`required`、`separator`、`gender`、`maxCount`（1..8）、`suffix`（D206：派生后缀，接在取值末尾并与取值一同保存/显示；≤12 字符、不得含空白；校验时先剥离后缀再按 `source` 校验基值）。

**角色词表** `NameSlotRoles`：`given` / `family` / `patronymic` / `matronymic` / `generation` / `clan` / `nisba` / `epithet` / `dynasty`。

**取词来源** `source`：

| source | 含义 |
|---|---|
| `pool:given` | 语言词池：按上下文性别取 `maleNames`/`femaleNames` |
| `pool:family` / `pool:city` | 语言 `familyNames` / `cityNames` |
| `lexicon:<conceptId>` | 语义概念 → 该语言词形；**概念必须在命名空间内**（有锚点 + `nameScopes`），否则拒绝 |
| `kin:father.given` / `kin:mother.given` / `kin:father.family` / `kin:mother.family` / `kin:self.family` / `kin:parent.clan` | 亲属继承：取值必须**等于**上下文里的真实亲属值 |
| `compound:<src1>+<src2>[+<src3>[+<src4>]]`（D205） | 复合语素串：2–4 段、不可嵌套，各段按自己的来源取词后**直接相接**（无分隔符）；`ValidateSource` 逐段校验；取值校验用递归切分确认「值 = 各段合法取值按序相接」，顺序颠倒 / 半段 / 带尾巴一律拒绝（`SplitCompound`/`CompoundMatches`） |
| `title:<titleId>`（D206） | 语言 `titleForms` 里该头衔的词形（如 Laethis `title:title_king` → `Rik`）——「头衔变名字」的语素；语言未给该词形即拒；取值必须等于该词形 |

**校验规则**（`ValidateFormat` 与 `ValidatePersonName`）：

- 格式：`formatId` 非空、`scope` 与 `gender` 在白名单、`slots` 非空、每槽 `role`/`gender`/`maxCount` 合法、`source` 可用、至少 1 个必填槽；`person` 域的格式**恰好 1 个 `given` 槽**（其他域不限）。D207 起若格式声明了 `archetypeId` 且原型目录已加载，`ValidateFormat` 追加核对：未知原型 id 或与原型不符（`NameFormatArchetypeCatalog.Matches`）即报错。
- 结构：`roles` 序列必须与槽位模板吻合（允许可选槽缺席、`maxCount>1` 的有界重复，如 nasab 父名链）；**顺序是语法的一部分**（`family, given` ≠ `given, family`）。
- 值：必填非空；`slot.gender` 与 `isMale` 一致；`pool:` 值必须真实在对应词池；`lexicon:` 值必须等于该概念词形；`kin:` 值必须等于真实亲属值。
- 人名附加约束：`given`（以及 D205 起的 `generation` 槽——行辈字同属个人名）不得含 `tabooCharacters` 中任一字（避讳）；`given` 不得在 `siblingGivenNames` 中（同辈重名，只约束 given）；`given != family`。
- `Generate(format, ctx, rng, out errors)`：按 `source` 取词 → 组值 → 用同一套校验复核 → 返回 `Compose` 结果。
- `GenerateParts(format, ctx, rng)`（D204）：同一流程返回分槽结果 `NameGrammarResult`（按槽位顺序的 `roles`/`values`、`errors`、`display`，`GetValue(role)` 取该角色第一个非空值）；`Generate` 只是它的字符串投影。消费者用 `GetValue("given")`/`GetValue("family")` 取人物名的名与姓。

**Laethis 现行格式**（`NameFormats.json`，2 个）：`laethis.person.male` / `laethis.person.female`，槽位 `given (pool:given)` + `family (pool:family, sep " ")`，`given` 分隔符为空、`family` 前加空格 →「Vaelic Velsor」。D205/D206 未改 Laethis 的既有格式与词库（v34 的 person 断言依赖主格式仍取词池名）；`Language.json` 在 D206 增 `titleForms`（`title_king → Rik`）与 `titlePattern = "{title} {base}"`；真实内容已可直接写 `compound:lexicon:quality.glory+title:title_king` →「GlorRik」（v35/v36 实测）与 `title:title_king` →「Rik Velsor」，等后续切片给 Laethis 补复合人名格式再切主格式。

**各文明姓名格式怎么表达**（同一套槽位角色 + source；以下均为 v33 与 EditMode 测试里的**合成格式**，不是已 ship 内容）：

| 文明 | 槽位序列（role/source） | 关键约束 |
|---|---|---|
| 罗马 tria nomina | `given(pool:given)` + `family(pool:family)` + `epithet(lexicon:<锚定概念>, 可选)` | 别号必须来自命名空间内概念的词形（测试用 `economy.metal.gold`→Aur） |
| 阿拉伯 nasab 链 | `given(pool:given)` + `patronymic(kin:father.given, maxCount=2)` | 重复上限 2；每级父名必须等于真实父名 |
| 俄语 | `given` + `patronymic(kin:father.given)` + `family(pool:family)` | 父称槽缺父名上下文即非法 |
| 冰岛/埃塞俄比亚式链 | `given(pool:given)` + `patronymic(kin:father.given)`（可多级 `maxCount`） | 无 `family` 槽 |
| 西班牙双姓 | `given` + `family(kin:father.family)` + `family(kin:mother.family)` | 双姓各绑真实父母姓，母姓写错即拒绝 |
| 汉语/韩语/日语 | `family(pool:family)` + `given(pool:given)`，`separator=""` | 姓在前；避讳字、同辈重名、名=姓 |
| 氏族/王朝 | `clan(kin:parent.clan)`（`scope=dynasty`） | 继承自父系氏族名，canon 不符即拒绝 |

**D205 类型学样本（verifier v35 + EditMode，均为合成语言，复用真实语义目录的锚定概念）**：

| 文明 / 类型 | 结构（role/source） | 例 |
|---|---|---|
| 阿卡德 / 巴比伦 · 神名句子式（2 段 / 3 段） | `given(compound:lexicon:society.belief.divine+lexicon:action.give[+lexicon:quality.protection])` | Nabiddin、Nabšumuiddin |
| 古埃及 · 神名+秩序 | `given(compound:lexicon:society.belief.divine+lexicon:quality.justice)` | Atenmaat |
| 古希腊 · 双词干（男/女） | `given(compound:…divine+action.give)` / `given(compound:…divine+quality.love)` | Theodoros、Theophilē |
| 希伯来 · 神名句 + ben 父名 | `given(compound:divine+give)` + `patronymic(kin:father.given, sep " ben ")` | Yehonatan ben David |
| 日耳曼 · 双词干 | `given(compound:quality.great+quality.wisdom)` | Æþelræd |
| 凯尔特 · 战+王 | `given(compound:lexicon:action.fight+title:title_king)`（`rix` 由该语言 `titleForms` 供词，D206） | Cingetorix |
| 斯拉夫 · 神+赐 | `given(compound:divine+action.give)` | Bogdan |
| 伊朗 · 神+护佑 | `given(compound:divine+quality.protection)` | Bagabuxša |
| 古罗马 · tria nomina | `given(pool)` + `family(pool)` + `epithet(lexicon:quality.fortune, 可选)` | Marcus Valerius Felix |
| 阿拉伯 · nasab + nisba | `given(pool)` + `patronymic(kin:father.given, sep " ibn ")` + `nisba(pool:city, sep " al-")` | Muhammad ibn Abdullah al-Hāšim |
| 汉语 · 姓+行辈字+复合名 | `family(pool)` + `generation(lexicon:quality.patience)` + `given(compound:wisdom+courage)`，`sep ""` | 王仁智勇（避讳命中行辈字即拒） |
| 蒙古 · 父名属格 | `patronymic(kin:father.given, suffix "iin")` + `given(pool, sep " ")`（D206 由 `suffix` 承载，不再借 separator） | Tsakhiagiin Elbegdorj |
| 埃塞俄比亚 · 本名+父名 | `given(pool)` + `patronymic(kin:father.given)` | Täsfaye Mariam |
| 泰米尔 · 父名首字母前置 | `patronymic(kin:father.given, suffix ".")` + `given(pool, sep " ")`（D206） | K. Duraisamy |
| 纳瓦特尔 / 玛雅 · 历法日符单名 | `given(lexicon:nature.animal.wolf)`（mononym） | Cuetlachtli |
| 阿坎 · 日名单名 | `given(pool)`（mononym） | Kwame |
| 诺斯 · 本名+绰号 | `given(pool)` + `epithet(lexicon:quality.courage, 可选)` | Thorstein rauði |

## 5. 消费者接线现状（D204）

- **人物名（已接线）**：`CharacterManager.GenerateName(cultureId, type)` 已由 `static` 改为实例方法；解析 文化包 → `data.languageId` → `ContentResolvers.Languages` → `PersonNaming.GenerateNamePart(language, type, NamingSeed, NamingDay, _nextCharacterId)`（type 0 男名／1 女名／2 姓）。`PersonNaming` 提供 `FindPrimaryFormat`（`person` 域：优先性别匹配且 `primary`，其次 `gender=="any"`，再次任意 person 格式）、`HasPersonFormat`、`TryGenerate`（校验失败时清空 given/family 并返回 false，不向调用方外泄半成品）与 `GenerateNamePart`（`DeterministicRandom.Create(seed, day, entityId*131 + type*17 + 7)`；type 2 取 family 槽，否则取 given）。`GameWorld.Core.InitializeSubsystems` 在 `_characterManager.Realms = realms;` 之后注入 `NamingSeed = randomSeed`、`NamingDay = currentDay`。语言无人名格式、组合不合法或取不到该段时回退 `ContentQueries.GetRandomName` 旧词池（旧路径 rng 为空时的 `new Random(0)` 同名缺陷因此不再在真实主路径上）。
- **聚落名（已接线）**：`PlaceNameGenerator.FindTerrainWord(lang, semantic)` 在语义目录已载入且该地貌概念在 `settlement` 域可具名时取 `language.lexicon` 的词形，否则回退 `terrainWords`（旧内容与 `PlaceNameGeneratorTests` 测试语言仍走回退）；`PickTerrainSemantic(lang, suffixSemantic, rng)` 按 `nameWeight` 加权抽可选地貌词（须 `CanCombine` 且有词形）；`GenerateFromLanguage(lang, suffixSemantic, rng)` = 地貌词干 + `placeSuffixes` 后缀词。`GameWorld.Simulation.CreateCity`：`GenerateFromLanguage(value2, "city", DeterministicRandom.Create(randomSeed, currentDay, num*31 + 1))` → 空则 `FounderCity`（建城者纪念名）→ 空则「新市镇」。`CreateWildernessSettlement`：`"home"`＋`num*31 + 2` 同构，生成结果为空时不覆盖默认「新拓居地」。Laethis `Language.json` 的 `placeSuffixes`：city→hold、port→port、fort→wick、region→mark、home→stead（词形取自 `CityNames.csv`：Vaelport、Cinderhold、Thornstead、Bramwick、Pelford、Rynhaven；古英语地名要素证据见 research 文档 §16）。`nameWeight` 由此第一次有真实消费者，`nameScopes` 也第一次成为过滤条件（`sea` 只属 `polity` 域，永不作聚落词干）。
- **仍走旧路径 / 未接线**：`AnchorGenerator.GenerateName` 仍硬编码地貌名（被 v2/v3/v4 编译，不在本切片）；`EpithetCatalog` 81 条仍零引用；`goods` 域 53 个物产概念仍无命名消费者；`CharacterData.fullName` 仍是 `firstName + " " + lastName`，姓前格式无法在完整名串里表达；没有 UI 显示。
- **验证**：`verifier/v34/NamingConsumersCoreCheck`（Debug/Release）`NAMING_CONSUMERS_CORE_CHECK_OK assertions=3652 wiring=120`（继承 v33 的 2153＋107）；33 项历史核心工程 + v28/v31/v32/v33 共 37 项全过；A2 GUID 1565（+1 `PersonNaming.cs.meta`）。Unity 侧 `NamingGrammarTests` 15 个 `[Test]`（D203 的 11 + D204 的 4）与既有 `PlaceNameGeneratorTests` 4 个，均未由真实 Test Runner 执行。

## 5.5 姓名类型学与语义多样性（D205）

- **缺口先修**：D203/D204 的 `given` 槽只能取单一来源的一个值，双词干/神名句子式/祈愿式/行辈字+复合名都拼不出来——这是命名系统自身的缺损，先修它（`compound:` 来源，见 §4），再补语义要素。
- **锚点扩容**：`anchorKind` 增 `epithet`/`title`/`trait`/`religion`，概念 131→150、可命名 63→89（比例仍 < 60%）、`person` 域 11→37；新增 18 个概念、给 8 个既有概念挂上锚点（op. cit. §2 与 research §18）。`Epithets.json`（81）、`Titles.json`（15）、`Traits.json`（108）、`Religions.json`（45）第一次以「命名要素语义的模拟落点」身份进入命名系统（而非新开抽象）。
- **样本库**：verifier v35 的 `NamingTypologyChecks` 用 17 个文明/时期组、19 个样本（阿卡德 2 段/3 段两式、希腊男女两式，其余各 1 式）逐项实跑「格式合法 → 角色序列吻合 → 期望名过校验 → 组合串一致 → 同 seed 复现 → 篡改末槽被拒」；EditMode `NamingGrammarTests` 追加 `CompoundSource_JoinsSegmentsAndValidatesDecomposition` 与 `TypologySamples_CoverAncientAndModernNameStructures` 两项。
- **验证**：`verifier/v35/NamingTypologyCoreCheck`（Debug/Release）`NAMING_TYPOLOGY_CORE_CHECK_OK assertions=4109 wiring=125`；v33 断言 2153→2376、v34 3652→3875（内容计数 131/63/… 改为 150/89/53/20/37/11/16，并新增四种锚点的存在性断言）；33 项历史核心工程 + v28/v31/v32/v33/v34 全过；A2 `files=15 asmdefs=19 guids=1565`。

## 5.6 头衔↔名字双向桥、派生后缀与神祇名单（D206）

- **头衔不是语义概念**：接受用户纠正——皇帝/可汗等本身就是头衔，而且「头衔可变成名字、名字也可变成头衔」。语义目录删除 `society.roles.emperor/khagan`、`society.roles.king` 撤销锚点回到纯概念，`anchorKind = title` 整类撤销（148 概念 / 86 可命名）。
- **头衔变名字**：`LanguageDef.titleForms`（`titleId → word`）+ `NameGrammar` 的 `title:<titleId>` 来源；凯尔特样本 `Cingetorix` 的 `rix` 改由 `title:title_king` 供词；Laethis `title_king → Rik` 可作 `<given>` 生成「Rik Velsor」或复合「GlorRik」（verifier v36 / EditMode 实测）。
- **称谓数据驱动**：`Titles.json` 增 `titleName`（15 条）；`TitleNaming.ComposeRulerTitle(baseName, titleId, canonicalWord, language)` —— 语言有词形用词形（默认模式 `{base} {title}`）、语言有 `titlePattern` 用模式（Laethis `{title} {base}` →「Rik 拉希斯人」）、否则退回 `titleName` + `{base}之{title}`（保持「拉希斯人之王」）。`RealmTitleEvolution.GetRulerTitleDisplay` 删除按 `titleId` 硬编码中文词的 switch，文化→语言经 `ContentRegistry.Cultures` + `ContentResolvers.Languages` 解析（与 `CharacterManager` 同路径）。
- **派生后缀 `suffix`**：`NameSlotDef.suffix` 接在槽位取值末尾，随值保存/显示；校验先剥离再走该槽 `source`；格式校验拒绝 >12 字符或含空白的后缀。样本：俄语男 `Antonovich`/女 `Antonovna`、冰岛男 `Eriksson`/女 `Eriksdóttir`、赫梯籍属 `Hattus+ili`=`Hattusili`（地名槽 + 后缀）、希腊父称形容词 `Xanthipp+ides`=`Xanthippides`、蒙古 `Tsakhiagiin`、泰米尔 `K.`；另有 Laethis 词库词 + 后缀（`quality.great` `Mor` + `ric` = `Morric`）验证后缀对词库来源同样生效。新增东亚样本：日本「源頼朝」（姓+名连写）、朝鲜「金敏俊」（姓 + 语义语素复合名）。
- **神祇名单缺口已补**：`ReligionDef` 增 `chiefDeity`/`deities`（`List<Deity>`），`GameWorld.Core` 建 faith 运行态时复制进 `FaithSystem.chiefDeity/deities`；`Religions.json` 7 个根 religion 与 23 个 faith 节点补主神（基督教各系→雅威、伊斯兰三派→安拉、儒教→昊天上帝、道教→太上老君、祆教正统/马兹达克→阿胡拉·马兹达、祖尔万派→祖尔万、摩尼教→明尊；佛教三系与原始崇拜/民间信仰按非神论/mana 刻意留空，verifier 断言其神祇名单为空）；依据与置信度见 research §19.3。
- **验证**：`verifier/v36/TitleAffixDeityCoreCheck`（Debug/Release，D206 时）`TITLE_AFFIX_DEITY_CORE_CHECK_OK assertions=4339 wiring=138`（D207 同步后 4886＋140）；v33 断言 2376→2347、v34 3875→3846、v35 4109→4083（内容计数 150/89/53/20/37/11/16 改为 148/86/53/20/34/8/13，title 锚点改为负面断言，`lexicon:society.roles.king` 正例改负例）；v36 类型学样本计数 19→28；EditMode `NamingGrammarTests` 17→20 项（+`SuffixSource_AppendsDerivationAndValidatesBase`、`TitleSource_UsesLanguageTitleFormsAsNameElement`、`TitleNaming_ComposesRulerTitleFromLanguageForms`）。

## 5.7 姓名格式原型库与神职/神格语义（D207，D208 已修订——见 §5.8）

- **样本 → 格式**：D205/D206 的 22 组文明 28 个样本只是实例；D207 将其抽象为 14 条 `NameFormatArchetypes.json` 原型（单名式 / 双词干复合式 / 神名祈愿式 / 本名+父名式 / 父名前置式 / 本名+父称+家姓式 / 世系链+籍贯式 / 本名+家姓式 / 姓前式 / 姓前+复合名式 / 姓+行辈字+复合名式 / 三名式 / 本名+绰号式 / 双家姓式），每条槽位规定角色、必填、重复上限、后缀许可、允许的来源种类/词池/亲属参数、复合段数与各段来源、必含/禁含语义概念。`NameFormatArchetypeCatalog.Matches` 逐槽核对；`NameFormatDef.archetypeId` 声明所落原型（Laethis 两个主格式标 `person.given_family`）；`NameGrammar.ValidateFormat` 在目录已加载时追加「未知原型 / 不符原型」错误；`ContentRegistry` 初始化/重置原型目录，并在加载期核对各语言格式、对不一致者 `Debug.LogWarning`（`WarnNameFormatArchetypes`）。v37 中每个类型学样本都必须声明原型并通过一致性核对，并断言「14 条原型每条至少被 1 个样本实例化」；新增西班牙双家姓样本（29 个样本）。负例：顺序倒置、未知原型、无神名语素标成神名祈愿式、双词干加后缀、四槽混合格式无原型可落。
- **神职/神格取代神名**：盘点现有宗教系统（`ReligionDef` / `FaithSystem` / `Deity` / `SaintDef` / `Doctrines.json` 61 选项 7 pillar / `FaithType` 7 值此前从未被内容赋值 / `worldview` 自由文本）。语义目录新增 `society.belief.office`（分类）与 18 个神格概念（不具名、无锚点、不进命名空间；目录 148→167，可命名仍 86，86×10 < 167×6）。`Deity` 改为 `{officeConceptId, importance}`；`ReligionDef` 以 `chiefDeityOffice` 替代 `chiefDeity`、新增 `faithType`；`FaithSystem.chiefDeityOffice` 与 `type = value.faithType` 由 `GameWorld.Core` 复制；`FaithType` 增 `Dualistic`。`Religions.json` 30 个 nodeType 0/1 条目改写为神格名单与 faithType（24 条有主神格、6 条刻意空：佛教 4 + 原始崇拜 + 民间信仰），不再含专名字段（`name/domain/symbol/festivals` 全部退役；仅宗教名/学派描述里的历史人名「祖尔万派」「天极信仰——昊天上帝」作为既有历史文本保留）。
- **验证**：`verifier/v37/NamingArchetypeOfficeCoreCheck`（Debug／Release）`NAMING_ARCHETYPE_OFFICE_CORE_CHECK_OK assertions=5344 wiring=147`；v33 2498＋107、v34 3997＋120、v35 4234＋125、v36 4886＋140（均同步语义计数 167 与神格制宗教断言）；41 个工程（33 历史 + v28/v31–v37）Debug 全过；A2 `files=15 asmdefs=19 guids=1570`（+2 `.cs.meta` +1 原型 JSON `.meta`）；EditMode `NamingGrammarTests` 20→21 项（+`FormatArchetypes_MatchLaethisFormatsAndRejectMismatches`）。

## 5.8 样本修正、格式普适化与神格/神职/主保三分（D208）

- **样本库修正**：`Religions.json` 403 宗教名正名为「道教」（张道陵、天师道）；类型学样本 4 处修正：古埃及由不存在的 Atenmaat 改为真实神名式 **Amenhotep**（Amen + hotep，「阿蒙满足」）；阿拉伯 nisba 改为形容词形式 **al-Hāšimī**；「纳瓦特尔/玛雅」更正为「纳瓦特尔（阿兹特克）」；新增古诺斯母名式样本 **Loki Laufeyjarson**（Laufey + jarson），类型学样本 29→30。
- **格式普适化**：原型 id 改按结构命名（`person.compound_given`、`person.given_lineage_nisba`、`person.family_given` 合并原 `family_compound_given`、`person.family_generation_given`、`person.given_double_family`，新增 `person.given_matronymic`）；槽位来源放宽为通用形状（given 可接复合名、family 可承自父母、patronymic 可接复合名），14 条原型全部由样本实例化且不再绑定单一文明。Laethis 仍标 `person.given_family`。
- **神格 / 神职 / 主保三分**：语义目录 167→293（可命名仍 86；锚点与域计数不变）：
  - `society.belief.nature` 神格（4 类 48 叶：cosmic 9 / astral 13 / earth 9 / life 17）——神之所是/所体现的神圣本原（光明、智慧、太阳、死亡、风暴、火……）。
  - `society.belief.office` 神职（5 类 60 叶：cosmic 10 / warfare 10 / celestial 13 / life 15 / society 12）——神承担的职务职能。战争领域拆为 `warfare.war_itself` 战争之神（战争本体拟人化）、`warfare.war_god` 战神（主宰战事胜负）、`warfare.army_god` 军神（军队军人守护），另有 victory/strategy/valor/terror/slaughter/duel/border；并补 sustainer/destroyer/messenger/scribe/guardian、childbirth/agriculture/livestock/hunting/psychopomp/underworld_judge/marriage/hearth/door、craft/smith/trade/wealth/knowledge/writing/poetry/music/city_guardian/local_land/mountain/road 等。
  - `society.belief.patronage` 主保对象（25 叶：thieves/travelers/merchants/sailors/fishermen/scholars/craftsmen/farmers/soldiers/healers/lovers/children/women_childbirth/dead/prisoners/lost_causes/gamblers/miners/hunters/musicians/poets/messengers/exiles/household/city）——与神职不同，回答「护佑谁」。
  - 旧混用 id `office.wisdom/light/time/fate/storm/sun/sea/war/fertility/death/healing/craft/fire` 全部退役（属性迁至 nature，war 拆细）。
- **数据与接线**：`Deity` 改为 `{officeConceptId, natureConceptId, patronageConceptId, importance}`；`ReligionDef.chiefDeityOffice` 只指神职；`FaithSystem` 随 `deities` 携带三字段；`Religions.json` 30 条 nodeType 0/1 条目全部改写（24 条有主神职、5 条空：佛教 4 + 原始崇拜；民间信仰 601 无单一主神，6 条带主保对象——城隍/妈祖/财神/土地/文昌/灶君各配 office + nature + patronage）；403 正名道教。
- **学术依据**（research §21）：战争神职三分依据希腊 Ares（战神）/ Athena（军略）/ Enyo·Polemos（战争化身）/ Nike / Phobos·Deimos，罗马 Mars / Bellona / Victoria，北欧 Odin / Tyr / Freya，美索不达米亚 Ninurta / Nergal / Inanna，埃及 Sekhmet / Montu / Anhur，阿兹特克 Huitzilopochtli，印度 Kartikeya / Indra，中国关帝 / 玄天上帝 / 蚩尤，日本八幡等；主保对象依据天主教圣人主保（狄斯马斯—盗贼、克里斯托弗—行旅、尼古拉斯—商人/水手/孩童、犹达—绝望者、塞西莉亚—乐师等）与希腊 Hermes（盗贼/行旅/商人/信使）、Hephaestus（工匠）、Athena（城邑/学者）、Ganesha / Saraswati / Lakshmi、妈祖 / 文昌 / 关帝 / 城隍 / 土地等；神职/神格区分参见宗教类型学（Thompson 母题索引神祇分类、罗马 indigitamenta 职能神、道教神谱的职能分工）。
- **验证**：`verifier/v38/SemanticOfficeRefineCoreCheck`（Debug／Release）`SEMANTIC_OFFICE_REFINE_CORE_CHECK_OK assertions=7814 wiring=150`；v33 3612＋107、v34 5111＋120、v35 5348＋125、v36 6336＋140、v37 6902＋147；A2、EditMode、全量回归见 `verifier/runs/v38-runs.log`。

## 5.9 神职/神格进入姓名语法（D209）

- **宗教上下文**：`NameGrammarContext` 增 `religionId`（信仰 id，默认 -1）、`primaryOfficeConceptId`、`primaryNatureConceptId`、`patronageConceptId`；`PersonNaming.ApplyFaithContext` 写入；`CharacterManager.BuildNameContext` 从 `FaithResolver(faithId)` 的 `chiefDeityOffice` 与匹配的 `Deity` 条目解析；`GameWorld` 在创建角色管理器后注入 `_characterManager.FaithResolver = GetFaithSystem`；主要出生/建国/配偶/宫廷命名调用点把 faithId 传入 `GenerateName(cultureId, type, faithId)`。
- **office:/nature: 语素**：`NameGrammar` 新增 `office:<概念>`、`nature:<概念>` 来源，只能放在 `compound:` 段内（单独作槽位来源会被拒）；必须是 `society.belief.office.*` / `society.belief.nature.*` 的叶子、不能是分类节点、不能是 D208 已退役的混合 id、不能是 `society.belief.divine` 之外的普通概念；校验与生成时须与上下文主神神职/神格一致，无上下文或缺语言词形一律拒绝；词形来自语言 `Lexicon.csv`（Laethis 增 6 行：creator=Ael、light=Lux、war_god=Bell、wisdom=Vid、healing=Med、fortune=Fel），这些概念 `IsNameable` 仍为 false，可命名仍 86（29.4%）。
- **原型兼容**：`office`/`nature` 段在原型校验中等价于神性语素：`person.theophoric` 的 `requiredConcepts: society.belief.divine` 由其满足，`person.compound_given` 的 `forbiddenConcepts: society.belief.divine` 同样排斥；`NameFormatArchetypes.json` 的 `compoundSegmentKinds` 纳入 `office`/`nature`；14 条原型总数不变。
- **样本与消费者**：新增 2 个类型学样本（共 32）——`d209_theophoric_office_creator_glory`（AelGlor）、`d209_theophoric_nature_light_great`（LuxMor）；用 `Religions.json` 100（创造主神职 + 光明神格）读取真实组合并生成神名；`PersonNaming.GenerateNamePart` 新增带 `NameGrammarContext` 的重载，旧无上下文重载保持兼容（纯神名式语言会返回空并回退旧池）；`CharacterManager` 通过 `FaithResolver` 接真实信仰，`GameWorld` 注入。
- **学术依据**（research §22）：神名式姓名的结构与语素顺序（LGPN 希腊神名式：神名从不后置，后接 -genes/-dotos/-doros/-philos/-kles/-phanes，另有中性 theos 型；Cambridge《Babylonian Male Names》：DN-iddin 类型可替换诸神，通常取家乡主神，受地方习俗/职业/神阶影响；希伯来 Yeho-/El 语素；埃及 Amenhotep、巴比伦 Nabû-kudurri-uṣur 长句名）。由于系统不存神名（D206/D207），以 office/nature 语义概念充当神性语素，由宗教上下文决定选用哪一个。
- **验证**：`verifier/v39/ReligionNamingCoreCheck`（Debug／Release）`RELIGION_NAMING_CORE_CHECK_OK assertions=7903 wiring=157`；v33 3630＋107、v34 5129＋120、v35 5366＋125、v36 6354＋140、v37 6920＋147、v38 7832＋150（全同步 Laethis 词库 41 行与 CharacterManager 新签名）；15 个验证器工程 Debug 全过；A2 `files=15 asmdefs=19 guids=1570`；EditMode `NamingGrammarTests` +`ReligionContext_GatesOfficeAndNatureTheophoricMorphemes`。

## 5.10 家庭上下文、派生姓名与姓前显示（D210）

- **家庭上下文**：`NameGrammarContext` 原有的 `fatherGiven/motherGiven/fatherFamily/motherFamily/selfFamily/clanName/siblingGivenNames` 由 `PersonNaming.ApplyFamilyContext` 统一写入；`CharacterManager` 新增 `GenerateName(cultureId, type, faithId, fatherId, motherId, selfFamily, fallbackName)` 与 `BuildNameContext(faithId, fatherId, motherId, selfFamily)`，在 `Procreate` 出生时为名与姓都传入真实父母与同辈已用名；旧三参签名保留不动供建国/初始统治者等无亲属调用点使用。新生儿姓氏优先走语言格式（如父称姓），格式失败回退父亲姓；旧 `pool:family` 格式经 `selfFamily` 继续继承父姓，不破坏既有家族延续。`PersonNaming.GenerateNamePart` 在同辈重名/避讳/宗教上下文不满足时按同一确定性 rng 最多尝试 8 次，稳定失败才返回空交回旧词池。
- **派生方式**：`NameSlotDef.derivation` 为字符串枚举（`NameDerivations`：`none` / `suffix` / `root` / `truncate`），空串或 `none` 且 `suffix` 非空时按旧行为当作 `suffix`（向后兼容）。`suffix` 接后缀；`root` 去词尾变格——来源值等于某词位 `alternateForms` 中的屈折形时还原为词库基形，未命中则原样；`truncate` 取该词位 `alternateForms` 中的替代/昵称形（多个按 rng 选，无替代形则生成失败，不在代码里硬切）。`root`/`truncate` 不接受 `compound:` 整体；`suffix` 必须提供非空后缀。生成与校验共用同一套派生逻辑（`ApplyDerivation`/`DeriveCoreOutputs`）。
- **词位替代形**：`LexemeDef.alternateForms` 为 `List<string>`，`ContentDefinitionIndex.PackLexicon` 解析 `Lexicon.csv` 第 4 列（`|` 分隔，多个可空）；旧三列 CSV 与旧三参构造保持有效。Laethis 词库仅补表头 `conceptId,form,wordClass,alternateForms`，41 条正文不变；替代形由各语言按词法自行登记（如 `Александр → Саша`、`Jón → Jóns`），不写死昵称表。
- **姓前式显示**：`PersonNaming.GetDisplayStyle` 按语言主人名格式判断 `family` 槽是否在 `given` 槽前并取格式 `separator`；`CharacterManager.CreateCharacter` 将结果写入 `CharacterData.nameFamilyFirst` 与 `nameDisplaySeparator`；`CharacterData.fullName` 据此拼装 `姓+分隔+名`。`firstName/lastName` 存储字段不改；旧存档缺省（false）仍为「名 姓」。
- **样本**：类型学样本 32→36，新增 `icelandic_genitive_stem`（Jón→Jóns + son→Jónsson）、`russian_family_context_patronymic`（真实父母上下文 → Ivan Antonovich Petrov）、`chinese_surname_first`（姓前式格式与显示风格）、`russian_nickname_truncate`（Александр→Саша）。边界样本覆盖未知派生、suffix 缺后缀、compound 整体派生、无替代形失败、root 还原 Jóns→Jón、root 拒绝未还原形、truncate 拒绝基形、同辈重名重试耗尽。
- **学术依据**（research §23）：冰岛国家登记处/Ísland.is 属格父称；Cornell/Elon.io 俄语父称与正式顺序；Wiktionary/Slavic name suffixes 的 Саша 型非规则昵称；IFLA/Liverpool/UCSD 的汉语姓前式。
- **验证**：`verifier/v40/FamilyDerivationCoreCheck`（Debug／Release）`FAMILY_DERIVATION_CORE_CHECK_OK assertions=8002 wiring=165`；v33–v39 同步保持全过（3630＋107 / 5129＋120 / 5366＋125 / 6354＋140 / 6920＋147 / 7832＋150 / 7903＋157）；16 个验证器工程 Debug 全过；A2 `files=15 asmdefs=19 guids=1570`；EditMode `NamingGrammarTests` 新增 `DerivedNameSlots_SupportRootAndTruncate_FromLexiconAlternateForms`、`FamilyContext_FeedsPatronymic_AndSiblingNamesAreAvoided`、`DisplayStyle_AndFullName_RespectSurnameFirstLanguages`。

## 5.11 非人物命名消费者：AnchorGenerator 与物产命名（D211）

- **AnchorGenerator 去硬编码**：删除 `GenerateName(TileData, SiteMode, SettlementForm)` 与「山/海/原/润/干/丰/寨/营/城/村」字面量；新增注入委托 `NameResolver(TileData, SiteMode, SettlementForm)`，缺失/失败退回中性占位名 `settlement_<anchorId>`；生产聚落不再按中文「村」后缀拼「农场/庄园」。
- **生成期接线**：`GameWorld.Generation.GenerateSettlements` 注入 `GenerateInitialSettlementName`，以 `NameGrammar.Generate(NamingScopes.Settlement, language, ctx, rng, out errors)` 走 settlement 格式；`ctx.placeSuffixSemantic` 按 `fort/city/port/home` 取值；rng 由 `DeterministicRandom.Create(randomSeed, 0, tile.tileIndex*31 + mode*7 + type)` 派生；生成期语言取 `ContentResolvers.Languages.All` 中 `languageId` 最小者。
- **NameGrammar 新来源**：`scope:<命名域>` 按 `SemanticConceptCatalog.GetByScope` 与 `nameWeight` 从语言词库加权抽取域内可名词形；`goods:primary|origin` 从 `NameGrammarContext.goodsConceptId/goodsOrigin` 取值（primary 须为 goods 命名空间可名概念且核对词形）；`place:primary|<后缀键>` 读 `LanguageDef.placeSuffixes`；新增 `NameGrammar.Generate(scope, language, ctx, rng, out errors)` / `FindFormat`；`NameSlotRoles` 增 `item`。
- **物产消费者**：新增 `Simulation.Generation/GoodsNaming`（`GoodsNaming.Generate`、`IsNameableGoodsConcept`、`CreateRng`），物产名 = `goods` 格式词形 + 可选产地/限定词；`DynamicGoodsRegistry.TryCreateAlloy` 增可选 `language/semanticConceptId/originName`，显式提供时走 `GoodsNaming`，旧默认名与旧测试保持兼容。
- **内容与原型**：Laethis `Lexicon.csv` 41→84（补 43 个 goods 概念词形）；`NameFormats.json` 增 `laethis.settlement.generic`（`scope:settlement` + `place:primary`）与 `laethis.goods.generic`（`goods:primary` + 可选 `goods:origin`）；`NameFormatArchetypes.json` 增 `settlement.lexeme_suffix`、`goods.lexeme_origin`（14→16）；`NameFormatArchetypeCatalog` 对 Mod 覆盖同名原型 `Debug.LogWarning`。
- **验证**：`verifier/v41/NonPersonNamingCoreCheck`（Debug／Release）`NON_PERSON_NAMING_CORE_CHECK_OK assertions=8280 wiring=166`；v33–v40 同步全过；16 个工程 Debug 全过；A2 `files=15 asmdefs=19 guids=1571`；EditMode `NamingGrammarTests` 增 `GoodsNaming_AllGoodsConcepts_GenerateValidNames_WithOptionalOrigin`、`SettlementFormat_GeneratesViaSemanticScopeAndPlaceSuffix`。

## 5.12 多语言包、头衔词形补全、Mod 语义合并与旧档姓名迁移（D212）

- **两个真数据语言包**：新增 `Base/Language/Palimar/`（`palimar_lang`，海岛语）与 `Base/Language/Solenne/`（`solenne_lang`，古典语）。两包各含 `Language.json`、`NameFormats.json`、`Lexicon.csv`、男女名/家姓/城名 4 个池（20/20/20/15）、5 个地点后缀，并各自覆盖 84 个概念词位（含全部 53 个 goods 概念）。Palimar 采用开音节 2–3 音节词形，`person.given_family` 名先显示（`{title} {base}`）；Solenne 采用闭音节/词尾屈折感词形，`person.family_given` 姓前显示（`{base} {title}`）。两者均为虚构架空语言内容，不宣称对应现实语系；`languageId` 排在 `laethis_lang` 之后，不改变 D211 默认最小 id 的语言选择。
- **15 个头衔词形**：Laethis / Palimar / Solenne 各补齐 `Titles.json` 的 15 个 `titleId` 对应 `titleForms`（每语言 15 条、唯一、无空白）。Laethis 保留 `Rik`；Palimar 如 `Ariki`、`Alinui`；Solenne 如 `Rex`、`Imperator`。`TitleNaming` 不改代码，继续按 `titlePattern` 拼装，缺词形时回退 `Titles.titleName` 与语言模式。
- **旧存档姓名迁移**：`CharacterSaveData` 增 `nameFamilyFirst`（默认 false）与 `nameDisplaySeparator`（默认 `" "`），`FromCharacter`/`ToCharacter` 捕获和恢复；旧档缺字段按默认「名 姓」显示，`firstName/lastName` 原样保留，不重命名、不按新语言/新语义目录回写。旧中文占位名、旧池名、D211 `settlement_<anchorId>` 占位名均不改写。详见 `NAME_SAVE_MIGRATION.md`。
- **Mod 语义合并**：`SemanticConceptCatalog.Initialize` 先读 Base 再读 Mods，同 `conceptId` 覆盖、新 id 追加；无删除/tombstone；命名空间白名单（真实锚点 + 非空 `nameScopes` + 1..10 权重）不可绕过；Mod 只影响后续生成，不改已存姓名。示例与协议见 `MOD_SEMANTICS_MERGE.md` 和 `examples/mods/Language/SemanticConcepts.json`。
- **验证**：`verifier/v42/MultiLanguageModSaveCoreCheck`（Debug／Release）`MULTI_LANGUAGE_MOD_SAVE_CORE_CHECK_OK assertions=9525 wiring=167`；v33–v41 Debug／Release 全过；A2 `files=15 asmdefs=19 guids=1587`；EditMode `NamingGrammarTests` 增 `MultiLanguagePacks_LoadAndCompleteTitleForms`、`ModSemanticOverlay_MergesByConceptId`；v35–v41 的头衔负例同步改用未知 id `title_missing_form`、Laethis `titleForms.Count` 1→15。

## 6. 边界与后续

已关闭（D203 + D204）：语义概念目录（含锚点与命名空间白名单）、语言词库、姓名格式模板与合法组合校验、与内容加载/SemanticConceptCatalog 的接线、`CharacterManager` 人物名消费、`GameWorld` 种子/日子注入、`PlaceNameGenerator` 的聚落正名（词库地貌词 + `nameWeight` 加权 + 聚落后缀）。

已关闭（D205）：复合语素来源 `compound:`（双词干/神名句子式/祈愿式/行辈字+复合名）、`generation` 槽避讳、`epithet`/`trait`/`religion` 锚点与命名要素扩容、17 组文明 19 样本类型学验证库（其中 title 锚点已于 D206 撤销）。

已关闭（D206）：头衔↔名字双向桥（撤 title 锚点与皇帝/可汗概念、`title:` 来源 + `LanguageDef.titleForms/titlePattern`、`Titles.titleName`、`TitleNaming`、`RealmTitleEvolution` 数据驱动、Laethis 头衔词形）、`NameSlotDef.suffix` 派生后缀（俄语/冰岛/赫梯/希腊/蒙古/泰米尔/词库词样本）、新增东亚文明样本（日本/朝鲜，类型学样本 19→28）、`ReligionDef` 神祇字段 + `FaithSystem` 接线 + `Religions.json` 神祇名单（佛教/原始崇拜刻意留空）。

已关闭（D207）：姓名格式原型库（14 条抽象原型 + `archetypeId` + `NameFormatArchetypeCatalog.Matches` + `ValidateFormat` 核对 + `ContentRegistry` 加载期告警 + Laethis 标注 + 西班牙双家姓样本 29 个）、神职/神格语义（`society.belief.office.*` 18 个非具名神格；`Deity{officeConceptId,importance}`、`ReligionDef.chiefDeityOffice/faithType`、`FaithSystem.chiefDeityOffice/type`、`FaithType.Dualistic`；`Religions.json` 30 条神格名单、去神名）。

已关闭（D208）：样本库修正（道教正名、古埃及/阿拉伯/纳瓦特尔样本纠错、古诺斯母名式样本）、格式原型普适化（按结构改名、来源放宽、14 条全命中）、神格/神职/主保对象三分与神职细化（神格 48 叶、神职 60 叶、主保 25 叶；战争之神/战神/军神分立）、`Deity` 三字段与 `Religions.json` 30 条改写、v38 验证器与 v33–v37 同步。

已关闭（D209）：宗教上下文（`NameGrammarContext` 四字段、`PersonNaming.ApplyFaithContext`、`CharacterManager.FaithResolver/BuildNameContext`、`GameWorld` 注入）、`office:`/`nature:` 神名语素（仅 compound、叶子、须匹配主神神职/神格、语言词库提供词形、不进命名空间）、原型兼容（office/nature 等价神性语素）、Laethis 6 个神职/神格词形、样本 30→32、`PersonNaming` 带上下文重载、v39 验证器与 v33–v38 同步。

已关闭（D210）：家庭上下文（`PersonNaming.ApplyFamilyContext`、`CharacterManager` 出生取名新重载 + 同辈/父母数据、新生儿姓氏走格式并可回退父姓）、派生方式 `none/suffix/root/truncate`（`NameSlotDef.derivation` + `NameDerivations` + `NameGrammar` 生成/校验共用）、`LexemeDef.alternateForms` 与 `Lexicon.csv` 第 4 列后向兼容解析、`PersonNaming.GetDisplayStyle` 与 `CharacterData.fullName` 姓前式显示、类型学样本 32→36、v40 验证器与 v33–v39 同步。

已关闭（D211）：`AnchorGenerator` 去硬编码并注入 `NameResolver` 接 `NameGrammar.Generate(scope)`；`NameGrammar` 增 `scope:`/`goods:`/`place:` 来源、`Generate(scope,...)` 与 `item` 角色；新增 `GoodsNaming`、`goods`/`settlement` 格式与两条原型（14→16）；Laethis 词库补 43 个 goods 词形（41→84）、格式 2→4；`DynamicGoodsRegistry` 可选接入；原型目录 Mod 覆盖告警；v41 与 v33–v40 同步全过。

已关闭（D212）：`Palimar`/`Solenne` 两个真数据语言包（各 84 词位、4 格式、15 城名/20 男名/20 女名/20 家姓、5 地点后缀）；三语言 15 个头衔 `titleForms` 与模式；`CharacterSaveData` 姓名显示字段持久化与 `NAME_SAVE_MIGRATION.md`；`MOD_SEMANTICS_MERGE.md` 与合并示例；v42、v35–v41 同步与 EditMode 2 测试。

**不做 / 留给后续**（须另开切片，按宪章原则 5 不预造无消费者的抽象）：

1. ~~`AnchorGenerator.GenerateName` 切到同一套语义命名~~（D211 已完成）；生成期按文化归属命名仍待后续（当前取语言 id 最小者）。
2. ~~物产命名（`goods` 域）~~（D211 已提供 `GoodsNaming` 与 `DynamicGoodsRegistry` 可选路径、53 个概念全部可生成）；库存界面/市场专名展示与产地词来源仍待后续。
3. 音系/词形派生已补**后置后缀**（D206 `suffix`）与 **D210 的替代形/去词尾变格**（`alternateForms` + `truncate`/`root`：Александр→Саша、Jón→Jóns→Jónsson、Jóns→Jón）；**仍缺**：无词位替代形时的规则型截短、俄语 -ович 前的辅音交替、性别化姓氏词尾（Petrov/Petrova 类）自动派生。
   3b. 神格/神职/主保语义与姓名接线已完成（D207–D209：神格 48 叶、神职 60 叶、主保 25 叶；`Deity{officeConceptId,natureConceptId,patronageConceptId,importance}`；`office:`/`nature:` 神名语素进入姓名语法并受宗教上下文约束）；**仍缺**：完整神祇群/节日/圣徒列表、`patronage` 在姓名/称谓中的消费者、`SaintDef` 主保字段。
4. 人物名的家庭上下文：D210 已由 `Procreate` 把父/母名姓与同辈已用名写入上下文，父称/母称/继承家姓/父称姓可消费；**仍缺**：命名避讳字的真实内容来源（`LanguageDef`/文化暂无避讳表，`tabooCharacters` 只能由调用方显式提供）。
5. `CharacterData.fullName` 已支持按语言主格式姓前显示（D210，`nameFamilyFirst`/`nameDisplaySeparator`，不改存储字段）；`goods` 物产命名已由 `GoodsNaming` 与 `DynamicGoodsRegistry` 可选路径提供（D211）；**仍缺**：王朝/政体/氏族命名、库存/市场专名展示与产地词真实来源。
6. ~~其他语言、15 个头衔词形、Mod 语义合并样例、旧存档名字迁移策略~~（D212 已完成）：`Palimar`/`Solenne` 两语言包、三语言 15 头衔词形、`MOD_SEMANTICS_MERGE.md`、`NAME_SAVE_MIGRATION.md`。**仍缺**：语言包绑定文化（目前文化仍只有 Laethis）；Mod 删除/tombstone 语法；两新语言的真实文化/历史地方词扩充。
7. 真实 Unity COMPILE_OK、EditMode/PlayMode、整世界存档、WebGL 验收与独立复核。
