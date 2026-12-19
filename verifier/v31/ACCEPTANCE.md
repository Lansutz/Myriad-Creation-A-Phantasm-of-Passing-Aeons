# v31 通用驮畜实货支付与装备守恒验收

## 范围

在 D200 双向装卸之后补齐单一物种批次的通用驮畜补给。沿用 UnitProvisioningCost、UnitFunding、TreasuryLedger、UnitProvisioning、PackAnimalGoods、TreasuryVault、TradeCenter 和既有 TransportUnitSaveData，不新增平行支付账本或多物种清单。SaveVersion 保持 19。

## 必须满足

1. UnitProvisioningCost 新增通用 packAnimalGoodsId／packAnimals 请求，UnitFunding 新增对应实际支付货号／数量。PackAnimalGoods 已映射的八种驮畜均可使用，未映射货物、Exotic、非法货号、负数及旧 horses 与通用批次同时为正均原子拒绝。
2. 旧 horses 请求继续只写 horseGoodsId／horsesPaid；通用请求只写通用实际支付字段。通用请求马 20 时也不得与旧字段重复装备。零动物请求不产生动物支付事实。
3. 国库支付先同时核验抽象货币余额、真实粮食和真实驮畜，再支出任一项；缺驮畜不得留下已扣货币或粮食。区域库沿用 CanPayFromRegional 全量核验后 SpendRegional 的顺序，库存不足不得部分扣减。
4. NationalTreasury、CityTreasury、ProvinceTreasury、Personal／Household 的既有来源选择与国库↔区域库回退保持，funding.source 必须回写真实付款方。所有成功路径都记录实际通用支付数量，不能只添加字段而遗漏某一分支。
5. Equip 只按 funding 中实际支付的动物货号／数量装备，通过 PackAnimalGoods 反向得到单位动物种类；不得按 cost 请求量凭空生成，不得超过实际支付量，不得因通用马匹与旧马字段重复添加。
6. 新 UnitFunding 字段随既有单位 DTO 引用持久化，不新增平行 DTO。旧 JSON 缺少通用字段时恢复为零数量和 InvalidGoodsId，旧 horsesPaid／horseGoodsId 不变；SaveVersion 19 不变。
7. Unity 测试源码覆盖国库与区域库通用牛／骆驼等支付、缺货原子失败、来源回退、实际支付装备、旧马兼容、非法请求和旧 JSON 缺省；源码存在不等于 Test Runner 已执行。
8. verifier v31 直接编译真实支付、库存、装备、映射和 v28 继承源码；继承 v28 的 609＋84，并新增行为、序列化缺省和接线检查。复跑全部实际历史工程与 A2，所有失败、修正和成功均追加到 verifier/runs，不覆盖旧版本。

## 保留边界

本轮只支持“旧马匹批次或一个通用物种批次”之一，不实现一次请求内的多物种清单、车辆／船只实货支付、采购 AI、装卸 UI 或自动补给决策。独立 reviewer、真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器和发布验收仍需分别实际完成；v30 已确认当前环境没有可用 Unity 引擎。
