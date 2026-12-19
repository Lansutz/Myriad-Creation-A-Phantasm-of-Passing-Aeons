using System.Collections.Generic;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.WorldState;
using MyriadCreation.World.Biome;
using MyriadCreation.World.Climate;
using MyriadCreation.World.Terrain;
using NUnit.Framework;
using UnityEngine;

namespace MyriadCreation.Tests.EditMode
{
public class AnnualClimateConsistencyTests
{
	private const int Width = 4;
	private const int Height = 4;
	private WorldConfig _config;

	[SetUp]
	public void SetUp()
	{
		_config = WorldConfig.CreateRuntimeInstance();
	}

	[TearDown]
	public void TearDown()
	{
		if (_config != null) Object.DestroyImmediate(_config);
	}

	[Test]
	public void SeasonalUpdates_PreserveAnnualClimateBiomeFertilityAndNpp()
	{
		TileData[] tiles = CreateTiles();
		PlanetClimateSimulator simulator = CreateSimulator(tiles);
		simulator.RecalculateAll();
		TileData[] annual = (TileData[])tiles.Clone();

		foreach (int season in new[] { 1, 2, 3, 0 })
		{
			simulator.UpdateForSeason(season);
			for (int i = 0; i < tiles.Length; i++)
			{
				Assert.AreEqual(annual[i].annualTemp, tiles[i].annualTemp, 0f, $"换季不得改写地块 {i} 年均温");
				Assert.AreEqual(annual[i].annualPrecipMm, tiles[i].annualPrecipMm, 0f, $"换季不得改写地块 {i} 年降水");
				Assert.AreEqual(annual[i].climateZone, tiles[i].climateZone, $"换季不得改写地块 {i} 气候带");
				Assert.AreEqual(annual[i].biome, tiles[i].biome, $"换季不得改写地块 {i} 群系");
				Assert.AreEqual(annual[i].fertility, tiles[i].fertility, 0f, $"换季不得改写地块 {i} 肥力");
				Assert.AreEqual(annual[i].npp, tiles[i].npp, 0f, $"换季不得改写地块 {i} NPP");
				Assert.AreEqual(annual[i].nppInitialized, tiles[i].nppInitialized, $"换季不得改写地块 {i} NPP 初始化状态");
				Assert.AreEqual(annual[i].accumulatedTemp, tiles[i].accumulatedTemp, 0f, $"换季不得改写地块 {i} 年积温");
				Assert.AreEqual(annual[i].frostFreeDays, tiles[i].frostFreeDays, 0f, $"换季不得改写地块 {i} 年无霜期");
				Assert.GreaterOrEqual(tiles[i].airHumidityPct, 0f);
				Assert.LessOrEqual(tiles[i].airHumidityPct, 100f);
				Assert.GreaterOrEqual(tiles[i].soilHumidityPct, 0f);
				Assert.LessOrEqual(tiles[i].soilHumidityPct, 100f);
			}
		}
	}

	[Test]
	public void AnnualRecalculation_UsesSharedTemperatureHoldridgeFertilityAndNpp()
	{
		TileData[] tiles = CreateTiles();
		PlanetClimateSimulator simulator = CreateSimulator(tiles);
		const int index = 6;
		tiles[index].slopeDegree = 28f;
		simulator.RecalculateAll();
		AssertAnnualDerivation(tiles, index);

		float lowlandTemperature = tiles[index].annualTemp;
		tiles[index].elevation01 = 0.8f;
		simulator.RecalculateDirty(new HashSet<int> { index });
		Assert.Less(tiles[index].annualTemp, lowlandTemperature, "相对高程上升必须降低年均温");
		AssertAnnualDerivation(tiles, index);
	}

	[Test]
	public void DirtyRecalculation_DoesNotOverwriteCleanTileAnnualState()
	{
		TileData[] tiles = CreateTiles();
		PlanetClimateSimulator simulator = CreateSimulator(tiles);
		simulator.RecalculateAll();
		const int dirty = 6;
		const int clean = 7;
		TileData cleanSentinel = tiles[clean];
		cleanSentinel.annualTemp = 1234.5f;
		cleanSentinel.annualPrecipMm = 777.5f;
		cleanSentinel.biome = GameEnums.BiomeType.TemperateGrassland;
		cleanSentinel.fertility = 0.5f;
		cleanSentinel.npp = 0.25f;
		cleanSentinel.nppInitialized = false;
		tiles[clean] = cleanSentinel;

		tiles[dirty].elevation01 = 0.75f;
		simulator.RecalculateDirty(new HashSet<int> { dirty });
		Assert.AreEqual(1234.5f, tiles[clean].annualTemp, 0f);
		Assert.AreEqual(777.5f, tiles[clean].annualPrecipMm, 0f);
		Assert.AreEqual(GameEnums.BiomeType.TemperateGrassland, tiles[clean].biome);
		Assert.AreEqual(0.5f, tiles[clean].fertility, 0f);
		Assert.AreEqual(0.25f, tiles[clean].npp, 0f);
		Assert.IsFalse(tiles[clean].nppInitialized, "未标脏地块的初始化状态不得被改写");
	}

	[Test]
	public void WorldMapClimateEntries_NotifyOnlyAfterActualRecalculation()
	{
		TileData[] tiles = CreateTiles();
		PlanetClimateSimulator simulator = CreateSimulator(tiles);
		var seaLand = new SeaLandGenerator(_config, tiles, Width, Height, 42);
		var worldMap = new WorldMapSimulationSystem(seaLand, simulator);
		int notifications = 0;
		worldMap.ClimateRecalculated = () => notifications++;

		worldMap.RecalculateAll();
		Assert.AreEqual(1, notifications, "全量气候重算完成后通知一次");
		worldMap.RecalculateDirty();
		Assert.AreEqual(1, notifications, "没有气候脏块时不得误通知");
		worldMap.MarkClimateDirty(6);
		worldMap.RecalculateDirty();
		Assert.AreEqual(2, notifications, "增量气候重算完成后通知一次");
		Assert.IsTrue(tiles[6].nppInitialized);
	}

	[Test]
	public void TerrainGeneratorDelegatesSharedAnnualModel()
	{
		float expected = AnnualClimateModel.ComputeBaseTemperature(35f, 0.4f, true, false, 2f);
		Assert.AreEqual(expected,
			PlanetTerrainGenerator.ComputeBaseAnnualTemperature(35f, 0.4f, true, false, 2f), 0f);
		Assert.AreEqual(AnnualClimateModel.ClassifyClimateZone(12f, 300f),
			PlanetTerrainGenerator.ClassifyClimateZone(12f, 300f));
	}

	private PlanetClimateSimulator CreateSimulator(TileData[] tiles)
	{
		return new PlanetClimateSimulator(_config, tiles, Width, Height, null)
		{
			ResolveGlobalTemperatureOffset = () => 2f,
			ConfigureCirculation = gcm =>
			{
				gcm.MonsoonStrength = 0.8f;
				gcm.OrographicPrecipFactor = 800f;
				gcm.RainShadowFactor = 0.3f;
			}
		};
	}

	private void AssertAnnualDerivation(TileData[] tiles, int index)
	{
		TileData tile = tiles[index];
		float maxLatitude = _config.planetMaxLat;
		float latitude = maxLatitude - (float)(index / Width) / Height * (maxLatitude * 2f);
		float expectedTemperature = AnnualClimateModel.ComputeBaseTemperature(
			latitude, tile.elevation01, tile.isLand, tile.isCoast, 2f);
		Assert.AreEqual(expectedTemperature, tile.annualTemp, 1e-4f, "年度温度必须使用共享 AnnualClimateModel");
		Assert.AreEqual(AnnualClimateModel.ClassifyClimateZone(tile.annualTemp, tile.annualPrecipMm),
			tile.climateZone, "气候带必须来自共享分类器");
		GameEnums.BiomeType expectedBiome = HoldridgeBiomeClassifier.Classify(
			tile.annualTemp, tile.annualPrecipMm, tile.elevation01, tile.isLand, tile.isCoast,
			tile.isRiver, tile.slopeDegree, Mathf.Abs(latitude));
		Assert.AreEqual(expectedBiome, tile.biome, "群系必须来自 Holdridge");
		float expectedFertility = HoldridgeBiomeClassifier.CalculateFertility(
			tile.annualTemp, tile.annualPrecipMm, tile.elevation01, tile.slopeDegree, tile.biome);
		Assert.AreEqual(expectedFertility, tile.fertility, 1e-5f, "肥力必须与年度气候和群系同源");
		Assert.AreEqual(EcologyModel.ComputeNpp(tile.annualTemp, tile.annualPrecipMm), tile.npp, 1e-5f);
		Assert.IsTrue(tile.nppInitialized, "年度气候写入 NPP 后必须显式标记已初始化");
	}

	private static TileData[] CreateTiles()
	{
		var tiles = new TileData[Width * Height];
		for (int i = 0; i < tiles.Length; i++)
		{
			bool isLand = i % 5 != 0;
			tiles[i] = new TileData
			{
				tileIndex = i,
				exists = true,
				isLand = isLand,
				isCoast = i % 4 == 0,
				elevation01 = isLand ? 0.1f + (i % 3) * 0.05f : -0.2f,
				waterAdjacentWeight = i % 4 == 0 ? 0.7f : 0.2f,
				slopeDegree = 8f,
				fertility = 0.5f,
				provinceId = -1,
				ownerRealmId = -1,
				occupyingRealmId = -1
			};
		}
		return tiles;
	}
}
}
