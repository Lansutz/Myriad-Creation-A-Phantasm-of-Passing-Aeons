using System.Collections.Generic;
using NUnit.Framework;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Content.Modding;
using MyriadCreation.Simulation.ContentHost;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.World.Settlement;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>配方门禁：需科技/设施时，缺了不能合成；旧三参调用不被误锁。</summary>
    public class RecipeGateTests
    {
        private InnovationTree _tree;
        private SettlementMarket _market;

        [SetUp]
        public void Setup()
        {
            ContentRegistry.Reset();
            ContentRegistry.Initialize();
            _tree = new InnovationTree();
            _market = new SettlementMarket(100f);
            _market.inventory[50] = 10f; // 铁矿
        }

        private void Complete(int id)
        {
            var def = _tree.GetInnovation(id);
            Assert.IsNotNull(def, "革新 " + id + " 不存在");
            foreach (int pre in def.GetPrerequisiteIds())
                if (!_tree.HasInnovation(1, pre)) Complete(pre);
            Assert.IsTrue(_tree.StartResearch(1, id), "应可开始 " + id);
            _tree.DailyTick(1, 100000f);
            Assert.IsTrue(_tree.HasInnovation(1, id));
        }

        [Test]
        public void IronRecipe_BlockedUntil202()
        {
            Assert.IsFalse(SettlementProduction.TryCraft(_market, 52, out _, _tree, 1, null),
                "未掌握块炼铁时不能炼铁");
            Complete(202);
            Assert.IsFalse(SettlementProduction.TryCraft(_market, 52, out _, _tree, 1, null),
                "掌握革新但没有真实铁匠铺时仍不能炼铁");
            Assert.IsTrue(SettlementProduction.TryCraft(_market, 52, out float produced, _tree, 1, _ => true));
            Assert.AreEqual(1f, produced, 0.001f);
        }

        [Test]
        public void FarmTools_UseRealMaterialsInnovationAndSmithy()
        {
            Assert.IsTrue(RecipeCatalog.TryGet(AgricultureProductionFactors.FarmToolsGoodsId, out var recipe));
            Assert.AreEqual("forge_farm_tools", recipe.recipeId);
            Assert.AreEqual(921, recipe.requiredInnovation);
            Assert.AreEqual(200, recipe.requiredBuilding);
            _market.inventory[52] = 2f;
            _market.inventory[31] = 3f;
            Assert.IsFalse(SettlementProduction.TryCraft(_market, 72, out _, _tree, 1, _ => true),
                "未掌握犁耕时不能把材料直接变成铁农具");
            Complete(921);
            Assert.IsFalse(SettlementProduction.TryCraft(_market, 72, out _, _tree, 1, null),
                "没有真实铁匠铺时不能生产铁农具");
            Assert.IsTrue(SettlementProduction.TryCraft(_market, 72, out float produced,
                _tree, 1, id => id == 200));
            Assert.AreEqual(1f, produced, 0.001f);
            Assert.AreEqual(1.6f, _market.GetStock(52), 0.001f, "铁料按配方真实扣除");
            Assert.AreEqual(2.4f, _market.GetStock(31), 0.001f, "加工木材按配方真实扣除");
            Assert.AreEqual(1f, _market.GetStock(72), 0.001f, "农具进入既有聚落实货库存");
        }

        [Test]
        public void ChemicalFertilizer_UsesRealPhosphateLimeInnovationAndKiln()
        {
            Assert.IsTrue(RecipeCatalog.TryGet(AgricultureProductionFactors.ChemicalFertilizerGoodsId, out var recipe));
            Assert.AreEqual("process_chemical_fertilizer", recipe.recipeId);
            Assert.AreEqual(AgricultureProductionFactors.ChemicalFertilizerInnovationId, recipe.requiredInnovation);
            Assert.AreEqual(203, recipe.requiredBuilding);
            Assert.AreEqual(9, (int)recipe.process);
            _market.inventory[AgricultureProductionFactors.PhosphateRockGoodsId] = 2f;
            _market.inventory[142] = 1f;
            Assert.IsFalse(SettlementProduction.TryCraft(_market,
                AgricultureProductionFactors.ChemicalFertilizerGoodsId, out _, _tree, 1, _ => true),
                "未掌握化学肥料时不能把矿物直接变成化肥");
            Complete(AgricultureProductionFactors.ChemicalFertilizerInnovationId);
            Assert.IsTrue(_tree.IsUnlockGranted(1, InnovationUnlockKind.Recipe,
                AgricultureProductionFactors.ChemicalFertilizerGoodsId), "革新必须解析真实化肥配方引用");
            Assert.IsFalse(SettlementProduction.TryCraft(_market,
                AgricultureProductionFactors.ChemicalFertilizerGoodsId, out _, _tree, 1, null),
                "没有真实窑炉时不能生产化肥");
            Assert.AreEqual(2f, _market.GetStock(AgricultureProductionFactors.PhosphateRockGoodsId), 0.001f,
                "建筑门禁失败不得扣磷矿");
            Assert.AreEqual(1f, _market.GetStock(142), 0.001f, "建筑门禁失败不得扣石灰");
            Assert.IsTrue(SettlementProduction.TryCraft(_market,
                AgricultureProductionFactors.ChemicalFertilizerGoodsId, out float produced,
                _tree, 1, id => id == 203));
            Assert.AreEqual(1f, produced, 0.001f);
            Assert.AreEqual(1f, _market.GetStock(AgricultureProductionFactors.PhosphateRockGoodsId), 0.001f,
                "磷矿按配方真实扣除");
            Assert.AreEqual(0.75f, _market.GetStock(142), 0.001f, "石灰按配方真实扣除");
            Assert.AreEqual(1f, _market.GetStock(AgricultureProductionFactors.ChemicalFertilizerGoodsId), 0.001f,
                "化肥进入既有聚落实货库存");
        }

        [Test]
        public void WaterMillRecipes_UseStableIdsRealMillInnovationAndRiver()
        {
            Assert.IsTrue(RecipeCatalog.TryGet(100, out GoodsRecipe legacyFirst));
            Assert.AreEqual("mill_wheat", legacyFirst.recipeId, "旧产物 id 查询仍返回手工基础配方");
            Assert.AreEqual(0, legacyFirst.requiredInnovation);
            Assert.AreEqual(0, legacyFirst.requiredBuilding);
            Assert.IsFalse(legacyFirst.requiresRiver);
            Assert.IsTrue(RecipeCatalog.TryGet("watermill_wheat", out GoodsRecipe waterWheat));
            Assert.IsTrue(RecipeCatalog.TryGet("watermill_rice", out GoodsRecipe waterRice));
            Assert.AreEqual(106, waterWheat.requiredInnovation);
            Assert.AreEqual(103, waterWheat.requiredBuilding);
            Assert.AreEqual(10, waterWheat.priority);
            Assert.IsTrue(waterWheat.requiresRiver);
            Assert.AreEqual(2f, waterWheat.outputAmount, 0.001f);
            Assert.AreEqual(106, waterRice.requiredInnovation);
            Assert.AreEqual(103, waterRice.requiredBuilding);
            Assert.IsTrue(waterRice.requiresRiver);

            _market.inventory[0] = 2f;
            Assert.IsFalse(SettlementProduction.TryCraft(_market, "watermill_wheat", out _,
                _tree, 1, id => id == 103, hasRiver: true), "缺水力磨粉革新时不得扣小麦");
            Assert.AreEqual(2f, _market.GetStock(0), 0.001f);
            Assert.IsTrue(SettlementProduction.TryCraft(_market, "mill_wheat", out float handProduced,
                _tree, 1, null), "同货号水磨解锁引用不得锁死手工磨面");
            Assert.AreEqual(1f, handProduced, 0.001f);
            Assert.AreEqual(1f, _market.GetStock(0), 0.001f);

            Complete(106);
            Assert.IsTrue(_tree.IsUnlockGranted(1, InnovationUnlockKind.Recipe, "watermill_wheat"));
            Assert.IsTrue(_tree.IsUnlockGranted(1, InnovationUnlockKind.Recipe, "watermill_rice"));
            Assert.IsFalse(SettlementProduction.TryCraft(_market, "watermill_wheat", out _,
                _tree, 1, null, hasRiver: true), "没有真实磨坊时不得生产");
            Assert.IsFalse(SettlementProduction.TryCraft(_market, "watermill_wheat", out _,
                _tree, 1, id => id == 103, hasRiver: false), "没有真实河流时不得生产");
            Assert.AreEqual(1f, _market.GetStock(0), 0.001f, "门禁失败不得部分扣料");
            Assert.IsTrue(SettlementProduction.TryCraft(_market, "watermill_wheat", out float waterProduced,
                _tree, 1, id => id == 103, hasRiver: true));
            Assert.AreEqual(2f, waterProduced, 0.001f);
            Assert.AreEqual(0f, _market.GetStock(0), 0.001f);
            Assert.AreEqual(3f, _market.GetStock(100), 0.001f, "手工与水磨各自只入账一次");

            _market.inventory[10] = 1f;
            Assert.IsTrue(SettlementProduction.TryCraft(_market, "watermill_rice", out float riceProduced,
                _tree, 1, id => id == 103, hasRiver: true));
            Assert.AreEqual(2f, riceProduced, 0.001f);
            Assert.AreEqual(0f, _market.GetStock(10), 0.001f);
            Assert.AreEqual(2f, _market.GetStock(101), 0.001f);

            var legacyMarket = new SettlementMarket(20f);
            legacyMarket.inventory[0] = 1f;
            Assert.IsTrue(SettlementProduction.TryCraft(legacyMarket, 100, out float legacyProduced,
                _tree, 1, id => id == 103));
            Assert.AreEqual(1f, legacyProduced, 0.001f, "旧产物 id 重载仍执行首条手工配方");
        }

        [Test]
        public void OldThreeArgOverload_StillWorks()
        {
            Assert.IsTrue(SettlementProduction.TryCraft(_market, 52, out var produced));
            Assert.AreEqual(1f, produced, 0.001f);
        }

        [Test]
        public void RequiredBuilding_CanBlock()
        {
            Complete(202);
            Assert.IsFalse(SettlementProduction.TryCraft(_market, 52, out _, _tree, 1, null),
                "缺少建筑查询不得被当成建筑已经满足");
            Assert.IsFalse(SettlementProduction.TryCraft(_market, 52, out _, _tree, 1, id => false),
                "设施不满足应阻断");
            Assert.AreEqual(10f, _market.GetStock(50), 0.001f, "被建筑门禁拒绝时不消耗真实铁矿");
        }
    }
}
