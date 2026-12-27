# 旧存档姓名迁移策略（D212）

> 适用范围：`CharacterSaveData` / `CharacterData` 的姓名存储，以及 D204–D212 期间接入的语言—命名生成消费者。原则：**旧名字原样保留，不重命名、不按新语言/新语义目录回写既有角色**。

## 存储与显示分离

- 角色名的权威数据只有 `firstName` 与 `lastName` 两个持久化字符串（`CharacterSaveData`）；`fullName` 只是读取时的显示拼装。
- D210 的姓前式显示并不改变 `firstName/lastName` 的存储语义，只增加两个可选显示字段：
  - `nameFamilyFirst`（默认 `false`）
  - `nameDisplaySeparator`（默认 `" "`）
- D212 起这两个字段随 `CharacterSaveData` 一起捕获与恢复：
  - 旧存档缺少 `nameFamilyFirst` → 反序列化取默认 `false`，按原「名 姓」显示；
  - 旧存档缺少 `nameDisplaySeparator` → 反序列化取默认 `" "`；若旧档写出空串则按空串保留（不强行补空格）。
  - 读档后 `CharacterData.fullName` 仍按存档中的 `firstName/lastName` 原样输出，不会因为 `languageId` 或 `NameFormats.json` 发生变化而重新生成姓名。

## 各类旧名的处理

| 旧名来源 | 读档处理 | 是否重命名 |
|---|---|---|
| 旧词池/旧中文占位名（如「新市镇」「新拓居地」或 D204 前旧池抽出的角色名） | 原样保留 | 否 |
| D204 后 `PersonNaming` 生成的姓名 | 原样保留；若存档带 `nameFamilyFirst/nameDisplaySeparator` 则恢复其显示顺序 | 否 |
| D211 后聚落占位名 `settlement_<anchorId>` | 原样保留为聚落/锚点名称字符串，不按新语言重算 | 否 |
| 旧档没有的新增字段（如家庭上下文、宗教上下文、派生结果） | 读档后按默认值/后续系统重建；已存储的 `firstName/lastName` 不变 | 否 |

## 新生成与旧存档的边界

- 补全的 `titleForms` 只影响之后显示的头衔称谓；若未来加入现实语言包（本轮不内置虚构语言包），新语言的姓名/地名词形也只影响之后生成的角色名、聚落名与物产名。
- `TitleNaming` 的统治者称谓是显示期拼装，不写回角色姓名；旧存档已有的姓名与头衔显示之间不会互相改写。
- 语义目录被 Mod 覆盖或新增概念时同理：词形/权重只影响后续生成，不扫描、不重命名既有存档。

## 为什么不做自动改名

1. 姓名是玩家可识别的历史叙事载体，自动改名会破坏谱系、纪年与人物关系。
2. 旧存档的姓名可能来自已不存在的词池或旧语言格式，无法在不凭空发明规则的前提下还原其「正确」形式。
3. 数据驱动原则要求内容变化只影响新生成，不改写持久化事实；若未来需要迁移，应提供显式、可审计的一次性迁移工具，而不是读档时静默改写。

## 验证

`verifier/v42/TitleModSaveCoreCheck` 的 `TitleModSaveChecks` 断言 `CharacterSaveData` 捕获/恢复 `nameFamilyFirst`、`nameDisplaySeparator` 与 `firstName/lastName`，并验证缺少显示字段（默认值）时仍能按旧式「名 姓」输出；真实旧存档往返与 Unity 读档验收仍归 D213。