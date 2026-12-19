using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.Units;
using MyriadCreation.Simulation.WorldState;
using MyriadCreation.World.Generation;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>
    /// P1.2 收支报告：只汇总实际国库流水，收入/支出/净额与窗口过滤正确，不写模拟状态。
    /// </summary>
    public class BudgetReportTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _objects)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            _objects.Clear();
            TreasuryLedger.ClearHistory();
            TaxReceiptLedger.Clear();
        }

        private GameWorld NewWorld()
        {
            var go = new GameObject("BudgetReportWorld");
            _objects.Add(go);
            var world = go.AddComponent<GameWorld>();
            world.mapWidth = 48;
            world.mapHeight = 24;
            world.SetupOptions = WorldSetupOptions.CreateStandard();
            world.InitializeWorld();
            world.GenerateTerrain(61);
            return world;
        }

        private static RealmData FirstRealm(GameWorld world)
        {
            foreach (var realm in world.realms.Values) return realm;
            return null;
        }

        [Test]
        public void TaxIncome_AppearsInReport()
        {
            var world = NewWorld();
            RealmData realm = FirstRealm(world);
            Assert.IsNotNull(realm, "前置：应有政权");
            // P5：生成期不再自动造宫廷/填官职，税收必须有人征、有货可征。
            world.Characters.CreateInitialCourtiers(world.realms, world.currentYear);
            OfficeSystem.FillVacancies(realm, world.Characters, world.currentYear * 365 + world.currentDay);
            CharacterData official = null;
            foreach (CharacterData character in world.Characters.GetCharactersByRealm(realm.realmId))
            {
                if (character.role != CharacterRole.Ruler && character.role != CharacterRole.Spouse)
                {
                    official = character;
                    break;
                }
            }
            Assert.IsNotNull(official);
            foreach (AdminDivision division in realm.adminDivisions) division.holderCharacterId = official.characterId;

            int luxuryId = -1;
            foreach (KeyValuePair<int, GoodsDef> pair in world.goodsDefs)
            {
                if (pair.Value.category == GameEnums.GoodsCategory.Luxury)
                {
                    luxuryId = pair.Key;
                    break;
                }
            }
            Assert.GreaterOrEqual(luxuryId, 0);
            foreach (int tileIndex in realm.coreTiles)
            {
                if (world.tradeCenters.TryGetValue(world.tiles[tileIndex].regionId, out TradeCenter center))
                {
                    center.inventory[luxuryId] = 1000f;
                    center.localDemand[luxuryId] = 1000f;
                    break;
                }
            }

            world.RunDiagnosticDays(1);
            RealmBudgetReport report = world.GetRealmBudgetReport(realm.realmId);

            Assert.Greater(report.income, 0f, "税收入应进入报告");
            Assert.IsTrue(report.lines.Exists(l => l.reason == "tax"), "应有一条 tax 流水线");
            Assert.AreEqual(report.income - report.expense, report.net, 0.01f);
            Assert.AreEqual(realm.treasury, report.treasury, 0.01f);
        }

        [Test]
        public void Expenses_AndWindowFiltering_Work()
        {
            var world = NewWorld();
            RealmData realm = FirstRealm(world);
            Assert.IsNotNull(realm);
            int today = world.currentYear * 365 + world.currentDay;
            TreasuryLedger.Record(realm.realmId, today, -120f, "construction");
            TreasuryLedger.Record(realm.realmId, today - 1000, -500f, "old");

            RealmBudgetReport report = world.GetRealmBudgetReport(realm.realmId, 365);

            Assert.AreEqual(120f, report.expense, 0.01f, "窗口内支出应被统计");
            Assert.IsFalse(report.lines.Exists(l => l.reason == "old"), "窗口外流水应被过滤");
            Assert.AreEqual(-120f, report.net, 0.01f, "净额 = 收入 - 支出");
        }

        [Test]
        public void LedgerPersistence_RestoresEvidenceWithoutSettlingAgain()
        {
            var realm = new RealmData { realmId = 7, treasury = 500f };
            TreasuryLedger.Record(7, 100, 25f, "tax");
            TreasuryLedger.Record(7, 101, -5f, "construction");
            TaxReceiptLedger.Record(7, 100, 3, 53, 2.5f);
            var treasurySaved = TreasuryLedger.CaptureHistory();
            var taxSaved = TaxReceiptLedger.CaptureHistory();
            TreasuryLedger.Record(8, 999, 999f, "other_world");
            TaxReceiptLedger.Record(8, 999, 9, 99, 99f);

            TreasuryLedger.RestoreHistory(treasurySaved);
            TaxReceiptLedger.RestoreHistory(taxSaved);

            var treasury = TreasuryLedger.GetHistory(7, 0);
            var receipts = TaxReceiptLedger.GetHistory(7, 0);
            Assert.AreEqual(2, treasury.Count, "货币收支凭据完整恢复");
            Assert.AreEqual("tax", treasury[0].reason);
            Assert.AreEqual(-5f, treasury[1].amount, 0.001f);
            Assert.AreEqual(1, receipts.Count, "实物税凭据完整恢复");
            Assert.AreEqual(3, receipts[0].regionId);
            Assert.AreEqual(53, receipts[0].goodsId);
            Assert.AreEqual(2.5f, receipts[0].delivered, 0.001f);
            Assert.AreEqual(500f, realm.treasury, 0.001f, "恢复只读凭据不得再次改变国库余额");
            Assert.AreEqual(0, TreasuryLedger.GetHistory(8, 0).Count, "恢复前清除其他世界货币流水");
            Assert.AreEqual(0, TaxReceiptLedger.GetHistory(8, 0).Count, "恢复前清除其他世界实物税流水");

            TreasuryLedger.RestoreHistory(null);
            TaxReceiptLedger.RestoreHistory(null);
            Assert.AreEqual(0, TreasuryLedger.GetHistory(7, 0).Count, "旧档缺货币流水段时恢复空表");
            Assert.AreEqual(0, TaxReceiptLedger.GetHistory(7, 0).Count, "旧档缺实物税段时恢复空表");
        }
    }
}
