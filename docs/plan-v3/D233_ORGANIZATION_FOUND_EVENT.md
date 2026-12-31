# D233 组织创设事件效果与共议组建事件

日期：2026-12-31（核心验证通过／未验收）

## 0. 目标

D232 建好了多国组织模型，但基础玩法/AI 尚未创建组织，`diplomacy.organization_council` 实际不可达。本批补「组织创设」事件效果与「共议组建组织」事件，让玩家/AI 能通过事件在正常玩法中创立组织，并让 D232 的组织议事事件具备可达条件。

## 1. 事件效果与预检

- `EventEffectKind.OrganizationFound = 18`：与 `TargetRealm` 共同创立多国组织。`detail` 约定为 `"kindKey|nameKey"`（无 `|` 时整串作 kindKey，空则 kindKey=`organization`，nameKey 为空）；`ParseOrganizationEffectDetail` 负责解析。
- 世界层 `ApplySingleChoiceEventEffect` 新分支：仅在 `Organizations` 存在、行动方与目标政权 id 合法且不同时，调用 `CreateOrganization(kind, name, actorRealm, actorRealm, absoluteDay)` 并把目标政权 `AddMember`；纳入 `IsRealmScopedChoiceEffect`，支持 `AllTargets`/逐目标结算。
- 预检：`OrganizationFound` 纳入外交动作预检；目标非法/同政权返回 `invalid_target_realm`，若目标政权与行动方已有共同组织返回 `organization_exists`。预检调用链新增行动方组织 id 集合参数（`EvaluateDiplomaticActionEffects/Effect`）。

## 2. 内容

- `Events.json` 新增 `diplomacy.organization_proposal`（共议组建组织，共 17 事件）：
  - `targetPolicy = ForeignRuler(7)`，权重 3、冷却 720 日、过期 60 日、优先级 3。
  - 条件：`IsRuler`、`TargetExists`、`TargetRealmRelationAtLeast=20`、`TargetRealmSharesOrganization` 取反。
  - 选项：`found_organization`（社交单检，难度 20；失败威望 -1/关系 -2，部分成功关系 +2，成功 `kind:18 subject:3 detail:"council|共议组织"` + 关系 +5/信任 +3）、`not_now`（关系 +1）。
- 成链：关系达标且无共同组织的异国执政者可收到组建事件 → 成功创立组织并拉入对方 → 之后 `diplomacy.organization_council` 的共享组织条件/目标策略可命中。

## 3. 测试与验证

- EditMode：`KnowledgeAndEventTests.OrganizationFoundEffect_ValidatesAndCreatesSharedOrganization`（枚举值 18、带组织创设效果事件校验、创建并加入目标政权后共享组织成立）。
- 新增 `verifier/v61/OrganizationFoundEventCheck`：覆盖枚举值、事件注册与权重（已共享/关系不足 0，关系达标无共享 3）、创建/加入/重复创建新 id、内容 JSON 与源码接线；Debug/Release `ORGANIZATION_FOUND_EVENT_CHECK_OK assertions=329 wiring=44`。
- v33–v61 Debug/Release 全量与 A2 结果见 `verifier/runs/v61-runs.log`。

## 4. 未做

- AI 主动/条件性发起组织创设（目前只在事件选项被玩家或 AI 选中时创建）、组织退出/解散的玩法与事件入口、组织议事投票/等级规则；
- 事件 UI、真实 Unity COMPILE_OK/EditMode/PlayMode/整世界存档/WebGL/独立复核（D213 收口未关闭）；
- D215 兵种系统改进仍独立待办。
