# v12 验证与复核记录

## 实际验证结果

- 最终真实源码验证：`LEDGER_PERSISTENCE_CORE_CHECK_OK assertions=157 wiring=21`，退出码 0。继承 v11 的 121 项行为断言，新增 36 项流水持久化断言和 6 项接线检查。
- 回归：v11 `121+15`、v9 `81+12`、v6 `167+9`、v7 `174+13` 均通过；四平台存档策略为 `656/656/655/655`，各模式构建 0 warning／0 error。
- A2：`files=15 asmdefs=19 guids=1547`，Core←World←Simulation、UI Contracts 与 Save.Runtime 依赖方向保持。
- Unity 测试源码新增直接流水恢复与主 SaveSystem 往返断言；真实 Unity Test Runner 尚未执行。

## 失败与修正

1. 首次将真实 `TreasuryLedger` 纳入独立编译时缺少 `UnitFundingSource`、`UnitProvisioningCost`、`UnitFunding`。已把三个真实小型源码文件纳入工程，没有伪造支付类型。
2. 第二次编译缺少 UnityEngine.Object 的轻量验证夹具。补充最小相等语义并让 GameWorld 夹具继承该类型后，真实国库区域库代码编译通过。
3. 修正后先复跑继承回归，得到 v11 口径 `121+15`；再加入流水专属断言，最终得到 `157+21`。全部命令与退出码位于 `verifier/runs/v12-runs.log`，受影响历史运行追加原 runs。

## 自查结论

- Capture 只读静态历史，按 realmId 稳定排序；Restore 先清空再经既有 Record 入口恢复，保留每政权 2000／4000 上限。
- 恢复方法不接收或修改 RealmData、TreasuryVault、TradeCenter，测试另以余额和实物储备哨兵确认没有二次结算。
- 旧档 null 恢复空表，重复恢复替换而不复制；非法 id、NaN、Infinity、零／负实物税和近零货币记录被过滤。
- 新局现在同时清空货币和实物税流水，修复原 TaxReceiptLedger 可能跨局残留的问题。
- 主 SaveData v19 只增加可选字段，SaveVersion 不变；SaveSystem 在商队与世界恢复后覆盖两类静态流水。

## 独立复核与边界

独立 reviewer 因账户配额不可用，本轮未再启动；没有独立审查报告或“无阻断”结论。本记录仅陈述主执行方实际验证。

货币流水与实物税凭据仍只服务于只读报告／长跑断言，不作为余额或库存真源。纸币发行、金银准备金生产链、贬值政策消费者、同区域多聚落目的地和其他主计划欠账不随本切片关闭。独立 .NET 验证不替代 Unity COMPILE_OK、EditMode／PlayMode、自然局长跑、WebGL、浏览器或发布验收。
