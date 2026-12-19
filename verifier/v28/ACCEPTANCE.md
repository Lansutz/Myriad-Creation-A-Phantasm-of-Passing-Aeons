# v28 驮畜双向装卸与原子守恒验收

## 范围

本版本在 v27 首个畜牧闭环之后处理 D200：补齐单位 animals 与区域 TradeCenter.inventory 之间的反向装卸。沿用 PackAnimalGoods、PackAnimalKind、TransportUnit 与 TradeCenter，不新增第二份单位牲畜货物、平行运输单位或绕过仓储容量的通道。SaveVersion 保持 19。

## 必须满足

1. PackAnimalGoods 新增稳定的 PackAnimalKind→goodsId 反向映射，与既有 goodsId→PackAnimalKind 表逐项互逆：Horse 20、Ox 21、Camel 23、Donkey 24、Mule 25、Yak 26、Reindeer 27、Llama 28。Exotic、非法枚举和未映射货物不得产生货号或动物。
2. TransportUnit 新增按 PackAnimalKind 和正整数 count 卸载到指定区域的入口。只能移除单位实际拥有的同种动物；Exotic、非法枚举、零／负数、数量不足、空区域或空库存字典均原子失败。
3. 卸载使用反向映射得到的真实货号写入同一 TradeCenter.inventory，不写入单位 cargo，不复制或删除其他物种。成功后区域该货号净增 count、单位该种动物净减 count；其他动物的相对顺序保持不变。
4. 卸载必须先核验目标货物的实际剩余容量，只有整批可接收才允许执行。总容量与 useFacilityStorage 分类容量都必须真实约束；容量不足、NaN／Infinity 容量、负库存或非法既有库存不得造成部分入库或动物损失。
5. 对入库返回值再次核对整批接收；若实际接收量不等于 count，恢复区域货物原数量及键原本是否存在，单位 animals 完全不变。成功后才移除单位动物，禁止先入动物账再处理库存失败。
6. 区域装载继续只从真实库存扣减既有映射驮畜，不复制到 cargo；装载入口在单位 animals 列表不可用时不得先扣区域库存。既有 TryConvertCargoToAnimal 仍只处理单位 cargo。
7. 装载→部分卸载→再装载往返保持实货与单位动物总量守恒；非驮畜羊 22 不参与单位驮畜装卸，牛 21 继续映射为 Ox。
8. 既有马匹国库／区域库支付、缺马原子失败、步行回退、实际支付数量和 Equip 行为保持兼容。本轮不新增通用驮畜支付字段，避免只有数据结构而国库、区域库、来源回退和装备入口未闭环；车辆实货守恒也不在本轮伪装完成。
9. Unity 测试源码覆盖全部互逆映射、非法枚举、混合动物顺序、部分数量、往返、非驮畜、数量不足、总容量、分类容量、非法库存与既有马匹支付兼容；源码存在不等于 Test Runner 已执行。
10. verifier v28 直接编译真实 PackAnimalGoods、TransportUnit、TradeCenter、UnitProvisioning、TreasuryLedger 及 v27 继承源码；继承 v27 的 508＋79 并新增行为与接线检查。复跑全部历史工程与 A2，所有失败、兼容修正和成功均追加到 verifier/runs，不覆盖 v27。

## 保留边界

本轮只关闭双向装卸守恒，不包含通用驮畜采购／支付、多物种补给清单、车辆／船只实货支付、运输 AI、装卸 UI、动物年龄／性别、妊娠、奶毛、生皮、草地 NPP 啃食、疫病、冬季干草、屠宰场或其他物种繁育。独立 reviewer、真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器和发布验收仍需分别实际完成。
