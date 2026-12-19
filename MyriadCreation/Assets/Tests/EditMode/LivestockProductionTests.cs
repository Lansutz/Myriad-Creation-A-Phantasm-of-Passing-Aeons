using System.Collections.Generic;
using NUnit.Framework;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.ContentHost;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.Units;
using UnityEngine;

namespace MyriadCreation.Tests.EditMode
{
/// <summary>D199：真实牧场、区域饲料、牛羊生命周期、屠宰与装运守恒。</summary>
public class LivestockProductionTests
{
	[OneTimeSetUp]
	public void OneTimeSetUp() => ContentRegistry.Initialize();

	private static TileData Land(int realmId = 1)
	{
		return new TileData
		{
			exists = true, isLand = true, passable = true, regionId = 0,
			ownerRealmId = realmId, buildingLevels = new int[6],
			populationBlocks = new List<PopulationBlock>(), stability = 50f, order = 50f
		};
	}

	private static Dictionary<int, GoodsDef> Goods()
	{
		return new Dictionary<int, GoodsDef>
		{
			[0] = new GoodsDef { goodsId = 0, category = GameEnums.GoodsCategory.Crop, edible = true, nutrition = 1f },
			[1] = new GoodsDef { goodsId = 1, category = GameEnums.GoodsCategory.Food, edible = true, nutrition = 1f, hasShelfLife = true, shelfLifeDays = 14f },
			[21] = new GoodsDef { goodsId = 21, category = GameEnums.GoodsCategory.Livestock, isLiving = true, canBeSlaughtered = true, slaughterGoodsId = 1 },
			[22] = new GoodsDef { goodsId = 22, category = GameEnums.GoodsCategory.Livestock, isLiving = true, canBeSlaughtered = true, slaughterGoodsId = 1 }
		};
	}

	private static EconomyManager Economy(TileData[] tiles, TradeCenter center,
		out BuildingSystem buildings, out InnovationTree innovations)
	{
		var centers = new Dictionary<int, TradeCenter> { [0] = center };
		var economy = new EconomyManager(tiles, centers, Goods(), new CurrencySystem(), new TaxSystem());
		buildings = new BuildingSystem(tiles);
		innovations = new InnovationTree();
		Assert.IsTrue(innovations.GrantInnovation(1, LivestockProduction.PastureManagementInnovationId));
		Assert.IsTrue(innovations.GrantInnovation(1, LivestockProduction.CattleDomesticationInnovationId));
		Assert.IsTrue(innovations.GrantInnovation(1, LivestockProduction.SheepDomesticationInnovationId));
		economy.Buildings = buildings;
		economy.Innovations = innovations;
		buildings.Innovations = innovations;
		return economy;
	}

	private static void CompletePasture(BuildingSystem buildings, int tileIndex = 0, bool complete = true)
	{
		buildings.RestoreBuildings(new[]
		{
			new ActiveBuilding
			{
				buildingId = LivestockProduction.PastureBuildingId, tileIndex = tileIndex,
				realmId = 1, isComplete = complete, constructionDays = 15,
				remainingDays = complete ? 0 : 15
			}
		});
	}

	[Test]
	public void Pasture_RequiresCompletedLandCurrentRealmAndSpeciesInnovation()
	{
		TileData[] tiles = new TileData[16];
		tiles[0] = Land();
		TradeCenter center = new TradeCenter { regionId = 0 };
		Economy(tiles, center, out BuildingSystem buildings, out InnovationTree innovations);

		Assert.AreEqual(0f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 21));
		CompletePasture(buildings, complete: false);
		Assert.AreEqual(0f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 21));
		CompletePasture(buildings);
		Assert.AreEqual(100f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 21));
		Assert.AreEqual(100f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 22));
		Assert.AreEqual(0f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 20), "马不在首批繁育物种中");
		Assert.AreEqual(0f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 21, 2), "其他政权不能借用该牧场");

		tiles[0].ownerRealmId = 2;
		Assert.AreEqual(0f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 21));
		tiles[0].ownerRealmId = 1;
		tiles[0].isLand = false;
		Assert.AreEqual(0f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 21));
	}

	[Test]
	public void Pasture_ConstructionUsesInnovationLandAndRealCompletion()
	{
		TileData[] tiles = new TileData[16];
		tiles[0] = Land();
		TradeCenter center = new TradeCenter { regionId = 0 };
		Economy(tiles, center, out BuildingSystem buildings, out InnovationTree innovations);
		RealmData realm = new RealmData { realmId = 1, treasury = 1000f };

		Assert.IsTrue(buildings.CanBuildBuilding(0, LivestockProduction.PastureBuildingId, 1, realm));
		Assert.IsTrue(buildings.BuildBuilding(0, LivestockProduction.PastureBuildingId, 1, realm));
		Assert.AreEqual(0f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 21));
		for (int i = 0; i < 15; i++) buildings.DailyTick();
		Assert.AreEqual(100f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 21));

		tiles[1] = Land();
		tiles[1].isLand = false;
		Assert.IsFalse(buildings.CanBuildBuilding(1, LivestockProduction.PastureBuildingId, 1, realm));
		TileData[] noGateTiles = new TileData[1];
		noGateTiles[0] = Land();
		BuildingSystem noGate = new BuildingSystem(noGateTiles) { Innovations = new InnovationTree() };
		Assert.IsFalse(noGate.CanBuildBuilding(0, LivestockProduction.PastureBuildingId, 1, realm));
	}

	[Test]
	public void ProcessRegion_SharesRealFeedAndConservesDeathsAndBirths()
	{
		TradeCenter center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
		center.inventory[0] = 100f;
		center.inventory[21] = 10f;
		center.inventory[22] = 10f;
		float before = center.GetTotalInventory();
		float born = LivestockProduction.ProcessRegion(center, 100f, 100f, 1f,
			out float feed, out float deaths);

		Assert.AreEqual(0.3f, feed, 0.0001f);
		Assert.Greater(born, 0f);
		Assert.Greater(deaths, 0f);
		Assert.AreEqual(before - feed - deaths + born, center.GetTotalInventory(), 0.0001f);
		Assert.AreEqual(99.7f, center.inventory[0], 0.0001f);

		float cattleBefore = center.inventory[21];
		float feedBefore = center.inventory[0];
		Assert.AreEqual(0f, LivestockProduction.ProcessRegion(center, 100f, 100f, 0f, out feed, out deaths));
		Assert.AreEqual(0f, feed);
		Assert.AreEqual(0f, deaths);
		Assert.AreEqual(cattleBefore, center.inventory[21]);
		Assert.AreEqual(feedBefore, center.inventory[0]);
	}

	[Test]
	public void ProcessRegion_NoFeedMeansNoBirthsAndSingleAnimalDoesNotReproduce()
	{
		TradeCenter center = new TradeCenter { regionId = 0 };
		center.inventory[21] = 10f;
		float born = LivestockProduction.ProcessRegion(center, 100f, 0f, 1f,
			out float feed, out float deaths);
		Assert.AreEqual(0f, born);
		Assert.AreEqual(0f, feed);
		float expected = 10f * Mathf.Pow(1f - LivestockProduction.NaturalDeathRatePerDay, 1f)
			* Mathf.Pow(1f - LivestockProduction.StarvationDeathRatePerDay, 1f);
		Assert.AreEqual(expected, center.inventory[21], 0.0001f);
		Assert.AreEqual(10f - expected, deaths, 0.0001f);

		center.inventory[21] = 1f;
		center.inventory[0] = 10f;
		born = LivestockProduction.ProcessRegion(center, 100f, 0f, 1f, out feed, out deaths);
		Assert.AreEqual(0f, born, "单头存栏不能凭空繁育");
		Assert.Greater(feed, 0f);
	}

	[Test]
	public void ProcessRegion_OverCapacityStockIsNotDeletedAndBirthsStayWithinCapacity()
	{
		TradeCenter center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
		center.inventory[21] = 150f;
		center.inventory[0] = 100f;
		float born = LivestockProduction.ProcessRegion(center, 100f, 0f, 1f,
			out float feed, out float deaths);
		Assert.AreEqual(0f, born, "既有总存栏已超容量时不继续新增");
		Assert.AreEqual(2f, feed, 0.0001f, "只饲养一百头管理存栏");
		Assert.AreEqual(150f - deaths, center.inventory[21], 0.0001f);
		Assert.Less(deaths, 50f, "超容量的五十头未参与管理死亡");

		TradeCenter full = new TradeCenter
		{
			regionId = 0, useFacilityStorage = true,
			goodsStorageCapacity = 10f, foodStorageCapacity = 100f
		};
		full.inventory[21] = 10f;
		full.inventory[0] = 100f;
		born = LivestockProduction.ProcessRegion(full, 100f, 0f, 1f, out _, out _);
		Assert.GreaterOrEqual(born, 0f);
		Assert.LessOrEqual(full.inventory[21], 10f + 0.0001f, "普通货物仓余量限制实际新生入库");
	}

	[Test]
	public void Slaughter_AtomicCapacityRollbackAndRealmGate()
	{
		TileData[] tiles = new TileData[16];
		tiles[0] = Land();
		TradeCenter center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
		center.inventory[21] = 5f;
		EconomyManager economy = Economy(tiles, center, out BuildingSystem buildings, out _);
		CompletePasture(buildings);

		Assert.IsFalse(economy.TrySlaughterLivestock(0, 2, 21, 2, out float meat));
		Assert.AreEqual(0f, meat);
		Assert.AreEqual(5f, center.inventory[21]);
		Assert.IsTrue(economy.TrySlaughterLivestock(0, 1, 21, 2, out meat));
		Assert.AreEqual(2f, meat);
		Assert.AreEqual(3f, center.inventory[21]);
		Assert.AreEqual(2f, center.inventory[1]);

		TradeCenter full = new TradeCenter
		{
			regionId = 0, useFacilityStorage = true,
			goodsStorageCapacity = 10f, foodStorageCapacity = 0f
		};
		full.inventory[21] = 5f;
		Assert.IsFalse(LivestockProduction.TrySlaughter(full, Goods(), 21, 2, out meat));
		Assert.AreEqual(0f, meat);
		Assert.AreEqual(5f, full.inventory[21]);
		Assert.IsFalse(full.inventory.ContainsKey(1), "失败不能留下部分肉类或零量新账目");

		Dictionary<int, GoodsDef> missingMeat = Goods();
		missingMeat.Remove(1);
		Assert.IsFalse(LivestockProduction.TrySlaughter(center, missingMeat, 21, 1, out meat),
			"模组产物货号必须真实注册");
		Assert.AreEqual(0f, meat);
	}

	[Test]
	public void RegionalLoading_TransfersSameCattleStockWithoutCargoCopy()
	{
		TradeCenter center = new TradeCenter { regionId = 0 };
		center.inventory[21] = 3f;
		center.inventory[22] = 4f;
		TransportUnit unit = new TransportUnit();
		Assert.IsTrue(unit.TryLoadAnimalFromRegion(center, 21, 2));
		Assert.AreEqual(1f, center.inventory[21]);
		Assert.AreEqual(2, unit.animals.Count);
		Assert.AreEqual(0f, unit.GetCargoAmount(21));
		Assert.IsFalse(unit.TryLoadAnimalFromRegion(center, 21, 2));
		Assert.IsFalse(unit.TryLoadAnimalFromRegion(center, 22, 1), "羊不是既有驮畜映射");
		Assert.AreEqual(1f, center.inventory[21]);
		Assert.AreEqual(4f, center.inventory[22]);
		Assert.AreEqual(2, unit.animals.Count);
	}

	[Test]
	public void DailyTick_PeopleEatBeforeManagedLivestock()
	{
		TileData[] tiles = new TileData[16];
		tiles[0] = Land();
		tiles[0].populationBlocks.Add(new PopulationBlock { count = 100f, socialClass = GameEnums.SocialClass.Peasant });
		TradeCenter center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
		center.inventory[0] = 1f;
		center.inventory[21] = 10f;
		EconomyManager economy = Economy(tiles, center, out BuildingSystem buildings, out _);
		CompletePasture(buildings);

		economy.DailyTick();
		float expected = 10f * (1f - LivestockProduction.NaturalDeathRatePerDay)
			* (1f - LivestockProduction.StarvationDeathRatePerDay);
		Assert.AreEqual(expected, center.inventory[21], 0.0001f);
		Assert.AreEqual(0f, center.inventory.GetValueOrDefault(0, 0f));
	}
}
}
