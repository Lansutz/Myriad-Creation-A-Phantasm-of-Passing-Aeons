# v33 语义概念目录、语言词库与姓名合法组合语法验收

## 范围

在 D201／D202 未验收切片之上，新增语言—命名—语义三层：`Base/Language/SemanticConcepts.json`（跨语言语义概念目录 + 模拟锚点 + 命名空间白名单）与 `SemanticConceptCatalog`；`Language/<语言>/Lexicon.csv` 与 `NameFormats.json` 载入 `LanguageDef.lexicon`／`nameFormats`（`ContentDefinitionIndex`）；`NameGrammar` 的结构匹配、拼装、格式/来源校验、合法组合校验与生成。不新增平行命名系统，不改变 `CharacterManager`／`AnchorGenerator`／`PlaceNameGenerator` 的既有输出，不新增存档字段。

## 必须满足

1. `SemanticConcepts.json` 加载入 `SemanticConceptCatalog`：每个概念有 `semanticField`、`gloss`、可解析 `parentId`，层级无环，顶层根恰好 7 个语义场（nature/kin/society/economy/polity/quality/action）。
2. 命名空间白名单：进入命名空间 ⇔ 有模拟锚点（`anchorKind`+`anchorId`）且声明 `nameScopes`（仅 `person/dynasty/settlement/polity/goods`）且 `nameWeight` 1..10；不具名者权重为 0。总量克制：131 概念中 63 个具名（goods 53／settlement 20／person 11／polity 7／dynasty 3）。奴隶、化学肥料、7 种矿石与纯概念（动作/质量/亲属称谓/社会角色）不具名。
3. 锚点对真实内容：62 条物产全部有 `goods` 锚点（`Goods.json` `goodsId`）；10 个地貌键全部有 `terrain` 锚点（`PlaceNameGenerator` 现存键）。
4. `LanguageDef.lexicon` 来自 `Lexicon.csv`：每个词位绑定已存在概念、有非空词形、每概念每语言唯一；Laethis 35 条，含 valley→Vael 与 gold→Aur。
5. `LanguageDef.nameFormats` 来自 `NameFormats.json`：`ValidateFormat` 通过（scope/gender 合法、slots 非空、source 可用、至少 1 必填槽、person 域恰好 1 个 given 槽）；Laethis 两个主格式为 given+family。
6. `NameGrammar` 合法组合：槽位顺序与模板一致（可选槽可缺席、`maxCount` 有界重复）、必填非空、槽位性别与上下文一致、`pool:` 值在对应词池、`lexicon:` 值等于命名空间内概念的词形、`kin:` 值等于真实亲属值、given 不含避讳字、不与同辈重名、given≠family。
7. 词库来源只能在命名空间内：`lexicon:economy.metal.gold` 可用；`lexicon:quality.great`、`lexicon:economy.labor.slave`、未知概念、未知来源前缀、未知 kin 来源均被拒绝。
8. `Generate` 按 `source` 取词并经同一校验复核；同 seed 同结果；生成名必用对应性别词池与继承姓氏。
9. 各文明格式可以用同一套槽位角色+来源表达（合成验证：罗马 tria nomina 可选别号来自锚定词库概念、阿拉伯 nasab 链 maxCount=2、俄语父称、西班牙双亲双姓、汉语姓前+避讳+同辈重名、王朝 clan 继承）；畸形格式（缺 given、未知域+未知 source、maxCount 越界）被拒。
10. `ContentRegistry` 初始化与重置同步 `SemanticConceptCatalog.Initialize/Reset`；`ContentDefinitionIndex` 加载词库与格式；`LanguageDef` 新字段为带默认值的增量字段；Unity EditMode 测试源码覆盖目录、词库/格式、合法组合、各文明风格、命名空间守卫与畸形格式（11 项）。
11. verifier v33 直接编译真实产品源码并继承 v32 的 749＋99，Debug／Release 与 33 项历史工程＋v28/v31/v32＋A2 全部实跑留痕于 `verifier/runs/v33-runs.log`。

## 保留边界

本切片不把 `CharacterManager`／`AnchorGenerator` 切到 `NameGrammar`，不做物产专门名、音系/词形派生（-ович/-овна、属格、首字母缩写）、`nameWeight` 加权抽词、其他语言词库/格式、Mod 合并样例或 UI。独立 reviewer、真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器与发布验收仍需分别实际完成；v30 已确认当前环境没有可用 Unity 引擎。D202 仍为 WIP 未验收。