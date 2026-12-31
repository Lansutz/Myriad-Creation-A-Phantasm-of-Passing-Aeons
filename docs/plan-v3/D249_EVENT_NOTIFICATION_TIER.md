# D249 事件通知分级（2027-01-01）

> 承接 D244–D248 的事件/事态线；按大宪章 §0.6–0.7 先盘点再设计。

## 1. 盘点与缺口

- D244/D245 已做显著性衰减与分组，D246/D247 做了选项后果预览与优劣势骰，D248 做了事态应对取舍预览。
- 待决事件收件箱 `ChoiceEventInboxItem` 目前只有 `priority` 排序，没有“低利害可汇总 / 普通 / 需打断”的呈现层级；UI 只能把所有事件同等处理，正是 CK3 被诟病的刷屏问题。

## 2. 设计

- `EventMessageTier { Ambient, Standard, Urgent }`；`EventNotificationPresentation`（tier/configuredTier/escalated/daysUntilExpiry/reason）。
- `EventNotificationRules`：`TryParseTier` 接受 ambient/standard/urgent（大小写不敏感、空=standard，非法由 `EventDefinition.Validate` 拒绝并跳过该定义）；`Resolve(messageTier, expiresInDays, daysUntilExpiry)`：ambient 在 `expiresInDays>0` 且剩余 ≤2 天时升级为 standard（reason=`ambient_expiring_soon`），无过期日/未知剩余不升级，urgent 永不降级；缺失定义 reason=`missing_definition`。
- `EventDefinition.messageTier`（默认空=standard，纯元数据，不参与权重/冷却/结算）；`ChoiceEventInboxItem` 暴露 `messageTier/notificationEscalated/notificationReason`，世界层收件箱按 `_diplomacyManager.CurrentDay` 与 `expiresDay` 计算剩余天数后填充。

## 3. 测试与验证

- EditMode `EventNotificationTier_DefaultsToStandardAndEscalatesExpiringAmbient`。
- `verifier/v77/NotificationTierCheck`：解析/非法拒绝/远端与临界 ambient/无过期日不升级/urgent 不降级/默认 standard/空定义/字段与校验与收件箱与世界接线；Debug/Release `NOTIFICATION_TIER_CHECK_OK assertions=17 wiring=4`。
- v33–v77 全量 Debug/Release 与 A2 随后执行。

## 4. 未完成

- UI 呈现与玩家自定义打断设置未做；消息分级不参与事件触发；真实 Unity 验收、D215 兵种等既有欠账仍保留。
