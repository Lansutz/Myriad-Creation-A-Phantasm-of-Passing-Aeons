using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.Units;
using MyriadCreation.Simulation.WorldState;

namespace MyriadCreation.Tests.EditMode
{
    public class CurrencyStageTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _objects)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            _objects.Clear();
        }

        private GameWorld NewWorldWithRealm(out RealmData realm)
        {
            GameObject go = new GameObject("CurrencyStageWorld");
            _objects.Add(go);
            GameWorld world = go.AddComponent<GameWorld>();
            world.mapWidth = 16;
            world.mapHeight = 16;
            world.InitializeWorld();
            realm = new RealmData
            {
                realmId = 0,
                realmName = "铸币测试国",
                treasury = 0f,
                currencySystem = new CurrencySystem()
            };
            world.realms.Add(realm.realmId, realm);
            return world;
        }

        [Test]
        public void CoinageInnovation_UnlocksStage_AndMintingConsumesRealVaultMetal()
        {
            GameWorld world = NewWorldWithRealm(out RealmData realm);
            TreasuryVault vault = TreasuryLedger.NationalVault(realm);
            vault.Add(53, 20f); // 铜，baseValue=5
            EconomyManager economy = world.GetEconomyManager();

            Assert.AreEqual(0, economy.ProcessCoinage(), "未解锁铸币时不得发行");
            Assert.AreEqual(20f, vault.Get(53), 0.001f, "未解锁不得扣金属");
            Assert.AreEqual(0f, realm.treasury, 0.001f, "未解锁不得凭空加钱");

            Assert.IsTrue(world.Innovations.GrantInnovation(realm.realmId, CurrencySystem.CoinageInnovationId),
                "前置：应能通过真实革新完成事件授予铸币");
            Assert.AreEqual(GameEnums.CurrencyStage.MintedCoin, realm.currencySystem.currentStage,
                "革新完成事件应解锁铸币阶段");
            Assert.AreEqual(0f, realm.treasury, 0.001f, "革新解锁本身不得凭空发行货币");
            Assert.AreEqual(20f, vault.Get(53), 0.001f, "革新解锁本身不得消耗储备");

            Assert.AreEqual(1, economy.ProcessCoinage(100), "第一日步应按需铸币");
            Assert.AreEqual(50f, realm.treasury, 0.001f, "10 单位铜 × 5 = 50 面值");
            Assert.AreEqual(10f, vault.Get(53), 0.001f, "金属应按实际铸造量扣减");
            Assert.AreEqual(50f, realm.currencySystem.mintedCoinInCirculation, 0.001f, "流通量记录面值");

            Assert.AreEqual(1, economy.ProcessCoinage(101), "第二日步继续补足基础支付需求");
            Assert.AreEqual(100f, realm.treasury, 0.001f);
            Assert.AreEqual(0f, vault.Get(53), 0.001f);
            Assert.AreEqual(100f, realm.currencySystem.mintedCoinInCirculation, 0.001f);

            Assert.AreEqual(0, economy.ProcessCoinage(102), "达到需求且无额外金属时不得继续发行");
            Assert.AreEqual(100f, realm.treasury, 0.001f, "不得重复入账");
            Assert.AreEqual(100f, realm.currencySystem.mintedCoinInCirculation, 0.001f);
        }

        [Test]
        public void DebasedCoinage_MintsMoreFaceValueFromSameMetal_WithoutCreatingPhysicalStock()
        {
            GameWorld world = NewWorldWithRealm(out RealmData realm);
            realm.currencySystem.UnlockCoinage();
            realm.currencySystem.DebaseCoin(0.5f);
            TreasuryVault vault = TreasuryLedger.NationalVault(realm);
            vault.Add(53, 10f);

            Assert.AreEqual(1, world.GetEconomyManager().ProcessCoinage());
            Assert.AreEqual(100f, realm.treasury, 0.001f, "纯度 0.5 时 10 单位铜可铸 100 面值");
            Assert.AreEqual(0f, vault.Get(53), 0.001f, "实物金属只能消耗一次");
            Assert.AreEqual(0.25f, realm.currencySystem.inflationRate, 0.001f, "贬值按实际纯度变化计通胀");
            Assert.AreEqual(100f, realm.currencySystem.mintedCoinInCirculation, 0.001f);
            Assert.AreEqual(0f, vault.Total(), 0.001f, "货币面值不得成为第二份实物储备");
        }

        [Test]
        public void PaperMoneyInnovation_LocksRealReserveAndCreditsOnlyTreasury()
        {
            GameWorld world = NewWorldWithRealm(out RealmData realm);
            TreasuryVault vault = TreasuryLedger.NationalVault(realm);
            vault.Add(CurrencySystem.GoldGoodsId, 1f);
            vault.Add(CurrencySystem.SilverGoodsId, 2f);
            EconomyManager economy = world.GetEconomyManager();

            Assert.AreEqual(0, economy.ProcessPaperMoney(), "纸币革新前不得发行");
            Assert.AreEqual(1f, vault.Get(CurrencySystem.GoldGoodsId), 0.001f);
            Assert.IsTrue(world.Innovations.GrantInnovation(realm.realmId, CurrencySystem.CoinageInnovationId));
            Assert.IsTrue(world.Innovations.GrantInnovation(realm.realmId, CurrencySystem.PaperMoneyInnovationId));
            Assert.AreEqual(GameEnums.CurrencyStage.PaperMoney, realm.currencySystem.currentStage);
            Assert.AreEqual(0f, realm.treasury, 0.001f, "解锁本身不得创造支付余额");
            Assert.AreEqual(1f, vault.Get(CurrencySystem.GoldGoodsId), 0.001f, "解锁本身不得移动金属");

            Assert.AreEqual(1, economy.ProcessPaperMoney(200));
            Assert.AreEqual(100f, realm.treasury, 0.001f);
            Assert.AreEqual(100f, realm.currencySystem.paperMoneyInCirculation, 0.001f);
            Assert.AreEqual(1f / 3f, realm.currencySystem.goldReserve, 0.001f);
            Assert.AreEqual(2f / 3f, vault.Get(CurrencySystem.GoldGoodsId), 0.001f);
            Assert.AreEqual(2f, vault.Get(CurrencySystem.SilverGoodsId), 0.001f);
            Assert.AreEqual(100f / 3f, realm.currencySystem.paperReserveValue, 0.001f);
            Assert.AreEqual(0.15f, realm.currencySystem.inflationRate, 0.001f);
            Assert.AreEqual(0, economy.ProcessPaperMoney(201), "达到支付目标不得重复发行");

            GoodsDef gold = new GoodsDef { goodsId = 60, category = GameEnums.GoodsCategory.Metal, baseValue = 100f };
            GoodsDef silver = new GoodsDef { goodsId = 61, category = GameEnums.GoodsCategory.Metal, baseValue = 15f };
            RealmTreasury.Set(realm, 0f);
            Assert.IsTrue(realm.currencySystem.TryIssuePaperMoney(realm, 1000f, gold, silver, out float issued, out _));
            Assert.AreEqual(290f, issued, 0.001f, "剩余金与全部银只能按三倍准备率支持 290 面值");
            Assert.AreEqual(290f, realm.treasury, 0.001f);
            Assert.AreEqual(390f, realm.currencySystem.paperMoneyInCirculation, 0.001f);
            Assert.AreEqual(130f, realm.currencySystem.paperReserveValue, 0.001f);
            Assert.AreEqual(0f, vault.Get(CurrencySystem.GoldGoodsId), 0.001f);
            Assert.AreEqual(0f, vault.Get(CurrencySystem.SilverGoodsId), 0.001f);
            Assert.AreEqual(0.15f, realm.currencySystem.inflationRate, 0.001f, "准备率未继续恶化时不得因分批发行重复加通胀");

            RealmTreasury.Set(realm, 0f);
            Assert.AreEqual(0, economy.ProcessPaperMoney(202), "准备金额度占满且无新增金银时不得继续发行");
            Assert.AreEqual(0f, realm.treasury, 0.001f);
            vault.Add(53, 10f);
            Assert.AreEqual(1, economy.ProcessCoinage(203), "非锁定铜仍可按既有铸币链使用");
            Assert.AreEqual(50f, realm.treasury, 0.001f);
            Assert.AreEqual(1f, realm.currencySystem.goldReserve, 0.001f, "后续铸币不得重复消费锁定准备金");
            Assert.AreEqual(2f, realm.currencySystem.silverReserve, 0.001f);
        }

        [Test]
        public void PaperMoney_LegacyReserveIsValuedOnceAndSupportsOnlyOutstandingHeadroom()
        {
            GameWorld world = NewWorldWithRealm(out RealmData realm);
            realm.currencySystem.UnlockCoinage();
            realm.currencySystem.UnlockPaperMoney();
            realm.currencySystem.goldReserve = 1f;
            realm.currencySystem.paperMoneyInCirculation = 100f;
            GoodsDef gold = new GoodsDef { goodsId = 60, category = GameEnums.GoodsCategory.Metal, baseValue = 100f };
            GoodsDef silver = new GoodsDef { goodsId = 61, category = GameEnums.GoodsCategory.Metal, baseValue = 15f };

            Assert.IsTrue(realm.currencySystem.TryIssuePaperMoney(realm, 500f, gold, silver, out float issued, out _));
            Assert.AreEqual(200f, issued, 0.001f, "旧准备金三倍额度扣除既有流通后只剩 200");
            Assert.AreEqual(200f, realm.treasury, 0.001f);
            Assert.AreEqual(100f, realm.currencySystem.paperReserveValue, 0.001f);
            Assert.AreEqual(0f, TreasuryLedger.NationalVault(realm).Total(), 0.001f, "使用旧准备金额度不得重复扣金属");
            Assert.IsTrue(realm.currencySystem.paperReserveValued);
            Assert.AreEqual(1f / 3f, realm.currencySystem.GetCurrencyValue(), 0.001f);
            Assert.AreEqual(100f, realm.currencySystem.paperReserveValue, 0.001f, "读取币值不得重复估值");
        }

        [Test]
        public void Coinage_MultipleMetals_UsesHighestFaceValueWithinDailyBudget()
        {
            GameWorld world = NewWorldWithRealm(out RealmData realm);
            realm.currencySystem.UnlockCoinage();
            TreasuryVault vault = TreasuryLedger.NationalVault(realm);
            vault.Add(53, 10f); // 铜：baseValue=5
            vault.Add(60, 10f); // 金：baseValue=100

            Assert.AreEqual(1, world.GetEconomyManager().ProcessCoinage());
            Assert.AreEqual(100f, realm.treasury, 0.001f, "1 单位金即可补足 100 面值需求");
            Assert.AreEqual(9f, vault.Get(60), 0.001f, "高面值金属优先，避免低面值金属耗尽日预算");
            Assert.AreEqual(10f, vault.Get(53), 0.001f, "达到需求后不动用铜储备");
        }
    }
}
