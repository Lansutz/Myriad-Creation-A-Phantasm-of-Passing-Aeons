# v35 姓名类型学：复合语素来源、真实内容锚点与古今文明样本 验收

## 范围

在 D204 已验收（v34：人物名/聚落名消费者接线）之上，补齐「复合语素无法表达」这个命名系统的自身缺口，并扩大语义要素的多样性：

- `MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/NameGrammar.cs`：`source` 新增 `compound:<src1>+<src2>[+<src3>[+<src4>]]`——`SplitCompound`（2–4 段、不可嵌套、空段/单段/超长段报错）、`ValidateSource` 递归校验各段、`PickValue` 逐段取词直接相接（任一段为空整体失败）、`ValidateSlotValue` 用 `CompoundMatches` 递归切分复核「值 = 各段合法取值按序相接」；避讳校验由 `given` 扩到 `generation` 槽（同行辈字属个人名），同辈重名仍只约束 `given`。
- `Content.Modding/NameSlotDef.cs`、`SemanticConceptDef.cs`：文档补 `compound:` 语法与 `epithet`/`title`/`trait`/`religion` 四种锚点含义（不改字段结构）。
- `StreamingAssets/Base/Language/SemanticConcepts.json`：131→150 概念；8 个既有概念挂锚并入命名空间（`quality.justice/great/glory/freedom`、`society.roles.king`、`action.guard/fight/build`）；新增 18 个概念（`quality.courage/mercy/patience/fortune/love/peace/holiness/beauty/protection/wisdom/poetry/piety`、`nature.animal.wolf/lion`、`society.roles.emperor/khagan`、`society.belief`（分类节点，不具名）+`society.belief.divine`、`action.give`）。可命名 63→89，person 域 11→37。Laethis 词库/格式不改。
- `verifier/v33/Program.cs`、`verifier/v34/Program.cs`：同步内容计数与锚点白名单断言（131/63/53/20/11/7/3 → 150/89/53/20/37/11/16；新增 `epithetIds/titleIds/traitIds/religionIds` 四张表的存在性校验与 21/3/1/1 锚点计数；原「outside naming space」负例改 `quality.fate` 并补两个正例）。不放宽任何行为断言。
- `verifier/v35/`：沿用 v34 全部检查，追加 `NamingTypologyChecks`——Laethis 真实词库的 compound（`Glor`+`Rik`→`GlorRik`，错误顺序/半段/尾巴被拒）＋ 17 组文明 19 个样本的格式/角色序列/校验/组合/生成/篡改拒绝实跑 ＋ 接线文本断言。
- `MyriadCreation/Assets/Tests/EditMode/NamingGrammarTests.cs`：追加 `CompoundSource_JoinsSegmentsAndValidatesDecomposition`、`TypologySamples_CoverAncientAndModernNameStructures`（共 17 项）。
- 文档：`docs/plan-v3/research/NAMING_SEMANTICS_FACTS.md` §17（类型学：复合/神名句与祈愿式/多成分与父名/历法名，带 URL 与置信度）与 §18（锚点对照表 + 宗教无神祇名单的已知缺损）、`NAMING_SEMANTICS_SYSTEM.md`、`SYSTEM_MASTER_PLAN.md` P3.6、`DECISIONS.md` D205、`PROJECT.md`、`docs/README.md`、`verifier/README.md`。

不新增平行系统、不新增存档字段、不改 Laethis 内容与主格式；`CharacterManager`/`PlaceNameGenerator` 代码不改（compound 是语法层能力，待后续切片给 Laethis 配复合人名格式再切消费者）。

## 必须满足

1. `compound` 语法：2 段/3 段/4 段可用；1 段、空段、5 段、嵌套 `compound:compound:`、任一段不在命名空间或词库缺词 → `ValidateSource` 返回 false。
2. 生成：`compound:lexicon:quality.glor+…king` 在 Laethis 上生成 `GlorRik`；给定名 `GlorRik` 通过校验，`RikGlor`（顺序颠倒）、`Glor`（半段）、`GlorRikX`（尾巴）被拒。
3. 行辈字：`generation` 槽命中 `tabooCharacters` 时 `ValidatePersonName` 报错（汉语样本「王仁智勇」配避讳「仁」被拒）；同辈重名只看 `given`。
4. 语义目录：150 概念 / 89 可命名 / 比例 < 60%；锚点 `goods`62、`terrain`10、`epithet`21、`title`3、`trait`1、`religion`1 全部对得上真实文件 id；`epithet/title/trait/religion` 四种锚点概念必须有 `nameScopes` 与 `nameWeight` 1..10；`quality.fate` 仍不具名；`society.belief` 分类节点不具名、`society.belief.divine` 具名；`economy.labor.slave`、`economy.material.fertilizer`、`economy.ore.*` 仍不具名。
5. 类型学样本（17 组 / 19 个）：阿卡德 2 段 `Nabiddin`、3 段 `Nabšumuiddin`；埃及 `Atenmaat`；希腊男 `Theodoros`/女 `Theophilē`（互串格式即拒）；希伯来 `Yehonatan ben David`（父名必须等于真实父名）；日耳曼 `Æþelræd`；凯尔特 `Cingetorix`；斯拉夫 `Bogdan`；伊朗 `Bagabuxša`；罗马 `Marcus Valerius Felix`（省略 epithet 仍合法、词库外的 cognomen 被拒）；阿拉伯 `Muhammad ibn Abdullah al-Hāšim`；汉语 `王仁智勇`；蒙古 `Tsakhiagiin Elbegdorj`；埃塞俄比亚 `Täsfaye Mariam`；泰米尔 `K. Duraisamy`；纳瓦特尔单名 `Cuetlachtli`；阿坎单名 `Kwame`；诺斯 `Thorstein rauði`。每例都满足：`ValidateFormat` 空错、`StructureMatches`、`Compose==期望`、`ValidatePersonName` 空错、`GenerateParts`/`Generate` 同 seed 复现同名、篡改末槽被拒。
6. 接线文本断言：NameGrammar 含 `MaxCompoundParts/SplitCompound/CompoundMatches/"compound"`；NameSlotDef 含 `compound:&lt;src1&gt;+&lt;src2&gt;`；SemanticConceptDef 含四种锚点名；SemanticConcepts.json 含 `"anchorKind": "epithet"/"title"/"religion"/"trait"`；EditMode 测试含两项新测试名。
7. v35 直接编译真实 `NameGrammar.cs` 等源码，Debug/Release 实跑 `NAMING_TYPOLOGY_CORE_CHECK_OK assertions=4109 wiring=125`；v33（2376+107）、v34（3875+120）、v28/v31/v32、33 项历史核心工程与 A2（1565 GUID）全部实跑通过，轨迹写入 `verifier/runs/v35-runs.log`。

## 保留边界

- 不做 affix/派生后缀机制：蒙古属格 `-iin` 与泰米尔首字母在样本里借用后一槽位的 `separator` 承载，是权宜；冰岛 `-sson/-dóttir`、希腊 `-ides`、俄语 `-ович/-овна`、Kosename 缩短（Саша、Æþel）仍不可表达。
- `Religions.json` 45 条仍无神祇名单（`FaithSystem` 的 `deities`/`chiefDeity` 只是运行时字段），神名要素只能锚到 religionId，不能落到具体神名。
- 人物名与聚落名消费者未改走 compound 格式；Laethis 的 `NameFormats.json`/`Lexicon.csv` 未改；`AnchorGenerator` 仍硬编码；`EpithetCatalog` 仍零引用；`goods` 域仍无命名消费者；`CharacterData.fullName` 仍 `firstName + " " + lastName`。
- 其他语言（除 Laethis）仍无词库/格式；Mod 覆盖样例未做。
- 无独立复核、无真实 Unity COMPILE_OK／EditMode／PlayMode、无整世界存档往返、无自然局长跑、无 WebGL/浏览器/发布验收（v30 已确认当前环境无 Unity）。D202、D203、D204 仍为未验收状态。
