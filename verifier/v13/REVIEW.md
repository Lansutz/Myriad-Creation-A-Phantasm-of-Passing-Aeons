# v13 验证与复核记录

## 实际验证结果

- 最终真实源码验证：`PAPER_CURRENCY_CORE_CHECK_OK assertions=258 wiring=36`，退出码 0。继承 v12 的 157 项行为断言与 21 项接线检查，新增 101 项纸币／贬值行为断言和 15 项内容／接线检查。
- 继承回归：v12 `157+21`、v11 `121+15`、v9 `81+12`、v6 `167+9`、v7 `174+13`、v10 `63+18` 均通过。
- 内容一致性：v5 `RESEARCH_CONSISTENCY_CORE_CHECK_OK assertions=26 wiring=6`；五份修改 JSON 均解析成功，实际为 59 个物产、45 个配方、90 个群系资源组、3 条法令。
- 存档与架构：SavePolicy 复跑 `assertions=655`；A2 `files=15 asmdefs=19 guids=1547`，Core←World←Simulation、UI Contracts 与 Save.Runtime 依赖方向保持。
- Unity EditMode 测试源码新增纸币革新、真实准备金、旧档估值、法令一次性结算、革新前置和深拷贝字段断言；真实 Unity Test Runner 尚未执行。

## 失败与修正

1. v13 第一次行为运行在第 157 项失败：第一次自动发行已使国库达到 100，第二次直接发行前夹具未清零，实际 390 与产品公式一致。只补 `RealmTreasury.Set(realm, 0f)` 前置状态，没有修改产品结算；失败 exit 134 已保留。
2. 设计自查发现分批发行在准备率保持 3 倍时会反复增加通胀。产品改为只对“实际超发比例的增加量”计通胀；完整验证确认首次超发增加 0.15，同比例后续发行不重复增加。
3. SavePolicy 首次复跑未提供该旧工程要求的 `SAVE_SRC`，编译器报告 `/App`、`/Simulation` 等错误路径，exit 1，未进入行为断言。读取 csproj 后使用绝对 `SAVE_SRC=.../MyriadCreation/Assets/Scripts` 重跑，655 项通过。该失败不是产品行为失败，也未从日志删除。
4. 法律目录审计发现 JSON 数量、最小回退数量和深拷贝探针仍使用旧口径。已把完整目录改为 3 法令、最小回退改为 2 法令，并将 `coinPurityReduction` 加入参考目录、逐字段相等和深拷贝断言。

全部命令、时间戳和退出码位于 `verifier/runs/v13-runs.log` 及受影响历史 runs。

## 自查结论

- 纸币革新 703 经既有完成事件解锁，不直接发行；经济日步只在国库不足时先尝试纸币，再沿用既有金属铸币。
- 金 60、银 61 从国家可用金库移入锁定准备金；二者物理数量一减一增，后续铸币和军需无法重复支出锁定部分。
- 实际发行面值进入唯一 `realm.treasury`，`paperMoneyInCirculation` 仅是累计发行记录；准备金标准价值支持最多三倍面值，旧准备金只使用未占用额度。
- `paperReserveValued` 防止旧 `goldReserve/silverReserve` 在反复读档或币值查询时重复估值。货币状态继续通过 RealmDTO 原路进入 v19 主存档，未升版本。
- 金矿 62、银矿 63 经既有 ResourceGenerator 生成，refine_gold／smelt_silver 经既有 RecipeCatalog 与聚落生产链输出精炼金属；unlockRefs 与革新 2086／201 一致。
- 贬值法令沿用 ILawCommand 和通用颁布事务：纯度预检在扣成本前，一次性贬损只在成功颁布后执行；法令 JSON、最小回退和深拷贝保持同字段。
- 本切片没有新增第二支付余额、第二套生产系统、独立法令 UI 或平行资源生成入口。

## 独立复核与边界

独立 reviewer 因账户配额不可用，本轮未启动；没有独立审查报告或“无阻断”结论。本记录仅陈述主执行方实际验证。

纸币赎回、挤兑、跨区域汇率和完整物价货币模型不在本切片内。独立 .NET 验证不替代 Unity COMPILE_OK、EditMode／PlayMode、自然局长跑、WebGL、浏览器或发布验收；未提交、未推送、未公开发布。
