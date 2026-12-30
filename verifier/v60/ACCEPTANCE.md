# v60 多国组织模型与组织议事验收（D232）

## 范围

- State 层 `DiplomaticOrganization/Member`；Systems 层 `DiplomaticOrganizationManager`（创建/加入/退出/解散/查询/快照恢复）。
- 世界层 `GameWorld.Organizations` 初始化；存档 `SaveData.diplomaticOrganizations` 捕获/恢复（旧档 null 清空）。
- 事件层 `EventRealmFacts.organizationIds`、`EventConditionKind.TargetRealmSharesOrganization=26`、`EventTargetPolicy.OrganizationMemberRuler=11`、`BuildEventRealmFacts` 填充组织 id、`CollectChoiceEventTargets` 枚举组织成员执政者。
- 内容 `diplomacy.organization_council`（`targetPolicy:11`、`kind:26`、`propose_motion/listen`），共 16 事件。
- 测试 `DiplomaticOrganization_MembershipSharedConditionAndRestore`。
- 边界：玩法/AI 尚未创建组织；无投票/等级规则；UI/真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种独立待办。

## 必须满足

1. `OrganizationMemberRuler=11`、`TargetRealmSharesOrganization=26`。
2. 非法 founder 创建失败；首个组织 id=1、之后自增；重复 id 创建失败；重复加入幂等；退出后可重新加入并保持单一记录；解散后非活跃不计入默认查询且不能重复解散；Capture 深拷贝不影响原对象；Restore 保留成员并让下一个 id 为最大 id+1。
3. 组织条件：共享组织成立、无共同组织/空集合/缺失目标事实不成立，支持 negate；共享组织事件权重 4，无共同组织/行动方无组织权重 0。
4. `Events.json` 合法，含 `diplomacy.organization_council`、`targetPolicy:11`、`kind:26`、`propose_motion/listen`，共 16 事件，无皇帝/可汗硬编码。
5. 世界层/存档/事件层/EditMode 接线断言齐全；v60 Debug/Release `ORGANIZATION_EVENT_CHECK_OK assertions=319 wiring=43`；v46–v59 仍通过；v33–v60 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v60-runs.log`。
