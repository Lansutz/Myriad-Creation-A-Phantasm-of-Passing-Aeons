# D229 同盟类型参数化与解除同盟效果

日期：2026-12-30（核心验证通过／未验收）

## 0. 目标

D228 的 `DiplomacyAlliance` 固定缔结防御同盟，也没有从事件侧解除同盟的能力；同时「阵营」等同盟类型只存在于外交系统，无法由事件表达。本批把同盟类型改为由效果 `detail` 参数选择，新增解除同盟效果，并补「阵营峰会」「同盟生隙」两个事件。

## 1. 效果定义与类型键

- `EventEffectKind.DiplomacyAlliance = 15`：`detail` 选择同盟类型，支持 `non_aggression / defensive / offensive / total / faction`（大小写不敏感，兼容 `nonaggression` 与 `non-aggression`；空或未知值回落 `defensive`）。
- 新增 `EventEffectKind.DiplomacyBreakAlliance = 16`：同样解析 `detail`；`detail="all"` 时依次调用 `BreakAlliance` 解除全部五种同盟类型（不存在的类型由 `DiplomacyManager.BreakAlliance` 自行返回 false，不产生重复扣减）。
- 两者与 `DiplomacyEmbassy` 一并属于目标政权类效果（`IsRealmScopedChoiceEffect`），`AllTargets` 与逐目标结算映射到 `TargetRealm`。

## 2. 世界层接线

- 新增私有 `ResolveAllianceEventType(string detail)`（仅世界层使用，不改动 `DiplomacyManager` 既有签名）。
- `ApplySingleChoiceEventEffect`：`DiplomacyAlliance` 改用解析后的类型调用 `ProposeAlliance`；`DiplomacyBreakAlliance` 按 `all` 或解析类型调用 `BreakAlliance`；仍限定外交管理器存在、双方政权 id 合法且不同。

## 3. 内容

- `diplomacy.pact_negotiation` 的 `sign_pact` 成功效果补 `detail: "defensive"`（显式声明类型）。
- 新增两个事件（共 14 个）：
  - `diplomacy.faction_summit`（阵营峰会）：`AllyRuler`，条件 `IsRuler`、`TargetExists`、`TargetRealmAllied`、`TargetRealmRelationAtLeast=80`；选项 `propose_faction`（社交单检；成功效果 `kind:15 detail:"faction"` + 威望 + 编年史）、`send_gift`（国库 -30 换关系/信任）。
  - `diplomacy.alliance_crisis`（同盟生隙）：`AllyRuler`，条件 `IsRuler`、`TargetExists`、`TargetRealmAllied`、`TargetRealmRelationBelow=50`；选项 `dissolve_alliance`（`kind:16 detail:"all"` + 编年史）、`mend_fences`（社交单检修复关系/信任）、`let_cool`（关系 -1）。

## 4. 测试与验证

- EditMode：`KnowledgeAndEventTests.DiplomaticBreakAllianceEffect_ValidatesAndUsesDetailType`（枚举值 16、带 `all`/`faction` detail 的事件定义校验）。
- 新增 `verifier/v57/AllianceTypeActionEventCheck`：基于 v56 验证器，覆盖枚举值 16、带类型参数与解除效果的事件定义校验、同盟/关系门槛条件事实（同盟危机/阵营峰会）、内容 JSON 与源码接线；Debug/Release `ALLIANCE_TYPE_ACTION_EVENT_CHECK_OK assertions=259 wiring=36`。
- v33–v57 Debug/Release 全量与 A2 结果见 `verifier/runs/v57-runs.log`。

## 5. 已知边界（未做）

- 事件选项可见性仍未预检 `ProposeAlliance/BreakAlliance` 运行时门槛（如已存在同类型同盟、关系不足），由外交管理器返回 null/false 静默处理；`diplomacy.alliance_crisis` 的 `dissolve_alliance` 会解除目标政权全部类型同盟，不做类型筛选 UI。
- 宣战/计划联动、独立多国组织/议会模型、事件 UI、真实 Unity COMPILE_OK/EditMode/PlayMode/整世界存档/WebGL/独立复核仍未做；D215 兵种系统改进仍独立待办。
