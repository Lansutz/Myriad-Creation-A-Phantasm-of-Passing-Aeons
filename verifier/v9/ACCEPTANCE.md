# Verifier v9：真实铸币发行与在途商队持久化

日期：2026-12-06。

## 范围与边界

- 直接编译当前工作树真实 `CurrencySystem`、`EconomyManager`、`Caravan`、`TradeRoute`、`TradeCenter`、`TreasuryVault` 等源码；最小桩只替代 Unity 和未施工依赖。
- 铸币革新只解锁能力；发行必须消耗 `CurrencySystem.vault` 的真实金属，并只把面值写入 `realm.treasury`。
- `realm.treasury` 与实物 vault 不并账；`mintedCoinInCirculation` 只是发行面值记录，不是第二支付余额。
- 复用既有 `EconomyManager._caravans`，不新增运输队列或替代贸易路线。
- 商队显式 DTO 覆盖 cargo、节点、进度、运输方式、速度、容量、滞留天数和 next id；主 SaveSystem 必须实际捕获与恢复。
- 旧 v19 档缺少新字段时恢复空商队表；新增字段不强制升版。
- 独立 .NET 结果不等于 Unity COMPILE_OK、EditMode/PlayMode、WebGL 或浏览器验收。

## 行为验收

1. 未解锁铸币时，发行失败且不扣金属、不加货币。
2. 革新解锁本身不扣金属、不发行；之后可按真实储备发行。
3. 非金属、无效金属和空储备不得发行。
4. 标准纯度下，10 单位 baseValue=5 的金属发行 50 面值；纯度 0.5 时发行 100 面值。
5. 经济日步只补足基础支付需求，每日金属预算受限，达到目标后不得重复发行。
6. 贬值通胀按实际纯度变化计算，不按请求值虚增。
7. 商队 DTO 经 JSON 往返后货物与全部移动字段守恒。
8. 恢复后继续移动，不能从节点零或进度零重开。
9. 到货滞留天数恢复后继续累计，第五天按原规则退役并退回真实货物。
10. 重复商队 id 不重复占位，无效货物条目不生成幽灵库存，next id 不复用旧 id。
11. `RestoreCaravans(null)` 清空运行时列表，支持旧档安全默认。

## 接线验收

- `GameWorld` 的革新完成事件消费 701 并调用 `UnlockCoinage`。
- `EconomySchedule` 把同一当前日传给经济日步和事件；`EconomyManager.DailyTick` 调用 `ProcessCoinage`。
- `SaveData` 含可选商队表与 next id；`SaveSystem` 同时具有捕获、恢复调用。
- Unity 测试源码覆盖货币和主存档往返；新增测试具有 `.meta`。
- 不存在 `amountMinted` 假发行参数，不存在平行 `TransportQueueSystem`。

## 通过标志

`COINAGE_CARAVAN_CORE_CHECK_OK assertions=<n> wiring=<n>`

所有失败运行、命令和退出码追加到 `verifier/runs/v9-runs.log`。通过后还需复跑 v6/v7 仓储、A2 方向与受影响历史回归；真实 Unity／WebGL 边界继续保留。
