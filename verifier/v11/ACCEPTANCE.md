# Verifier v11：在途商队货物保质期

## 范围

验收真实 `EconomyManager` 的在途货物衰减、移动／卸货顺序、既有 `CaravanSaveData` 兼容和区域库存单一衰减。沿用 v9 的铸币与商队回归，不覆盖 v1—v10 验收或运行记录。

## 必须通过

1. 无保质期定义或 `hasShelfLife=false` 的货物不衰减；0 天、负天数不产生损失。
2. `shelfLifeDays>0` 使用 `1/shelfLifeDays`，否则使用 `spoilagePerDay`；多日按实际 tick 天数指数计算，返回损失与货物差额一致。
3. 剩余量低于 0.01 的货物移除并计为全部损失；仍滞留、未卸货的商队同样衰减。
4. 空载商队在移动阶段安全移除，不交付、不增加贸易额、不触发市场形成。
5. 真实 `DailyTick` 中，刚卸货货物只走区域库存衰减，仍在途货物只走在途衰减；同 tick 不双重腐烂。
6. 既有 `CaravanSaveData` 不增加字段；Capture／Restore 后仍按货物定义衰减，旧空商队段兼容。
7. 区域原料、目的地库存、在途货物与报告损失满足质量守恒；负量、NaN、Infinity 不形成额外货物。
8. v9 全部铸币、路线、进度、堵留、存档回归继续通过；受影响历史 verifier 和 A2 结构检查按变更范围复跑。

## 边界

独立 .NET 真实源码验证不冒充 Unity `COMPILE_OK`、EditMode／PlayMode、WebGL、浏览器或发布验收。独立 reviewer 不可用时只记录本地行为验证，不伪造独立通过结论。
