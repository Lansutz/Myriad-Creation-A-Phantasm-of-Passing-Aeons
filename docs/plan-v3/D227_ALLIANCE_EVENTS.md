# D227 盟友目标策略与同盟事件

日期：2026-12-28（核心验证通过／未验收）

## 0. 目标

D220–D221 已把外交事件目标扩展到外邦、邻国与敌国执政者，并让目标政权事实读取关系/战争/邻接；但「同盟/阵营」既有的 `DiplomaticRelation.activeAlliances` 与 `Alliance.isActive/IsExpired` 尚未进入事件目标选择与条件系统，导致盟友无法成为事件对象，也无法按「是否同盟」触发事件。本批补齐盟友目标策略、同盟关系条件与一个多目标盟友会商事件。

## 1. 事件定义与条件

- `EventTargetPolicy.AllyRuler = 10`：与本政权存在有效同盟/阵营关系的政权执政者。
- `EventConditionKind.TargetRealmAllied = 24`：`TargetRealm` 与 Actor 政权存在有效（`isActive` 且未 `IsExpired(CurrentDay)`）同盟/阵营关系；沿用 `subject = TargetRealm` 读取目标政权事实；缺少目标政权事实时不成立；支持 `negate`。

## 2. 事件导演层事实

- `EventRealmFacts.isAlliedWithActor`（默认 false）：跨政权目标政权事实的一部分，与 `relationToActor/hasDiplomaticRelations/isAtWar/isNeighbor` 并列。
- `EventConditionEvaluator.EvaluateRaw` 增 `TargetRealmAllied` 分支读取 `selectedRealm.isAlliedWithActor`。

## 3. 世界层接线

- `BuildEventRealmFacts(targetRealm, actorRealm)`：在既有外交关系事实填充处调用 `DiplomacyManager.GetAlliancesOfRealm(actorRealm.realmId)`，对每个 `Alliance` 检查 `isActive`、`!IsExpired(CurrentDay)` 与其他方政权 id；同盟指向 `realm.realmId` 时置 `isAlliedWithActor = true`。不新增独立外交存储，沿用既有外交关系。
- `CollectChoiceEventTargets`：新增 `EventTargetPolicy.AllyRuler` 分支，从 `GetAlliancesOfRealm(realm.realmId)` 枚举有效同盟的对方政权 id，去重后交 `CollectForeignRulers` 统一解析为存活执政者；与 `ForeignRuler/NeighborRuler/HostileRuler` 共用确定性排序与抽样。

## 4. 内容

- `Events.json` 新增 `diplomacy.alliance_council`（盟友会商，共 10 个事件）：
  - `targetPolicy = AllyRuler(10)`、`maxTargets = 3`、权重 5、冷却 300 日、过期 45 日、优先级 5。
  - 条件：`IsRuler(11)`、`TargetExists(15)`、`TargetRealmAllied(24, subject=3)`、`TargetRealmRelationAtLeast(18, subject=3, threshold=15)`。
  - 选项：`renew_oath`（重申盟誓：社交单检，关系/信任按成功/部分成功/失败变化，成功加威望）、`exchange_gifts`（互赠礼物：国库 -30，换关系 +4/信任 +2）、`decline_council`（谢绝会商：信任 -3 并写入编年史）。多目标效果使用 `AllTargets(4)`。

## 5. 测试与验证

- EditMode：`KnowledgeAndEventTests.AllyCondition_RequiresAlliedRealmAndTargetPolicyIsAllyRuler`（枚举值、同盟/非同盟/缺失目标政权事实）。
- 新增 `verifier/v55/AlliedRealmEventCheck`：基于 v53 事件验证器，覆盖 `AllyRuler=10`、`TargetRealmAllied=24`、条件真/假/negate/缺失事实、带 `AllyRuler` 目标策略的事件在校验、权重与入队时保留目标政权、内容 JSON 与源码接线；Debug/Release `ALLIED_REALM_EVENT_CHECK_OK assertions=244 wiring=32`。
- v33–v55 Debug/Release 全量与 A2 结果见 `verifier/runs/v55-runs.log`。

## 6. 已知边界（未做）

- 同盟关系判定沿用 `Alliance.IsActive/IsExpired`，不新建成体系的「多国组织/议会」成员资格模型；阵营(`Faction`) 目前与同盟共用 `Alliance` 表示，因此同样视为有效同盟。
- 事件 UI 控件、多国组织/议会事件、真实 Unity COMPILE_OK/EditMode/PlayMode/整世界存档/WebGL/独立复核仍未做；D215 兵种系统改进仍独立待办。
