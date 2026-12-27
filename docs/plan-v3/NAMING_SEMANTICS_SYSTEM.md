# 语言—命名—语义系统（D203 + D204 + D205）

> 挂靠：`SYSTEM_MASTER_PLAN.md` §9.4 P3.6（内容/本地化/尾巴）＋ S11 文化；证据见 `docs/plan-v3/research/NAMING_SEMANTICS_FACTS.md`；决策见 `DECISIONS.md` D203、D204、D205。
> 状态：**核心验证器通过（verifier v33、v34、v35），尚未经过真实 Unity COMPILE_OK／EditMode／PlayMode**。本文件只写已落地的切片实际存在的东西。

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
| 姓名语法 | — | `NameGrammar`（`Simulation.Generation`，纯函数） | `StructureMatches`/`Compose`/`ValidateFormat`/`ValidateSource`/`ValidatePersonName`/`Generate`/`GenerateParts`（D204）；`compound:` 复合语素来源（D205） |

依存方向：`Content.Modding`（概念/词位/格式定义 + 目录）← `Simulation.Generation`（`NameGrammar`）← 内容；`NameGrammar` 不依赖 Unity 状态，`Random` 同 seed 同结果（同 D203 验证器与 EditMode 测试）。

## 2. 语义概念目录与命名空间白名单

`SemanticConceptDef` 字段：

| 字段 | 含义 |
|---|---|
| `conceptId` | 点分概念 id，如 `economy.metal.gold`、`nature.landform.valley`、`economy.labor.slave` |
| `parentId` | 上位概念（空 = 顶层语义场） |
| `semanticField` | 顶层语义场：`nature` / `kin` / `society` / `economy` / `polity` / `quality` / `action` |
| `gloss` | 中文释义（仅供编辑与校验阅读） |
| `anchorKind` / `anchorId` | **模拟锚点**（必须对得上真实内容实体）：`goods` → `Goods.json` 的 `goodsId`；`terrain` → `PlaceNameGenerator` 的 10 个地貌语义键；`epithet` → `Epithets.json` 的 `id`；`title` → `Titles.json` 的 `titleId`；`trait` → `Traits.json` 的 `traitId`；`religion` → `Religions.json` 的 `religionId`；空 = 纯概念 |
| `nameScopes` | 可进入的命名域（白名单 `NamingScopes`：`person` / `dynasty` / `settlement` / `polity` / `goods`）；空 = 不具名 |
| `nameWeight` | 1..10 命名权重；0 = 不具名（D204 起被 `PlaceNameGenerator.PickTerrainSemantic` 作聚落地貌词干抽词权重消费） |

**硬规则**（v33 全量断言）：

1. 每个概念有 `semanticField` 与 `gloss`；`parentId` 必须可解析；层级无环；顶层根恰好是 7 个语义场。
2. **进入命名空间 ⇔ 有模拟锚点 + 声明 `nameScopes` + 权重 1..10**；不具名概念权重必须为 0。
3. 锚点必须对得上真实游戏内容：`goods` 锚点必须是 `Goods.json` 现存 `goodsId`；`terrain` 锚点必须是 `PlaceNameGenerator` 现存地貌键；`epithet`/`title`/`trait`/`religion` 锚点必须分别是 `Epithets.json`（`id`）、`Titles.json`（`titleId`）、`Traits.json`（`traitId`）、`Religions.json`（`religionId`）的现存 id（D205 起，verifier v33/v34/v35 全量断言）。
4. **命名空间不过于繁荣**：150 个概念里 89 个进入命名空间（< 60%，89×10 < 150×6），五个域分别：`goods` 53、`settlement` 20、`person` 37、`polity` 11、`dynasty` 16（一个概念可属多域，故域计数之和 > 89）。锚点分布：`goods` 62、`terrain` 10、`epithet` 21、`title` 3、`trait` 1、`religion` 1。
5. 反面清单（有锚点但**刻意不具名**）：`economy.labor.slave`（奴隶是贸易品）、`economy.material.fertilizer`（化学肥料）、7 个矿石（`economy.ore.*`）。仍是纯概念（无锚点、不具名）的有：`kin.term.*`、`society.roles.priest/smith/farmer/freeman`、`society.people`、`society.belief`（分类节点）、`polity.*`、`quality.fate/new/old/high`、`action.cross/dwell` 等——语义系统有词汇，但没有命名空间。

当前 62 条物产**全部**各有 1 个 `goods` 锚点概念（53 条可具名 + 9 条只作锚点不具名）；10 个地貌键全部有 `terrain` 锚点概念且全部可具名（聚落/政体命名）。D205 的 18 个新概念与 8 个既有概念经 `epithet`/`title`/`trait`/`religion` 锚点进入命名空间（对照表见 research 文档 §18）：品质 12 个（courage/mercy/patience/fortune/love/peace/holiness/beauty/protection/wisdom/poetry/piety）、既有 quality.justice/great/glory/freedom、图腾兽 2 个（wolf/lion）、称号 2 个（emperor/khagan）+ 既有 king、神名要素 `society.belief.divine`（religion:100）、祈使动词 `action.give`（trait generous_2）、既有 action.guard/fight/build。

## 3. 语言词库

`Lexicon.csv`（`conceptId,form,wordClass`）把概念绑到该语言的词形。Laethis 现有 35 条：10 地貌（`nature.landform.valley→Vael`、`mountain→Karn`…）、4 水系、3 家畜、3 金属（`economy.metal.gold→Aur`、`iron→Irc`、`silver→Silv`）、2 纺织/食物/材料、5 质量词、2 社会角色、4 亲属词。

- 每个词位必须绑定已存在的概念；同一概念在同一语言只有 1 个词位（v33 断言）。
- 词库**可以**收录非具名概念（`kin.term.father→Faed` 等普通词汇）；但**只有进入命名空间的概念词形才允许被姓名格式当作取词来源**（见 §4）。D203 时 `quality.great(Mor)`、`quality.glory(Glor)`、`quality.freedom(Frith)`、`society.roles.king(Rik)` 在 Laethis 词库里只是普通词（不具名），D205 给它们挂上 epithet/title 锚点后，它们直接成为可作语素的真内容——Laethis 词库本身未增删（仍 35 条）。

## 4. 姓名格式与合法组合

`NameFormatDef`：`formatId`、`languageId`、`scope`（命名域）、`gender`（`any/male/female`）、`primary`、`separator`、`slots[]`。
`NameSlotDef`：`role`、`source`、`required`、`separator`、`gender`、`maxCount`（1..8）。

**角色词表** `NameSlotRoles`：`given` / `family` / `patronymic` / `matronymic` / `generation` / `clan` / `nisba` / `epithet` / `dynasty`。

**取词来源** `source`：

| source | 含义 |
|---|---|
| `pool:given` | 语言词池：按上下文性别取 `maleNames`/`femaleNames` |
| `pool:family` / `pool:city` | 语言 `familyNames` / `cityNames` |
| `lexicon:<conceptId>` | 语义概念 → 该语言词形；**概念必须在命名空间内**（有锚点 + `nameScopes`），否则拒绝 |
| `kin:father.given` / `kin:mother.given` / `kin:father.family` / `kin:mother.family` / `kin:self.family` / `kin:parent.clan` | 亲属继承：取值必须**等于**上下文里的真实亲属值 |
| `compound:<src1>+<src2>[+<src3>[+<src4>]]`（D205） | 复合语素串：2–4 段、不可嵌套，各段按自己的来源取词后**直接相接**（无分隔符）；`ValidateSource` 逐段校验；取值校验用递归切分确认「值 = 各段合法取值按序相接」，顺序颠倒 / 半段 / 带尾巴一律拒绝（`SplitCompound`/`CompoundMatches`） |

**校验规则**（`ValidateFormat` 与 `ValidatePersonName`）：

- 格式：`formatId` 非空、`scope` 与 `gender` 在白名单、`slots` 非空、每槽 `role`/`gender`/`maxCount` 合法、`source` 可用、至少 1 个必填槽；`person` 域的格式**恰好 1 个 `given` 槽**（其他域不限）。
- 结构：`roles` 序列必须与槽位模板吻合（允许可选槽缺席、`maxCount>1` 的有界重复，如 nasab 父名链）；**顺序是语法的一部分**（`family, given` ≠ `given, family`）。
- 值：必填非空；`slot.gender` 与 `isMale` 一致；`pool:` 值必须真实在对应词池；`lexicon:` 值必须等于该概念词形；`kin:` 值必须等于真实亲属值。
- 人名附加约束：`given`（以及 D205 起的 `generation` 槽——行辈字同属个人名）不得含 `tabooCharacters` 中任一字（避讳）；`given` 不得在 `siblingGivenNames` 中（同辈重名，只约束 given）；`given != family`。
- `Generate(format, ctx, rng, out errors)`：按 `source` 取词 → 组值 → 用同一套校验复核 → 返回 `Compose` 结果。
- `GenerateParts(format, ctx, rng)`（D204）：同一流程返回分槽结果 `NameGrammarResult`（按槽位顺序的 `roles`/`values`、`errors`、`display`，`GetValue(role)` 取该角色第一个非空值）；`Generate` 只是它的字符串投影。消费者用 `GetValue("given")`/`GetValue("family")` 取人物名的名与姓。

**Laethis 现行格式**（`NameFormats.json`，2 个）：`laethis.person.male` / `laethis.person.female`，槽位 `given (pool:given)` + `family (pool:family, sep " ")`，`given` 分隔符为空、`family` 前加空格 →「Vaelic Velsor」。D205 未改 Laethis 内容（v34 的 person 断言依赖主格式仍取词池名）；但真实词库已可直接写 `compound:lexicon:quality.glory+lexicon:society.roles.king` →「GlorRik」（v35 实测），等后续切片给 Laethis 补复合人名格式即可上线。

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
| 凯尔特 · 战+王 | `given(compound:action.fight+society.roles.king)` | Cingetorix |
| 斯拉夫 · 神+赐 | `given(compound:divine+action.give)` | Bogdan |
| 伊朗 · 神+护佑 | `given(compound:divine+quality.protection)` | Bagabuxša |
| 古罗马 · tria nomina | `given(pool)` + `family(pool)` + `epithet(lexicon:quality.fortune, 可选)` | Marcus Valerius Felix |
| 阿拉伯 · nasab + nisba | `given(pool)` + `patronymic(kin:father.given, sep " ibn ")` + `nisba(pool:city, sep " al-")` | Muhammad ibn Abdullah al-Hāšim |
| 汉语 · 姓+行辈字+复合名 | `family(pool)` + `generation(lexicon:quality.patience)` + `given(compound:wisdom+courage)`，`sep ""` | 王仁智勇（避讳命中行辈字即拒） |
| 蒙古 · 父名属格 | `patronymic(kin:father.given, sep "")` + `given(pool, sep "iin ")` | Tsakhiagiin Elbegdorj |
| 埃塞俄比亚 · 本名+父名 | `given(pool)` + `patronymic(kin:father.given)` | Täsfaye Mariam |
| 泰米尔 · 父名首字母前置 | `patronymic(kin:father.given, sep "")` + `given(pool, sep ". ")` | K. Duraisamy |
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

## 6. 边界与后续

已关闭（D203 + D204）：语义概念目录（含锚点与命名空间白名单）、语言词库、姓名格式模板与合法组合校验、与内容加载/SemanticConceptCatalog 的接线、`CharacterManager` 人物名消费、`GameWorld` 种子/日子注入、`PlaceNameGenerator` 的聚落正名（词库地貌词 + `nameWeight` 加权 + 聚落后缀）。

已关闭（D205）：复合语素来源 `compound:`（双词干/神名句子式/祈愿式/行辈字+复合名）、`generation` 槽避讳、`epithet`/`title`/`trait`/`religion` 锚点与 89 个可命名概念、17 组文明 19 样本类型学验证库。

**不做 / 留给后续**（须另开切片，按宪章原则 5 不预造无消费者的抽象）：

1. `AnchorGenerator.GenerateName` 切到同一套语义命名（先确认 v2/v3/v4 旧测试对硬编码名的期望）。
2. 物产命名（`goods` 域）：命名空间已放行 53 个物产概念，但没有"给库存货品起专名/产地名"的消费者。
3. 音系/词形派生（如俄语 -ович/-овна 性别词尾、蒙古属格 -ын、冰岛 -sson/-dóttir、希腊 -ides、泰米尔首字母缩写、性别化姓氏词尾、Kosename 缩短如 Алекс-андр→Саша、Æþelræd→Æþel）：当前 `kin:` 槽只能**精确等于**父名/姓，没有 affix/echo/suffix 语法（蒙古 `-iin` 与泰米尔首字母目前在样本里借用后一槽位的 `separator` 承载，是权宜，不是机制）。
   3b. **内容缺损**：`Religions.json` 45 条无神祇名单（`FaithSystem` 运行时的 `deities`/`chiefDeity` 字段无内容），故神名要素目前只锚到 `religionId`（`society.belief.divine`），落不到具体神名；需先补宗教神祇内容（含来历考证）再接神名。
4. 人物名的家庭上下文：`AutoProcreate` 现在子代直接继承 `character.lastName`；`PersonNaming` 未给 `NameGrammarContext` 填父名/母名/避讳/同辈名，父称/母称类格式会因缺亲属值回退旧词池——要启用须先把亲属上下文接进来。
5. `CharacterData.fullName` 的姓前格式表达（汉语/日语/韩语类）；王朝/政体/氏族命名。
6. 其他语言（目前只有 Laethis 有 `Lexicon.csv`/`NameFormats.json`/`placeSuffixes`）；Mod 对 `SemanticConcepts.json` 的覆盖合并样例；旧存档名字迁移策略（旧中文占位名与旧词池名原样保留，不重命名）。
7. 真实 Unity COMPILE_OK、EditMode/PlayMode、整世界存档、WebGL 验收与独立复核。
