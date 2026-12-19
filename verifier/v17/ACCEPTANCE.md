# v17 同区域多聚落商队目的地归属验收

日期：2026-12-10。本版本不覆盖 v16 的农业资产验收，也不改写 v9／v11 的既有商队行为标准。

## 范围

修复同一目的地区域存在多个聚落时，成交财富、贸易积累与市场形成由 `_settlements.Values` 字典遍历顺序决定的问题。继续使用既有 TradeRoute、Caravan、TradeCenter、SettlementData 和主 SaveSystem，不新增第二库存或运输队列。

## 行为验收

1. 新发商队在发货时绑定真实目的聚落 anchorId。目的地区域内优先选择路线最后节点上的聚落；没有精确落点时按路线终点空间距离选择，距离相同以 anchorId 决胜，不得依赖 Dictionary 插入顺序。
2. Caravan 与 CaravanSaveData 使用同一可选 `toSettlementId`，缺省 -1 表示旧档／旧运行时未绑定。Capture／Restore 保留已绑定目标，主 SaveSystem 继续复用既有商队段，SaveVersion 保持 19。
3. 旧档缺失字段恢复为 -1，并可根据当前真实路线和聚落确定性地补绑定；补绑定后再次保存不得因字典顺序改变目标。
4. 已绑定目标只接受同目的地区域、存在且非废墟的真实聚落。目标缺失、属于其他区域或已废墟时，不把本次收益转记给同区另一聚落；区域货物的实际入库、滞留和退回规则保持不变。
5. 只有实际交付价值进入目的聚落财富、tradePower 和市场形成。同区未绑定聚落不得获得财富或市场；零交付不形成交换证据。
6. 目的地区域没有合格聚落时仍可按原区域库存规则交付，但不创造聚落财富或市场。
7. 新增 Unity EditMode 测试源码覆盖多聚落顺序、路线终点、持久化和失效目标；真实 Test Runner 未执行前不得标记 Unity 通过。

## 验证与回归

- v17 直接编译执行真实 EconomyManager、Caravan、TradeRoute、TradeCenter、SettlementMarket 与市场形成源码，配合最小聚落夹具覆盖新发货、旧档缺省、JSON 往返、字典逆序、目标失效和无聚落交付。
- 复跑 v16、v15 两项、v14、v13、v12、v11、v10、v9、v8、v6、v7、营地、SavePolicy 与 A2；所有运行追加 `verifier/runs/v17-runs.log` 及受影响历史 runs。

## 明确不宣称

- 不宣称完整路线寻路、运输可达性农业倍率、农具、全部革新或长周期数值平衡已经完成。
- 独立 .NET 检查不替代 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器或发布验收。
- 无独立 reviewer 时不得写独立审查通过；不提交、不推送、不声称公开发布。
