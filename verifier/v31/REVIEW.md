# v31 验证与复核记录

## 实际验证结果

- 通用驮畜支付最终源码验证：`PACK_ANIMAL_PROVISIONING_CORE_CHECK_OK assertions=679 wiring=91`，Debug 与 Release 均退出码 0。继承 v28 的 609＋84，并新增 70 项行为断言和 7 项内容／接线检查。
- 验证工程直接编译执行真实 UnitProvisioningCost、UnitFunding、TreasuryLedger、UnitProvisioning、PackAnimalGoods、TreasuryVault、TradeCenter、TransportUnit 及 v28 继承源码，没有使用替代支付、库存或装备实现。
- 行为验证覆盖国库牛与通用马支付、Personal 回退区域骆驼、Province 区域驴直付、City 回退国库牛、Household 双侧缺货、NaN 区域动物库存、缺货原子失败、负数／羊／非法货号／新旧双批次拒绝、实际支付数量装备、非法实际货号不装备，以及旧 JSON 缺省和新字段往返。
- 当前磁盘实际 33 个历史工程最终全部 exit 0，包括 v28 的 609＋84 所对应的继承行为，以及 v27、v26、v25、v24、v23、v22 和更早工程。最终汇总为 `D201_HISTORICAL_REGRESSIONS count=33 failures=0`。
- 架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1551`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。本轮只修改既有产品源码、Unity 测试和 verifier，没有新增 Unity 产品类或 meta，GUID 总数不变。

## 失败与修正

- 首次 v31 Debug 命令漏传历史 verifier 约定的 `PROJECT_ROOT／SAVE_SRC`，MSBuild 因根目录落到 `.work` 而报真实源码不存在，退出码 1。按 v28 的既有命令约定补齐两个环境变量后重跑，真实编译和行为验证通过；没有修改产品代码规避该命令错误。
- 首轮 33 个历史工程中 19 个通过、14 个失败。失败工程都编译真实 TreasuryLedger，部分还编译 UnitProvisioning，但 csproj 未纳入 D200 新增的 PackAnimalGoods；其中九项也未纳入 PackAnimalKind，因此出现类型不存在及连带 out 变量错误。
- 为上述 14 个历史验证工程补入同一真实 PackAnimalGoods 源码，并在缺失的九项中同时补入真实 PackAnimalKind。没有添加替代映射桩、放宽断言或修改历史行为预期。随后完整复跑 33 项全部通过，首轮失败和最终成功分别保存在独立日志与 runs/v31-runs.log。
- 首次最终一致性脚本错误地要求主计划和施工前 ACCEPTANCE 也写最终计数，按文档职责修正检查范围；第二次又发现一份历史日志只有 32 个项目标题，尽管 33 个 exit 0 和汇总均齐全。原命令曾出现文件写入瞬态错误，首个 CampStorage 标题未落盘。未把该文件强行视为完整证据，而是以逐项目 subprocess 再次实跑 33 项，生成 historical-regressions-verified.log，取得 33 个标题、33 个 exit 0 和 `failures=0`。
- v28 及更早目录未覆盖；v31 使用独立 Program、Stubs、PackAnimalProvisioningCoreCheck.csproj、ACCEPTANCE、REVIEW 和运行日志。所有有效验证、失败、修正和成功均追加到 verifier/runs/v31-runs.log。

## 实现复核

1. UnitProvisioningCost 只增加单一通用批次的货号和数量；ForCourier 显式保持旧 horses 路径。TreasuryLedger 拒绝负数、未映射驮畜及新旧双正批次，零动物请求不产生支付事实。
2. 通用请求在付款前确定 funding.packAnimalGoodsId；旧请求继续只使用 horseGoodsId。国库先核验货币、粮食和驮畜，再执行任何支出。区域库先全量 CanPayFromRegional，再 SpendRegional，通用动物库存不足或 NaN／Infinity 不会授权扣款。
3. 国库成功、区域直付成功、Personal／Household 回退区域成功三个实际付款分支均写入 packAnimalsPaid；既有来源回退和 funding.source 回写保持，通用马 20 不同时填写旧马实际支付字段。
4. Equip 先按旧 horsesPaid 装备，再按 funding 的通用实际货号和 packAnimalsPaid 经 PackAnimalGoods 映射装备。请求 cost.packAnimals 不直接生成动物；通用请求马匹时旧字段为零，不会重复添加。
5. UnitFunding 新字段沿用既有 TransportUnitSaveData 引用，不新增平行 DTO 或第二份单位动物账本。字段缺省为 0／InvalidGoodsId，SaveVersion 19 不变。独立 .NET 的字段序列化验证不等同于 Unity JsonUtility 整世界存档往返；对应 Unity 测试源码已经补充，但尚未由 Test Runner 执行。

## 保留边界

本轮只支持旧马匹批次或一个通用物种批次，不实现一次请求内的多物种清单、车辆／船只实货支付、采购 AI、装卸 UI 或自动补给决策。新增及修改的 Unity 测试源码尚未由真实 Test Runner 执行；独立 reviewer 未启动，没有独立审查结论。v30 已确认当前环境没有可用 Unity 引擎，因此本轮没有真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器或发布验收结论。本切片未提交、未推送、未公开发布，总目标保持 active。
