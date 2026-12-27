# v42 多语言包、头衔词形、Mod 语义合并与旧档姓名迁移（D212）验收

## 范围

按 `SEMANTICS_ROADMAP.md` D212，补齐 Laethis 之外的语言包、15 个头衔词形、Mod 语义合并样例与旧存档姓名迁移策略：

- **Palimar（`palimar_lang`，海岛语）**：`Base/Language/Palimar/` 含 `Language.json`（5 地点后缀 `tomo/hava/puka/mara/vaka`、15 头衔词形、`titlePattern="{title} {base}"`）、`NameFormats.json`（`palimar.person.male/female` 走 `person.given_family`、settlement、goods）、`Lexicon.csv` 84 词位、男/女名 20+20、家姓 20、城名 15。
- **Solenne（`solenne_lang`，古典语）**：`Base/Language/Solenne/` 含 `Language.json`（`polis/portus/castrum/marca/villa`、15 头衔词形、`titlePattern="{base} {title}"`）、`NameFormats.json`（`solenne.person.male/female` 走 `person.family_given` 姓前显示、settlement、goods）、`Lexicon.csv` 84 词位、20+20+20+15 名称池。
- **Laethis 头衔补全**：`Language.json.titleForms` 由 1 条扩到 15 条（保留 `title_king=Rik`），覆盖 `Titles.json` 全部 15 个 `titleId`；不新增 `title` 语义锚点或皇帝/可汗概念。
- **旧档姓名迁移**：`CharacterSaveData` 增 `nameFamilyFirst`（默认 `false`）与 `nameDisplaySeparator`（默认 `" "`），`FromCharacter` 捕获、`ToCharacter` 恢复；`firstName/lastName` 原样保留、不重命名；`docs/plan-v3/NAME_SAVE_MIGRATION.md` 记录规则与旧名处理表。
- **Mod 语义合并**：`docs/plan-v3/examples/mods/Language/SemanticConcepts.json`（覆盖 `quality.great`、追加无锚点 `quality.serenity`）与 `docs/plan-v3/MOD_SEMANTICS_MERGE.md`（Base→Mods 顺序、按 `conceptId` 覆盖/追加、命名空间白名单、无删除语法、不改已存姓名）。
- **历史同步**：v35–v41 将「Laethis 无 `title_duke` 词形」负例改用 `title_missing_form`，`titleForms.Count == 1` 改为 `== 15`；v33 不需要改动，Laethis 词库仍 84 行不变。

## 必须满足

1. 三个语言包均可加载，每个 84 个唯一概念词位、4 个格式全部通过 `ValidateFormat` 与 `NameFormatArchetypeCatalog.Matches`。
2. 每个语言 15 个头衔词形与 `Titles.json` 的 15 个 id 一一对应、词形非空唯一且无空白；`TitleNaming.FindTitleWord` 读取一致；`ComposeRulerTitle` 输出 `Rik X` / `Ariki X` / `X Imperator`；未知头衔回退 canonical 词并按语言模式拼装。
3. 每个语言 53 个 goods 概念全部可生成合法名字；`home` 后缀聚落名以对应后缀结尾；`PersonNaming.HasPersonFormat` 为真且能生成男/女名；Palimar/Laethis 为名先显示，Solenne 为姓前显示，分隔符为单空格。
4. 临时目录 Base+Mods 实跑 `SemanticConceptCatalog.Initialize`：概念 293→294、`quality.great` 取 Mod 释义、`quality.serenity` 存在且不可具名/无命名域、可命名概念仍 86。
5. `CharacterSaveData` 源码含显示字段定义、捕获与带默认值的恢复；`CharacterData.fullName` 仅按 `nameFamilyFirst` 切显示不改存储；迁移与 Mod 合并文档存在且含关键约束；EditMode 测试含 `MultiLanguagePacks_LoadAndCompleteTitleForms`、`ModSemanticOverlay_MergesByConceptId`。
6. v42 Debug/Release `MULTI_LANGUAGE_MOD_SAVE_CORE_CHECK_OK assertions=9525 wiring=167`；v33–v41 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1587`；轨迹入 `verifier/runs/v42-runs.log`。

## 保留边界

- 两个新语言包尚未绑定到文化（现有文化仍只有 Laethis）；它们已由内容加载器按目录发现，可被未来文化/内容引用。
- Mod 语义合并只有覆盖与追加，无删除/tombstone 语法。
- 两新语言为虚构语言内容，未宣称对应现实语系。
- 未做 D213：真实 Unity COMPILE_OK / EditMode / PlayMode、整世界存档往返、WebGL 与独立复核。