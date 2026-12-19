# Verifier v12：货币与实物税流水持久化

## 范围

验收真实 `TreasuryLedger`、`TaxReceiptLedger`、显式 DTO、主 `SaveSystem` 接线和新世界静态流水隔离。继承 v11 全部经济、铸币、商队和货架期回归，不覆盖旧验收版本。

## 必须通过

1. 货币流水保存 realmId、absoluteDay、amount、reason；实物税保存 realmId、absoluteDay、regionId、goodsId、delivered，DTO 可由 Unity JsonUtility 风格字段序列化。
2. Capture 不修改余额或库存；Restore 先清空静态表，只恢复只读报告凭据，不再次征税、铸币、支付、扣地方库存或入国库。
3. 多政权捕获按 realmId 稳定排序，同政权内部保持发生顺序；每政权货币 2000、实物税 4000 的上限在恢复后仍成立。
4. 旧档 null 段恢复空表；重复恢复不重复流水；NaN、Infinity、非法 id、零／负实物税和近零货币记录不进入历史。
5. 新局同时清空货币和实物税流水，避免跨局串账；读档恢复能清除前一世界记录。
6. 主 SaveData v19 以可选字段保存两类流水，SaveSystem 捕获并在世界与商队重建后恢复；不升版本、不破坏旧档。
7. `GetRealmBudgetReport` 继续只读真实货币流水；实物税与货币仍是不同凭据，不强行并账。
8. v11 货架期与 v9 铸币商队回归继续通过；受影响存档、仓储与 A2 按范围复跑。

## 边界

独立 .NET 真实源码验证不冒充 Unity COMPILE_OK、EditMode／PlayMode、WebGL、浏览器或发布验收。独立 reviewer 不可用时只记录本地验证，不伪造独立通过结论。
