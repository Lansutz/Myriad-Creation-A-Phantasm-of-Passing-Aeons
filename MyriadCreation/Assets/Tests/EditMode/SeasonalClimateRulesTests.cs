using System;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.World.Climate;
using NUnit.Framework;
using UnityEngine;

namespace MyriadCreation.Tests.EditMode
{
	public class SeasonalClimateRulesTests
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
			if (_config != null) UnityEngine.Object.DestroyImmediate(_config);
		}

		[Test]
		public void MonthlyTemperatures_PreserveAnnualMean_AndRespectHeatCapacityOrdering()
		{
			float[] inland = SeasonalClimateRules.MonthlyTemperatures(20f, 30f, true, false);
			float[] coast = SeasonalClimateRules.MonthlyTemperatures(20f, 30f, true, true);
			float[] ocean = SeasonalClimateRules.MonthlyTemperatures(20f, 30f, false, false);
			Assert.AreEqual(12, inland.Length);
			float mean = 0f;
			for (int m = 0; m < 12; m++) mean += inland[m] / 12f;
			Assert.AreEqual(20f, mean, 0.01f, "12 月均温均值必须等于年均温");
			Assert.Greater(Range(inland), Range(coast), "内陆年较差应大于海岸");
			Assert.Greater(Range(coast), Range(ocean), "海岸年较差应大于海洋");
			Assert.Greater(inland[6], inland[0], "北半球 7 月应暖于 1 月");
		}

		[Test]
		public void MonthlyPrecipitation_SumsToAnnual_AndFlipsWithHemisphere()
		{
			float[] north = SeasonalClimateRules.MonthlyPrecipitation(1200f, 18f, true, false);
			float sum = 0f;
			for (int m = 0; m < 12; m++) sum += north[m];
			Assert.AreEqual(1200f, sum, 0.5f, "月降水总和应等于年降水");
			Assert.Greater(north[6], north[0], "北半球热带季风 7 月降水应大于 1 月");
			float[] south = SeasonalClimateRules.MonthlyPrecipitation(1200f, -18f, true, false);
			Assert.Less(south[6], south[0], "南半球热带季风 7 月降水应小于 1 月");
		}

		[Test]
		public void GrowingSeason_AndAridityThresholds_AreExact()
		{
			float[] warm = new float[12];
			for (int m = 0; m < 12; m++) warm[m] = 20f;
			Assert.AreEqual(365f, SeasonalClimateRules.GrowingSeasonDays(warm, 365));
			float[] cold = new float[12];
			for (int m = 0; m < 12; m++) cold[m] = 4.9f;
			Assert.AreEqual(0f, SeasonalClimateRules.GrowingSeasonDays(cold, 365));
			Assert.AreEqual(GameEnums.AridityZone.HyperArid, SeasonalClimateRules.ClassifyAridity(0.04f));
			Assert.AreEqual(GameEnums.AridityZone.Arid, SeasonalClimateRules.ClassifyAridity(0.05f));
			Assert.AreEqual(GameEnums.AridityZone.Humid, SeasonalClimateRules.ClassifyAridity(0.65f));
			Assert.AreEqual(0.5f, SeasonalClimateRules.AridityIndex(750f, 30f), 1e-5f);
		}

		[Test]
		public void KoppenClassification_CoversDistinctClimates()
		{
			Assert.AreEqual(31, Enum.GetNames(typeof(GameEnums.KoppenClimate)).Length);
			float[] hot = new float[12];
			float[] wet = new float[12];
			for (int m = 0; m < 12; m++) { hot[m] = 26f; wet[m] = 200f; }
			Assert.AreEqual(GameEnums.KoppenClimate.Af, SeasonalClimateRules.ClassifyKoppen(hot, wet, 5f));
			float[] desertTemps = new float[12];
			float[] desertRain = new float[12];
			for (int m = 0; m < 12; m++) { desertTemps[m] = 30f; desertRain[m] = 10f; }
			Assert.AreEqual(GameEnums.KoppenClimate.BWh, SeasonalClimateRules.ClassifyKoppen(desertTemps, desertRain, 25f));
			float[] iceTemps = new float[12];
			for (int m = 0; m < 12; m++) iceTemps[m] = -20f;
			Assert.AreEqual(GameEnums.KoppenClimate.EF, SeasonalClimateRules.ClassifyKoppen(iceTemps, desertRain, 85f));
		}

		[Test]
		public void Simulator_WritesSeasonalProfile_AndLazilyInitializesLegacyTile()
		{
			TileData[] tiles = CreateTiles();
			PlanetClimateSimulator simulator = new PlanetClimateSimulator(_config, tiles, Width, Height, null);
			simulator.RecalculateAll();
			for (int i = 0; i < tiles.Length; i++)
			{
				Assert.IsTrue(tiles[i].seasonalClimateInitialized, $"地块 {i} 年度重算应写入季节气候画像");
				Assert.GreaterOrEqual(tiles[i].growingSeasonDays, 0f);
				Assert.LessOrEqual(tiles[i].growingSeasonDays, 365f);
				Assert.GreaterOrEqual(tiles[i].aridityIndex, 0f);
			}

			const int legacy = 5;
			float annualTemp = tiles[legacy].annualTemp;
			float annualPrecip = tiles[legacy].annualPrecipMm;
			tiles[legacy].seasonalClimateInitialized = false;
			simulator.UpdateForSeason(1);
			Assert.IsTrue(tiles[legacy].seasonalClimateInitialized, "旧档/未初始化地块换季时应惰性补齐");
			Assert.AreEqual(annualTemp, tiles[legacy].annualTemp, 0f, "换季懒补齐不得改写年均温");
			Assert.AreEqual(annualPrecip, tiles[legacy].annualPrecipMm, 0f, "换季懒补齐不得改写年降水");
			Assert.GreaterOrEqual(tiles[legacy].seasonalPrecipMm, 0f);
			Assert.GreaterOrEqual(tiles[legacy].seasonalAridityIndex, 0f);
		}

		private static float Range(float[] values)
		{
			float lo = values[0], hi = values[0];
			for (int i = 1; i < values.Length; i++)
			{
				if (values[i] < lo) lo = values[i];
				if (values[i] > hi) hi = values[i];
			}
			return hi - lo;
		}

		private static TileData[] CreateTiles()
		{
			var tiles = new TileData[Width * Height];
			for (int i = 0; i < tiles.Length; i++)
			{
				tiles[i] = new TileData
				{
					tileIndex = i,
					exists = true,
					isLand = true,
					isCoast = false,
					elevation01 = 0.1f + (i % 3) * 0.05f,
					waterAdjacentWeight = 0.2f,
					slopeDegree = 8f,
					provinceId = -1,
					ownerRealmId = -1,
					occupyingRealmId = -1
				};
			}
			return tiles;
		}
	}
}
