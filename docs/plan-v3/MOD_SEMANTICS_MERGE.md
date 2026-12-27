# Mod 语义概念覆盖与合并（D212）

> 本文说明 `StreamingAssets/Base/Language/SemanticConcepts.json` 与 `StreamingAssets/Mods/Language/SemanticConcepts.json` 的加载顺序、字段语义和示例。实现单一真源在 `Content.Modding/SemanticConceptCatalog.cs`，修改内容前请先对照 `DESIGN_CHARTER.md` 原则 5（反抽象数值）与原则 6（数据驱动）。

## 加载顺序

`SemanticConceptCatalog.Initialize(streamingAssetsRoot)` 先读取：

1. `Base/Language/SemanticConcepts.json`
2. `Mods/Language/SemanticConcepts.json`

两个文件均按 `concepts[].conceptId` 建索引：后加载的同 id 条目覆盖先加载的条目；新 id 条目直接追加；文件缺失或单条缺少 `conceptId` 时跳过，解析异常只记录 `Debug.LogWarning`，不中断其余内容。`RebuildIndex()` 在全部文件加载后重建父链、子节点与命名域索引，因此父子关系以合并后的最终条目为准。

## 合并样例

示例文件位于 `docs/plan-v3/examples/mods/Language/SemanticConcepts.json`，演示两种操作：

- **覆盖**：`quality.great` 与基础条目同 `conceptId`，覆盖后释义改为 Mod 版本；`anchorKind/anchorId/nameScopes/nameWeight` 仍保持合法（继承 `epithet_great` 锚点与 6 权重）。
- **新增**：`quality.serenity` 是新 id，挂在 `quality` 下；`anchorKind` 与 `anchorId` 为空、`nameScopes` 为空、`nameWeight` 为 0，因此它只是语义概念，不进入命名空间。

## 必须遵守的语义规则

1. **命名空间白名单不可被 Mod 绕过**：进入命名空间仍须同时满足 `anchorKind/anchorId` 指向真实模拟内容、`nameScopes` 非空、`nameWeight` 在 1..10；不具名概念必须 `nameScopes=[]` 且 `nameWeight=0`。
2. **锚点必须可解析**：`anchorKind=goods` 指向 `Goods.json` 的 `goodsId`；`terrain` 指向 `PlaceNameGenerator` 的 10 个地貌键；`epithet`/`trait`/`religion` 分别指向 `Epithets.json`、`Traits.json`、`Religions.json` 的真实 id。`title` 不是语义锚点（头衔由 `Titles.json` + 语言 `titleForms` 承担）。
3. **Mod 不能删除基础条目**：当前协议只有覆盖与追加，没有删除/tombstone 语法；要撤销某概念请覆盖为不具名概念，或发布新的内容版本。
4. **已保存的姓名不因 Mod 重写**：角色名以 `firstName/lastName` 持久化；Mod 修改语义目录只影响后续按 `NameGrammar` 生成的名称，不迁移、不重命名既有存档里的名字（见 `NAME_SAVE_MIGRATION.md`）。

## 验证入口

`verifier/v42/MultiLanguageModSaveCoreCheck` 的 `MultiLanguageModSaveChecks` 会在临时目录拼出 `Base` + `Mods` 两层结构，实跑一次 `SemanticConceptCatalog.Initialize`：断言概念数 293→294、`quality.great` 释义被覆盖、`quality.serenity` 可读取且不可具名、原 86 个可命名概念数量不变。示例文件不在 `StreamingAssets/Mods` 下，因此不会改变默认游戏内容。