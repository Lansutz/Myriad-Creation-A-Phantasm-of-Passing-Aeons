# v32 多物种驮畜补给清单支付与装备守恒验收

## 范围

在 D201 单一通用驮畜批次之后，沿用 UnitProvisioningCost、UnitFunding、TreasuryLedger、UnitProvisioning、PackAnimalGoods 和既有主存档引用，增加一次请求内的多物种清单。请求与实际支付类型嵌入既有产品文件，不新增平行支付账本、单位 cargo 牲畜副本、独立 DTO 文件或 SaveVersion。旧 horses 与单物种 packAnimals 行为必须保持。

## 必须满足

1. UnitProvisioningCost 增加多物种请求清单，每项具有真实货号和正整数数量；空清单等价于未请求。null 项、零／负数量、重复货号、羊／Exotic／非法货号及其他未映射货物均拒绝。
2. 多物种清单与旧 horses、D201 单物种 packAnimals 批次互斥；一次请求只能选择三种表示之一。旧传令成本不变。
3. UnitFunding 增加实际多物种支付清单。只有清单请求成功时才写该清单；旧马与单物种请求不伪建清单。清单请求的 packAnimalsPaid／horsesPaid 保持零，对应旧货号保持 InvalidGoodsId。
4. 国库和区域库必须先核验全部物种以及钱粮，再支出任一项。任一物缺少、数量非法或库存 NaN／Infinity 时不得部分扣除货币、粮食或其他物种。重复货号不得绕过库存合计约束。
5. NationalTreasury、CityTreasury、ProvinceTreasury、Personal／Household 的既有直付与国库↔区域回退不变；三个实际付款成功分支都记录同一实际清单，funding.source 回写真实付款方。
6. Equip 只按 funding 的实际清单逐项经 PackAnimalGoods 映射装备，不按 cost 清单生成。实际清单缺项、null 项、非正数量或非法货号不得产生动物；不得因旧马、单物种和清单字段在成功请求中并存而重复装备。
7. 新字段随既有 TransportUnitSaveData→UnitFunding 引用持久化，旧 JSON 缺省清单为 null，新清单可字段序列化往返；SaveVersion 19 不变，不新增 Unity 产品文件或 meta。
8. Unity 测试源码覆盖多国库多物种、区域及来源回退、任一物缺货原子失败、非法清单、实际支付装备和旧 JSON；源码存在不等于 Test Runner 已执行。
9. verifier v32 直接编译真实产品源码并继承 v31 的 679＋91，新增多物种行为、序列化和接线检查；复跑当前实际 33 个历史工程与 A2。所有失败、修正和成功追加到 verifier/runs/v32-runs.log，旧版本目录不覆盖。

## 保留边界

本轮不包含车辆／船只实货支付、采购 AI、装卸 UI、自动补给决策、牲畜年龄／性别或其他生命周期。独立 reviewer、真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器和发布验收仍需分别实际完成；v30 已确认当前环境没有可用 Unity 引擎。
