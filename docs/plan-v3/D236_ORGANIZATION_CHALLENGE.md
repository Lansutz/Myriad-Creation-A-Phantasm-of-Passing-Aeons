# D236 组织领导权争夺与组织内领导权之争事件

日期：2026-12-31（核心验证通过／未验收）

## 0. 目标

D235 让领导权可以「移交」，但缺少挑战既有领导权的途径。本批新增夺权效果、对应预检与一个复用 TRPG 拼点层的组织内领导权角逐事件。

## 1. 事件效果与预检

- `EventEffectKind.OrganizationSeizeLeadership = 22`：行动方夺取由 `TargetRealm` 领导且与之共享的组织领导权（行动方须是组织成员，共享关系已隐含）；`detail` 为空表示全部匹配共享组织，非空按 `kindKey` 过滤。
- 纳入 `IsRealmScopedChoiceEffect`；世界层执行：对每个匹配共享组织，仅当 `GetLeaderRealm == targetRealm` 时调用 `SetLeaderRealm(id, actorRealm)`。
- 预检：与退出/解散/移交共用共享组织门禁；若共享组织中没有目标政权领导的组织，返回 `target_not_organization_leader` 并禁用选项；目标非法/同政权仍为 `invalid_target_realm`。

## 2. 内容（共 21 事件）

- `diplomacy.organization_challenge`（组织内领导权之争）：`OrganizationMemberRuler(11)`、权重 2、冷却 720 日、过期 60 日、优先级 4；条件 `IsRuler/TargetExists/TargetRealmSharesOrganization`。
  - `challenge_leadership`：`resolution=2`（Contest）社交 vs 社交、`winsNeeded=2`；胜方（`resultCode="won"`）效果 `kind:22 subject:TargetRealm` + 关系 -6 + 威望 +2 + 编年史；败方（`"lost"`）关系 -4 + 威望 -2 + 压力 +2。
  - `bide_time`：确定性，关系 +1、压力 +1。

## 3. 测试与验证

- EditMode：`KnowledgeAndEventTests.OrganizationSeizeLeadership_ContestEffectValidates`（枚举 22、夺权后领导变化、拼点选项定义校验）。
- 新增 `verifier/v64/OrganizationChallengeEventCheck`：覆盖枚举值、领导权转移语义、拼点选项校验、事件注册与权重（共享 2 vs 无共享 0）、`TabletopChoiceEngine.BuildPreview` 对 Contest 选项给出非零非一系列赛胜率、内容 JSON 与源码接线；Debug/Release `ORGANIZATION_CHALLENGE_EVENT_CHECK_OK assertions=370 wiring=47`。
- v33–v64 Debug/Release 全量与 A2 结果见 `verifier/runs/v64-runs.log`。

## 4. 未做

- 组织投票/表决制度、多成员竞选与席位/等级、弹劾罢免流程；AI 独立判断是否发起夺权；
- 组织与同盟/战争的自动联动；事件 UI、真实 Unity COMPILE_OK/EditMode/PlayMode/整世界存档/WebGL/独立复核（D213 收口未关闭）；
- D215 兵种系统改进仍独立待办。
