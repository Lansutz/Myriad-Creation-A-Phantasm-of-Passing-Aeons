using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Units;
using MyriadCreation.Simulation.WorldState;
using MyriadCreation.Content.Definitions;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>
    /// 补给/金库链路回归：0 号物产（粮食）是合法 id、"未指定"用 -1、付款与发货共用 funding 事实源。
    /// 审计 C 的 P0-1 / P0-2 / P0-4 对应。
    /// </summary>
    public class ProvisioningLedgerTests
    {
        private static Dictionary<int, GoodsDef> DefaultGoods()
        {
            return new Dictionary<int, GoodsDef>
            {
                {
                    0, new GoodsDef
                    {
                        goodsId = 0,
                        goodsName = "粮食",
                        category = GameEnums.GoodsCategory.Food,
                        baseValue = 1f,
                        weight = 0.1f
                    }
                },
                {
                    60, new GoodsDef
                    {
                        goodsId = 60,
                        goodsName = "金",
                        category = GameEnums.GoodsCategory.Metal,
                        baseValue = 100f,
                        weight = 0.05f
                    }
                }
            };
        }

        private static RealmData NewRealm(float treasury = 100f)
        {
            return new RealmData { realmId = 1, realmName = "测试国", treasury = treasury };
        }

        private static UnitProvisioningCost ManifestCost(
            float food = 0f, float money = 0f, params int[] goodsAndCounts)
        {
            var cost = new UnitProvisioningCost
            {
                food = food,
                money = money,
                foodGoodsId = 0,
                currencyGoodsId = 60,
                packAnimalGoodsId = UnitProvisioningCost.InvalidGoodsId,
                packAnimalRequests = new List<PackAnimalProvisioningRequest>()
            };
            for (int i = 0; i < goodsAndCounts.Length; i += 2)
            {
                cost.packAnimalRequests.Add(new PackAnimalProvisioningRequest
                {
                    goodsId = goodsAndCounts[i], count = goodsAndCounts[i + 1]
                });
            }
            return cost;
        }

        [Test]
        public void FoodGoodsIdZero_IsValidInCargoAndVault()
        {
            var unit = new TransportUnit();
            unit.AddCargo(0, 5f);
            Assert.AreEqual(5f, unit.GetCargoAmount(0), 0.001f, "0 号粮食应能进背包");

            unit.AddCargo(-1, 5f);
            Assert.AreEqual(0f, unit.GetCargoAmount(-1), 0.001f, "-1 是无效 id，应被拒绝");

            var vault = new TreasuryVault();
            vault.Add(0, 5f);
            Assert.AreEqual(5f, vault.Get(0), 0.001f, "0 号粮食应能进金库");
            Assert.IsTrue(vault.TrySpend(0, 2f));
            Assert.AreEqual(3f, vault.Get(0), 0.001f);
        }

        [Test]
        public void TryFund_ZeroFoodId_PaysAndEquipsFood()
        {
            var goods = DefaultGoods();
            var realm = NewRealm();
            // 国库里要真的有粮（测试里 100 的 treasury 只是货币，粮食需另行入库）
            var nationalVault = TreasuryLedger.NationalVault(realm);
            nationalVault.Add(0, 100f);
            nationalVault.Add(UnitProvisioningCost.HorseGoodsId, 1f);
            var cost = UnitProvisioningCost.ForCourier(10f, 0, 60);

            bool ok = UnitProvisioning.TryFund(null, goods, realm, null, UnitFundingSource.NationalTreasury, -1, cost,
                out var funding, out var reason);

            Assert.IsTrue(ok, "国库支付应成功：" + reason);
            Assert.AreEqual(0, funding.foodGoodsId, "实际支付的粮食 id 必须是 0");
            Assert.AreEqual(60, funding.currencyGoodsId);
            Assert.AreEqual(cost.money, funding.moneyPaid, 0.001f, "moneyPaid 应记账");
            Assert.AreEqual(cost.food, funding.foodPaid, 0.001f, "foodPaid 应记账");
            Assert.AreEqual(1, funding.horsesPaid, "马匹必须来自实际支付结果");
            Assert.AreEqual(UnitProvisioningCost.HorseGoodsId, funding.horseGoodsId);

            var vault = TreasuryLedger.NationalVault(realm);
            Assert.AreEqual(100f - cost.money, realm.treasury, 0.01f, "货币唯一余额是 realm.treasury，必须真的扣款");
            Assert.AreEqual(0f, vault.CurrencyAmount(60), 0.01f, "vault 货币是储备，不随国库付款镜像变动");
            Assert.AreEqual(100f - cost.food, vault.Get(0), 0.01f, "国库粮食应真的扣款");
            Assert.AreEqual(0f, vault.Get(UnitProvisioningCost.HorseGoodsId), 0.01f, "国库马匹应真的扣除");

            var unit = new TransportUnit();
            UnitProvisioning.Equip(unit, cost, funding, goods);
            Assert.AreEqual(cost.food, unit.GetCargoAmount(0), 0.01f, "口粮应真的进背包");
            Assert.AreEqual(cost.money, unit.GetCargoAmount(60), 0.01f, "经费应真的进背包");
            Assert.AreEqual(1, unit.animals.Count, "Equip 只能装备已经支付的马");
            Assert.AreEqual(PackAnimalKind.Horse, unit.animals[0]);
        }

        [Test]
        public void Equip_UsesFundingGoodsId_NotCallerCost()
        {
            var goods = DefaultGoods();
            // 模拟审计 P0-2：TryPay 在内部选中了 id，但调用方的原始 cost 仍是 -1
            var cost = new UnitProvisioningCost
            {
                food = 20f,
                money = 5f,
                foodGoodsId = -1,
                currencyGoodsId = -1
            };
            var funding = new UnitFunding
            {
                foodGoodsId = 0,
                currencyGoodsId = 60,
                foodPaid = 20f,
                moneyPaid = 5f
            };

            var unit = new TransportUnit();
            UnitProvisioning.Equip(unit, cost, funding, goods);

            Assert.AreEqual(20f, unit.GetCargoAmount(0), 0.01f, "发货必须用 funding 里的实际 id");
            Assert.AreEqual(5f, unit.GetCargoAmount(60), 0.01f);
            Assert.AreEqual(0, funding.foodGoodsId, "Equip 不得反向覆盖 funding 的物产 id");
            Assert.AreEqual(60, funding.currencyGoodsId);
        }

        [Test]
        public void TryFund_FailsWhenNoFoodGoodsDefined()
        {
            var cost = new UnitProvisioningCost
            {
                food = 10f,
                foodGoodsId = -1,
                currencyGoodsId = 60
            };
            var realm = NewRealm();

            bool ok = UnitProvisioning.TryFund(null, new Dictionary<int, GoodsDef>(), realm, null,
                UnitFundingSource.NationalTreasury, -1, cost, out _, out var reason);

            Assert.IsFalse(ok, "没有粮食物产时不能假装成功");
            StringAssert.Contains("粮食", reason);
        }

        [Test]
        public void ForCourier_ProvisionsEnoughForDistance()
        {
            var cost = UnitProvisioningCost.ForCourier(30f);

            // 每日需求 2（1 人 + 1 马），行程 ≥ 30 天，另加 3 天缓冲与 15% 余量
            Assert.GreaterOrEqual(cost.food, 2f * (30f + 3f), "口粮必须覆盖整个行程");
            Assert.Greater(cost.money, 0f);
            Assert.AreEqual(1, cost.horses);
            Assert.AreEqual(UnitProvisioningCost.InvalidGoodsId, cost.foodGoodsId, "未指定物产用 -1");
            Assert.AreEqual(UnitProvisioningCost.InvalidGoodsId, cost.currencyGoodsId);
        }

        [Test]
        public void MountedFunding_MissingHorseDoesNotPartiallySpend()
        {
            var goods = DefaultGoods();
            var realm = NewRealm();
            var vault = TreasuryLedger.NationalVault(realm);
            vault.Add(0, 100f);
            var cost = UnitProvisioningCost.ForCourier(10f, 0, 60);

            bool ok = UnitProvisioning.TryFund(null, goods, realm, null,
                UnitFundingSource.NationalTreasury, -1, cost, out var funding, out var reason);

            Assert.IsFalse(ok);
            StringAssert.Contains("马", reason);
            Assert.AreEqual(0, funding.horsesPaid);
            Assert.AreEqual(100f, realm.treasury, 0.001f, "缺马失败不得先扣货币");
            Assert.AreEqual(100f, vault.Get(0), 0.001f, "缺马失败不得先扣口粮");

            var foot = UnitProvisioningCost.ForCourier(10f, 0, 60, mounted: false);
            Assert.AreEqual(0, foot.horses);
            Assert.Less(foot.food, cost.food, "步行回退不能继续支付马的口粮");
            Assert.IsTrue(UnitProvisioning.TryFund(null, goods, realm, null,
                UnitFundingSource.NationalTreasury, -1, foot, out funding, out reason), reason);
            var unit = new TransportUnit();
            UnitProvisioning.Equip(unit, foot, funding, goods);
            Assert.AreEqual(0, unit.animals.Count, "步行传令不能凭空生成马");
        }

        [Test]
        public void Equip_NeverExceedsActuallyPaidHorseCount()
        {
            var cost = new UnitProvisioningCost { horses = 2 };
            var funding = new UnitFunding { horsesPaid = 0, horseGoodsId = UnitProvisioningCost.HorseGoodsId };
            var unit = new TransportUnit();
            UnitProvisioning.Equip(unit, cost, funding);
            Assert.AreEqual(0, unit.animals.Count, "请求数量不等于实际支付数量");

            funding.horsesPaid = 1;
            UnitProvisioning.Equip(unit, cost, funding);
            Assert.AreEqual(1, unit.animals.Count, "装备数量不得超过实际支付数量");
        }

        [Test]
        public void GenericPackAnimalFunding_NationalPaysAndEquipsActualSpecies()
        {
            var goods = DefaultGoods();
            var realm = NewRealm();
            var vault = TreasuryLedger.NationalVault(realm);
            vault.Add(0, 100f);
            vault.Add(21, 2f);
            var cost = new UnitProvisioningCost
            {
                food = 10f, money = 5f, foodGoodsId = 0, currencyGoodsId = 60,
                packAnimalGoodsId = 21, packAnimals = 2
            };

            bool ok = UnitProvisioning.TryFund(null, goods, realm, null,
                UnitFundingSource.NationalTreasury, -1, cost, out var funding, out var reason);

            Assert.IsTrue(ok, reason);
            Assert.AreEqual(2, funding.packAnimalsPaid);
            Assert.AreEqual(21, funding.packAnimalGoodsId);
            Assert.AreEqual(0, funding.horsesPaid);
            Assert.AreEqual(UnitProvisioningCost.InvalidGoodsId, funding.horseGoodsId);
            Assert.AreEqual(95f, realm.treasury, 0.001f);
            Assert.AreEqual(90f, vault.Get(0), 0.001f);
            Assert.AreEqual(0f, vault.Get(21), 0.001f);
            var unit = new TransportUnit();
            UnitProvisioning.Equip(unit, cost, funding, goods);
            Assert.AreEqual(2, unit.animals.Count);
            CollectionAssert.AreEqual(new[] { PackAnimalKind.Ox, PackAnimalKind.Ox }, unit.animals);
        }

        [Test]
        public void GenericPackAnimalFunding_MissingStockAndInvalidRequestsAreAtomic()
        {
            var goods = DefaultGoods();
            var realm = NewRealm();
            var vault = TreasuryLedger.NationalVault(realm);
            vault.Add(0, 100f);
            var cost = new UnitProvisioningCost
            {
                food = 10f, money = 5f, foodGoodsId = 0, currencyGoodsId = 60,
                packAnimalGoodsId = 21, packAnimals = 1
            };
            Assert.IsFalse(UnitProvisioning.TryFund(null, goods, realm, null,
                UnitFundingSource.NationalTreasury, -1, cost, out var funding, out var reason));
            StringAssert.Contains("驮畜", reason);
            Assert.AreEqual(0, funding.packAnimalsPaid);
            Assert.AreEqual(100f, realm.treasury, 0.001f);
            Assert.AreEqual(100f, vault.Get(0), 0.001f);

            cost.packAnimals = -1;
            Assert.IsFalse(UnitProvisioning.TryFund(null, goods, realm, null,
                UnitFundingSource.NationalTreasury, -1, cost, out _, out _));
            cost.packAnimals = 1;
            cost.packAnimalGoodsId = 22;
            Assert.IsFalse(UnitProvisioning.TryFund(null, goods, realm, null,
                UnitFundingSource.NationalTreasury, -1, cost, out _, out _), "羊不是可装备驮畜");
            cost.packAnimalGoodsId = 21;
            cost.horses = 1;
            Assert.IsFalse(UnitProvisioning.TryFund(null, goods, realm, null,
                UnitFundingSource.NationalTreasury, -1, cost, out _, out _), "旧马与通用批次不能双写");
            Assert.AreEqual(100f, realm.treasury, 0.001f);
            Assert.AreEqual(100f, vault.Get(0), 0.001f);
        }

        [Test]
        public void GenericPackAnimalFunding_PersonalFallsBackToRegionalVault()
        {
            var goods = DefaultGoods();
            var realm = NewRealm(treasury: 0f);
            var go = new GameObject("GenericPackAnimalRegion");
            try
            {
                var world = go.AddComponent<GameWorld>();
                var region = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
                region.inventory[0] = 100f;
                region.inventory[60] = 100f;
                region.inventory[23] = 2f;
                world.tradeCenters = new Dictionary<int, TradeCenter> { [0] = region };
                var cost = new UnitProvisioningCost
                {
                    food = 10f, money = 5f, foodGoodsId = 0, currencyGoodsId = 60,
                    packAnimalGoodsId = 23, packAnimals = 1
                };
                Assert.IsTrue(UnitProvisioning.TryFund(world, goods, realm, null,
                    UnitFundingSource.Personal, 0, cost, out var funding, out var reason), reason);
                Assert.AreEqual(UnitFundingSource.CityTreasury, funding.source);
                Assert.AreEqual(1, funding.packAnimalsPaid);
                Assert.AreEqual(23, funding.packAnimalGoodsId);
                Assert.AreEqual(90f, region.inventory[0], 0.001f);
                Assert.AreEqual(95f, region.inventory[60], 0.001f);
                Assert.AreEqual(1f, region.inventory[23], 0.001f);
                var unit = new TransportUnit();
                UnitProvisioning.Equip(unit, cost, funding, goods);
                Assert.AreEqual(1, unit.animals.Count);
                Assert.AreEqual(PackAnimalKind.Camel, unit.animals[0]);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void GenericPackAnimalFunding_CityFallsBackToNationalVault()
        {
            var goods = DefaultGoods();
            var realm = NewRealm();
            var vault = TreasuryLedger.NationalVault(realm);
            vault.Add(0, 100f);
            vault.Add(21, 2f);
            var go = new GameObject("GenericPackAnimalCityFallback");
            try
            {
                var world = go.AddComponent<GameWorld>();
                world.tradeCenters = new Dictionary<int, TradeCenter>
                {
                    [0] = new TradeCenter { regionId = 0, inventoryCapacity = 10000f }
                };
                var cost = new UnitProvisioningCost
                {
                    food = 5f, money = 5f, foodGoodsId = 0, currencyGoodsId = 60,
                    packAnimalGoodsId = 21, packAnimals = 1
                };
                Assert.IsTrue(UnitProvisioning.TryFund(world, goods, realm, null,
                    UnitFundingSource.CityTreasury, 0, cost, out var funding, out var reason), reason);
                Assert.AreEqual(UnitFundingSource.NationalTreasury, funding.source);
                Assert.AreEqual(1, funding.packAnimalsPaid);
                Assert.AreEqual(1f, vault.Get(21), 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Equip_GenericPackAnimalsUsesPaidCountWithoutLegacyHorseCopy()
        {
            var unit = new TransportUnit();
            var cost = new UnitProvisioningCost { packAnimalGoodsId = 21, packAnimals = 3 };
            var funding = new UnitFunding { packAnimalGoodsId = 21, packAnimalsPaid = 0 };
            UnitProvisioning.Equip(unit, cost, funding);
            Assert.AreEqual(0, unit.animals.Count);
            funding.packAnimalsPaid = 1;
            UnitProvisioning.Equip(unit, cost, funding);
            Assert.AreEqual(1, unit.animals.Count);
            Assert.AreEqual(PackAnimalKind.Ox, unit.animals[0]);

            var horseUnit = new TransportUnit();
            var horseCost = new UnitProvisioningCost { packAnimalGoodsId = 20, packAnimals = 1 };
            var horseFunding = new UnitFunding
            {
                packAnimalGoodsId = 20, packAnimalsPaid = 1,
                horsesPaid = 0, horseGoodsId = UnitProvisioningCost.InvalidGoodsId
            };
            UnitProvisioning.Equip(horseUnit, horseCost, horseFunding);
            Assert.AreEqual(1, horseUnit.animals.Count, "通用马匹不能再经旧马字段复制");
            Assert.AreEqual(PackAnimalKind.Horse, horseUnit.animals[0]);
        }

        [Test]
        public void UnitFunding_LegacyJsonDefaultsGenericPackAnimals()
        {
            string legacyJson = "{\"horsesPaid\":1,\"horseGoodsId\":20,\"foodGoodsId\":0}";
            var legacy = JsonUtility.FromJson<UnitFunding>(legacyJson);
            Assert.AreEqual(1, legacy.horsesPaid);
            Assert.AreEqual(20, legacy.horseGoodsId);
            Assert.AreEqual(0, legacy.packAnimalsPaid);
            Assert.AreEqual(UnitProvisioningCost.InvalidGoodsId, legacy.packAnimalGoodsId);

            legacy.packAnimalsPaid = 2;
            legacy.packAnimalGoodsId = 21;
            var restored = JsonUtility.FromJson<UnitFunding>(JsonUtility.ToJson(legacy));
            Assert.AreEqual(2, restored.packAnimalsPaid);
            Assert.AreEqual(21, restored.packAnimalGoodsId);
            Assert.AreEqual(1, restored.horsesPaid);
        }

        [Test]
        public void PackAnimalManifest_NationalPaysAndEquipsMultipleSpecies()
        {
            var goods = DefaultGoods();
            var realm = NewRealm();
            var vault = TreasuryLedger.NationalVault(realm);
            vault.Add(0, 100f);
            vault.Add(21, 2f);
            vault.Add(23, 1f);
            var cost = ManifestCost(10f, 5f, 21, 2, 23, 1);

            bool ok = UnitProvisioning.TryFund(null, goods, realm, null,
                UnitFundingSource.NationalTreasury, -1, cost, out var funding, out var reason);

            Assert.IsTrue(ok, reason);
            Assert.AreEqual(2, funding.packAnimalPayments.Count);
            Assert.AreEqual(21, funding.packAnimalPayments[0].goodsId);
            Assert.AreEqual(2, funding.packAnimalPayments[0].count);
            Assert.AreEqual(23, funding.packAnimalPayments[1].goodsId);
            Assert.AreEqual(1, funding.packAnimalPayments[1].count);
            Assert.AreEqual(0, funding.horsesPaid);
            Assert.AreEqual(0, funding.packAnimalsPaid);
            Assert.AreEqual(UnitProvisioningCost.InvalidGoodsId, funding.horseGoodsId);
            Assert.AreEqual(UnitProvisioningCost.InvalidGoodsId, funding.packAnimalGoodsId);
            Assert.AreEqual(95f, realm.treasury, 0.001f);
            Assert.AreEqual(90f, vault.Get(0), 0.001f);
            Assert.AreEqual(0f, vault.Get(21), 0.001f);
            Assert.AreEqual(0f, vault.Get(23), 0.001f);
            var unit = new TransportUnit();
            UnitProvisioning.Equip(unit, cost, funding, goods);
            CollectionAssert.AreEqual(new[]
            {
                PackAnimalKind.Ox, PackAnimalKind.Ox, PackAnimalKind.Camel
            }, unit.animals);
        }

        [Test]
        public void PackAnimalManifest_MissingOneSpeciesDoesNotPartiallySpend()
        {
            var goods = DefaultGoods();
            var realm = NewRealm();
            var vault = TreasuryLedger.NationalVault(realm);
            vault.Add(0, 100f);
            vault.Add(21, 2f);
            var cost = ManifestCost(10f, 5f, 21, 2, 23, 1);

            Assert.IsFalse(UnitProvisioning.TryFund(null, goods, realm, null,
                UnitFundingSource.NationalTreasury, -1, cost, out var funding, out var reason));
            StringAssert.Contains("驮畜", reason);
            Assert.IsNull(funding.packAnimalPayments);
            Assert.AreEqual(100f, realm.treasury, 0.001f);
            Assert.AreEqual(100f, vault.Get(0), 0.001f);
            Assert.AreEqual(2f, vault.Get(21), 0.001f);
            Assert.AreEqual(0f, vault.Get(23), 0.001f);
        }

        [Test]
        public void PackAnimalManifest_PersonalFallsBackToRegionalVault()
        {
            var goods = DefaultGoods();
            var realm = NewRealm(treasury: 0f);
            var go = new GameObject("PackAnimalManifestRegion");
            try
            {
                var world = go.AddComponent<GameWorld>();
                var region = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
                region.inventory[0] = 100f;
                region.inventory[60] = 100f;
                region.inventory[21] = 1f;
                region.inventory[24] = 2f;
                world.tradeCenters = new Dictionary<int, TradeCenter> { [0] = region };
                var cost = ManifestCost(5f, 5f, 21, 1, 24, 2);

                Assert.IsTrue(UnitProvisioning.TryFund(world, goods, realm, null,
                    UnitFundingSource.Personal, 0, cost, out var funding, out var reason), reason);
                Assert.AreEqual(UnitFundingSource.CityTreasury, funding.source);
                Assert.AreEqual(2, funding.packAnimalPayments.Count);
                Assert.AreEqual(95f, region.inventory[0], 0.001f);
                Assert.AreEqual(95f, region.inventory[60], 0.001f);
                Assert.IsFalse(region.inventory.ContainsKey(21));
                Assert.IsFalse(region.inventory.ContainsKey(24));
                var unit = new TransportUnit();
                UnitProvisioning.Equip(unit, cost, funding, goods);
                CollectionAssert.AreEqual(new[]
                {
                    PackAnimalKind.Ox, PackAnimalKind.Donkey, PackAnimalKind.Donkey
                }, unit.animals);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void PackAnimalManifest_InvalidRequestsAreRejectedWithoutSpending()
        {
            var goods = DefaultGoods();
            var realm = NewRealm();
            var vault = TreasuryLedger.NationalVault(realm);
            vault.Add(0, 100f);
            vault.Add(20, 2f);
            vault.Add(21, 2f);
            vault.Add(23, 2f);
            var invalidCosts = new List<UnitProvisioningCost>
            {
                ManifestCost(0f, 0f, 21, 0),
                ManifestCost(0f, 0f, 21, -1),
                ManifestCost(0f, 0f, 21, 1, 21, 1),
                ManifestCost(0f, 0f, 22, 1)
            };
            var nullEntry = ManifestCost();
            nullEntry.packAnimalRequests.Add(null);
            invalidCosts.Add(nullEntry);
            var mixedLegacy = ManifestCost(0f, 0f, 21, 1, 23, 1);
            mixedLegacy.horses = 1;
            invalidCosts.Add(mixedLegacy);
            var mixedSingle = ManifestCost(0f, 0f, 21, 1, 23, 1);
            mixedSingle.packAnimals = 1;
            mixedSingle.packAnimalGoodsId = 20;
            invalidCosts.Add(mixedSingle);

            foreach (var cost in invalidCosts)
            {
                Assert.IsFalse(UnitProvisioning.TryFund(null, goods, realm, null,
                    UnitFundingSource.NationalTreasury, -1, cost, out var funding, out _));
                Assert.IsNull(funding.packAnimalPayments);
            }
            Assert.AreEqual(100f, realm.treasury, 0.001f);
            Assert.AreEqual(100f, vault.Get(0), 0.001f);
            Assert.AreEqual(2f, vault.Get(20), 0.001f);
            Assert.AreEqual(2f, vault.Get(21), 0.001f);
            Assert.AreEqual(2f, vault.Get(23), 0.001f);
            Assert.IsTrue(UnitProvisioning.TryFund(null, goods, null, null,
                UnitFundingSource.NationalTreasury, -1, ManifestCost(), out var empty, out _));
            Assert.IsNull(empty.packAnimalPayments);
        }

        [Test]
        public void Equip_PackAnimalManifestUsesOnlyActualValidPayments()
        {
            var cost = ManifestCost(0f, 0f, 21, 3, 23, 2);
            var funding = new UnitFunding
            {
                packAnimalPayments = new List<PackAnimalPayment>
                {
                    new PackAnimalPayment { goodsId = 21, count = 1 },
                    null,
                    new PackAnimalPayment { goodsId = 23, count = 0 },
                    new PackAnimalPayment { goodsId = 22, count = 3 },
                    new PackAnimalPayment { goodsId = 23, count = 1 }
                }
            };
            var unit = new TransportUnit();
            UnitProvisioning.Equip(unit, cost, funding);
            CollectionAssert.AreEqual(new[] { PackAnimalKind.Ox, PackAnimalKind.Camel }, unit.animals);
        }

        [Test]
        public void UnitFunding_PackAnimalManifestJsonRoundTripsAndLegacyDefaultsNull()
        {
            string legacyJson = "{\"horsesPaid\":1,\"horseGoodsId\":20,\"foodGoodsId\":0}";
            var legacy = JsonUtility.FromJson<UnitFunding>(legacyJson);
            Assert.IsNull(legacy.packAnimalPayments);
            legacy.packAnimalPayments = new List<PackAnimalPayment>
            {
                new PackAnimalPayment { goodsId = 21, count = 2 },
                new PackAnimalPayment { goodsId = 23, count = 1 }
            };
            var restored = JsonUtility.FromJson<UnitFunding>(JsonUtility.ToJson(legacy));
            Assert.AreEqual(2, restored.packAnimalPayments.Count);
            Assert.AreEqual(21, restored.packAnimalPayments[0].goodsId);
            Assert.AreEqual(2, restored.packAnimalPayments[0].count);
            Assert.AreEqual(23, restored.packAnimalPayments[1].goodsId);
            Assert.AreEqual(1, restored.packAnimalPayments[1].count);
            Assert.AreEqual(1, restored.horsesPaid);
            Assert.AreEqual(20, restored.horseGoodsId);
        }

        [Test]
        public void GeneratedWorld_RegionalVault_SeedsFoodAndCurrency()
        {
            // 复核 R1 根因：生成局区域库只有粮没有货币，导致"国库有钱无粮 + 区域库有粮无钱"
            // 两条路都付不出。这里验证 InitializeTradeCenters 同时播粮和货币。
            var go = new GameObject("VaultSeedWorld");
            try
            {
                var world = go.AddComponent<GameWorld>();
                world.mapWidth = 16;
                world.mapHeight = 8;
                world.SetupOptions = MyriadCreation.World.Generation.WorldSetupOptions.CreateStandard();
                world.InitializeWorld();

                Assert.Greater(world.tradeCenters.Count, 0, "应生成区域库");
                TradeCenter first = null;
                foreach (var tc in world.tradeCenters.Values) { first = tc; break; }
                Assert.IsNotNull(first);
                Assert.Greater(first.inventory.GetValueOrDefault(0), 0f, "区域库应播粮食（0 号物产）");

                int currencyId = TreasuryLedger.SelectCurrencyGoodsId(world.goodsDefs);
                Assert.GreaterOrEqual(currencyId, 0, "默认内容应有货币物产");
                Assert.Greater(first.inventory.GetValueOrDefault(currencyId), 0f, "区域库应播货币");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void PersonalFunding_FallsBackToRegionalVault_WhenNationalHasNoFood()
        {
            // 复核 R1：Personal 降级国库后，国库没有实物粮草 → 必须回退区域库，否则传令官发不出。
            var goods = DefaultGoods();
            var realm = NewRealm(treasury: 0f); // 国库无钱无粮
            var go = new GameObject("ProvisioningRegionWorld");
            try
            {
                var world = go.AddComponent<GameWorld>();
                var region = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
                region.inventory[0] = 100f;   // 城库粮草
                region.inventory[60] = 100f;  // 城库货币
                region.inventory[UnitProvisioningCost.HorseGoodsId] = 2f;
                world.tradeCenters = new Dictionary<int, TradeCenter> { { 0, region } };

                var cost = UnitProvisioningCost.ForCourier(5f, 0, 60);
                bool ok = UnitProvisioning.TryFund(world, goods, realm, null, UnitFundingSource.Personal, 0, cost,
                    out var funding, out var reason);

                Assert.IsTrue(ok, "区域库有实物时个人出资应回退成功：" + reason);
                Assert.AreEqual(UnitFundingSource.CityTreasury, funding.source, "资金来源必须回写为实际付款方");
                Assert.Greater(funding.foodPaid, 0f);
                Assert.AreEqual(1, funding.horsesPaid);
                Assert.Less(region.inventory[0], 100f, "区域库粮草应真的被扣");
                Assert.AreEqual(1f, region.inventory[UnitProvisioningCost.HorseGoodsId], 0.001f,
                    "区域库马匹应真的被扣");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
