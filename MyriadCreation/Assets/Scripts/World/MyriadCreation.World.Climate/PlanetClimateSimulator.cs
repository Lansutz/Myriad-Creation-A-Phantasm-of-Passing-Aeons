using System;
using System.Collections.Generic;
using MyriadCreation.Core.Data;
using MyriadCreation.World.Biome;
using MyriadCreation.World.Terrain;
using UnityEngine;

namespace MyriadCreation.World.Climate
{
/// <summary>
/// 统一的年度／季节气候入口。年度基准由 AnnualClimateModel 与 AtmosphericCirculation 计算；
/// 只有年度重算可以改写 annual 字段、群系、肥力和 NPP，换季只更新当季湿度派生状态。
/// </summary>
public class PlanetClimateSimulator
{
	private readonly WorldConfig _config;
	private readonly TileData[] _tiles;
	private readonly int _width;
	private readonly int _height;
	private AtmosphericCirculation _circulation;

	// D265：12 个月气候画像复用缓冲（年度/换季重算顺序执行，不产生每地块数组分配）。
	private readonly float[] _monthlyTempBuffer = new float[SeasonalClimateRules.Months];
	private readonly float[] _monthlyPrecipBuffer = new float[SeasonalClimateRules.Months];

	/// <summary>世界历法（自转／公转）；为空时按地球基准。</summary>
	public MyriadCreation.Core.Data.GameCalendar Calendar;

	/// <summary>由 GameWorld 注入当前 GenConfig 的环流参数，避免 World 依赖 Simulation。</summary>
	public Action<AtmosphericCirculation> ConfigureCirculation { get; set; }

	/// <summary>由 GameWorld 注入当前生成配置的全局温度偏移。</summary>
	public Func<float> ResolveGlobalTemperatureOffset { get; set; }

	public PlanetClimateSimulator(WorldConfig config, TileData[] tiles, int width, int height, SeaLandGenerator seaLand)
	{
		_config = config;
		_tiles = tiles ?? throw new ArgumentNullException(nameof(tiles));
		_width = width;
		_height = height;
	}

	public void RecalculateAll()
	{
		RecalculateAnnual(null);
	}

	public void RecalculateDirty(HashSet<int> dirtyIndices)
	{
		if (dirtyIndices == null || dirtyIndices.Count == 0) return;
		RecalculateAnnual(dirtyIndices);
	}

	public void UpdateForSeason(int season)
	{
		if (_tiles.Length == 0) return;
		// 换季必须以当前年度基准为输入，不得用另一套温度或丢失全局温度偏移重新推导。
		BuildTerrainArrays(out float[] elevation, out bool[] isLand, out float[] temperature,
			new HashSet<int>(), 0f);
		RunCirculation(elevation, isLand, temperature, true, season);
		GameCalendar cal = Calendar;
		int daysPerYear = cal != null ? Math.Max(1, cal.daysPerYear) : 365;
		int seasons = cal != null ? Math.Max(1, cal.seasons) : 4;
		int daysPerSeason = cal != null ? cal.DaysPerSeason : 91;
		float dayFraction = ((season + 0.5f) / seasons);
		dayFraction = dayFraction - (float)Math.Floor(dayFraction);
		float stepDays = Math.Max(1, daysPerSeason);
		for (int i = 0; i < _tiles.Length; i++)
		{
			if (_tiles[i].exists)
			{
				ApplySeasonalHumidity(i);
				// D263：季节温度/积雪/河湖海封冻（EU5 式冬季封冻；由年温+季节振幅+水体类型决定）。
				ApplySeasonalCryosphere(i, dayFraction, stepDays);
				// D265：当季降水/干旱指数与旧档惰性季节气候画像。
				ApplySeasonalClimate(i);
			}
		}
	}

	private void RecalculateAnnual(HashSet<int> dirtyIndices)
	{
		if (_tiles.Length == 0) return;
		float globalTempOffset = ResolveGlobalTemperatureOffset?.Invoke() ?? 0f;
		BuildTerrainArrays(out float[] elevation, out bool[] isLand, out float[] temperature,
			dirtyIndices, globalTempOffset);
		RunCirculation(elevation, isLand, temperature, false, 0);
		if (dirtyIndices == null)
		{
			for (int i = 0; i < _tiles.Length; i++)
			{
				if (_tiles[i].exists) ApplyAnnualClimate(i, temperature[i]);
			}
			return;
		}
		foreach (int index in dirtyIndices)
		{
			if (index >= 0 && index < _tiles.Length && _tiles[index].exists)
				ApplyAnnualClimate(index, temperature[index]);
		}
	}

	private void BuildTerrainArrays(out float[] elevation, out bool[] isLand, out float[] temperature,
		HashSet<int> indicesToRecompute, float globalTempOffset)
	{
		elevation = new float[_tiles.Length];
		isLand = new bool[_tiles.Length];
		temperature = new float[_tiles.Length];
		for (int i = 0; i < _tiles.Length; i++)
		{
			TileData tile = _tiles[i];
			elevation[i] = tile.elevation01;
			isLand[i] = tile.isLand;
			if (indicesToRecompute == null || indicesToRecompute.Contains(i))
			{
				float elevationForTemperature = tile.isLand ? Mathf.Clamp01(tile.elevation01) : 0f;
				temperature[i] = AnnualClimateModel.ComputeBaseTemperature(
					GetTileLatitude(i), elevationForTemperature, tile.isLand, tile.isCoast, globalTempOffset);
			}
			else
			{
				temperature[i] = tile.annualTemp;
			}
		}
	}

	private void RunCirculation(float[] elevation, bool[] isLand, float[] temperature, bool seasonal, int season)
	{
		if (_circulation == null) _circulation = new AtmosphericCirculation(_width, _height);
		ConfigureCirculation?.Invoke(_circulation);
		if (seasonal) _circulation.Season = Mathf.Repeat(season, 4f) / 4f;
		_circulation.Run(elevation, isLand, temperature);
	}

	private void ApplyAnnualClimate(int index, float annualTemperature)
	{
		ref TileData tile = ref _tiles[index];
		tile.annualTemp = annualTemperature;
		tile.annualPrecipMm = _circulation.Precipitation[index];
		tile.airHumidityPct = ResolveAirHumidity(index);
		tile.soilHumidityPct = ResolveSoilHumidity(tile.airHumidityPct, tile.annualPrecipMm);
		tile.diurnalTempRange = ((1f - tile.waterAdjacentWeight) * 12f + tile.elevation01 * 4f + 4f)
			* (Calendar != null ? Calendar.DiurnalRangeFactor : 1f);
		tile.accumulatedTemp = Mathf.Max(0f, tile.annualTemp - 10f) * 365f;
		tile.frostFreeDays = Mathf.Clamp((tile.annualTemp + 5f) / 30f * 365f, 0f, 365f);
		tile.climateZone = AnnualClimateModel.ClassifyClimateZone(tile.annualTemp, tile.annualPrecipMm);
		float latitudeAbs = Mathf.Abs(GetTileLatitude(index));
		tile.biome = HoldridgeBiomeClassifier.Classify(tile.annualTemp, tile.annualPrecipMm,
			tile.elevation01, tile.isLand, tile.isCoast, tile.isRiver, tile.slopeDegree, latitudeAbs);
		tile.movementCost = BiomeAttributes.GetMovementCost(tile.biome);
		tile.fertility = tile.isLand
			? HoldridgeBiomeClassifier.CalculateFertility(tile.annualTemp, tile.annualPrecipMm,
				tile.elevation01, tile.slopeDegree, tile.biome)
			: 0f;
		tile.npp = EcologyModel.ComputeNpp(tile.annualTemp, tile.annualPrecipMm);
		tile.nppInitialized = true;
		if (!tile.seasonalStateInitialized)
		{
			InitializeSeasonalState(ref tile);
		}
		BuildSeasonalClimatology(ref tile, index, ResolveDaysPerYear());
	}

	/// <summary>D265：当季 UNEP 干旱指数与当季降水（旧档若无年度季节气候画像则惰性补齐）。</summary>
	private void ApplySeasonalClimate(int index)
	{
		ref TileData tile = ref _tiles[index];
		int daysPerYear = ResolveDaysPerYear();
		if (!tile.seasonalClimateInitialized)
		{
			BuildSeasonalClimatology(ref tile, index, daysPerYear);
		}
		tile.seasonalPrecipMm = _circulation.Precipitation[index];
		tile.seasonalAridityIndex = SeasonalClimateRules.AridityIndex(tile.seasonalPrecipMm, tile.currentTemp);
	}

	/// <summary>
	/// D265：12 个月温度/降水 → 生长季天数、年干旱指数、Köppen 分类。
	/// 只写气候派生字段，不改写 annual 基准、既有 Holdridge biome 或肥力。
	/// </summary>
	private void BuildSeasonalClimatology(ref TileData tile, int index, int daysPerYear)
	{
		float latitude = GetTileLatitude(index);
		SeasonalClimateRules.FillMonthlyTemperatures(tile.annualTemp, latitude, tile.isLand, tile.isCoast,
			daysPerYear, _monthlyTempBuffer);
		SeasonalClimateRules.FillMonthlyPrecipitation(tile.annualPrecipMm, latitude, tile.isLand, tile.isCoast,
			_monthlyPrecipBuffer);
		tile.growingSeasonDays = SeasonalClimateRules.GrowingSeasonDays(_monthlyTempBuffer, daysPerYear);
		tile.aridityIndex = SeasonalClimateRules.AridityIndex(tile.annualPrecipMm, tile.annualTemp);
		tile.koppenClimate = SeasonalClimateRules.ClassifyKoppen(_monthlyTempBuffer, _monthlyPrecipBuffer, latitude);
		tile.seasonalClimateInitialized = true;
	}

	private int ResolveDaysPerYear()
	{
		return Calendar != null ? Math.Max(1, Calendar.daysPerYear) : 365;
	}

	/// <summary>D263：首次生成/旧档/重算后的基准季节状态；之后由 UpdateForSeason 推进。</summary>
	private static void InitializeSeasonalState(ref TileData tile)
	{
		WaterBodyKind kind = CryosphereRules.ClassifyWaterBody(tile.isRiver, tile.isLand, tile.isLake);
		tile.currentTemp = tile.annualTemp;
		tile.iceCover01 = CryosphereRules.InitialIceCover(tile.annualTemp, kind);
		tile.waterFrozen = kind != WaterBodyKind.None && CryosphereRules.IsFrozen(tile.iceCover01);
		tile.snowCover01 = CryosphereRules.InitialSnowCover(tile.annualTemp, tile.annualPrecipMm, tile.isLand && !tile.isRiver);
		tile.seasonalStateInitialized = true;
	}

	/// <summary>D263：换季时推进季节气温、积雪与水面封冻/解冻。</summary>
	private void ApplySeasonalCryosphere(int index, float dayFraction, float stepDays)
	{
		ref TileData tile = ref _tiles[index];
		if (!tile.seasonalStateInitialized)
		{
			InitializeSeasonalState(ref tile);
		}
		float latitude = GetTileLatitude(index);
		float currentTemp = CryosphereRules.SeasonalTemperature(tile.annualTemp, latitude, dayFraction, tile.isLand, tile.isCoast);
		tile.currentTemp = currentTemp;
		WaterBodyKind kind = CryosphereRules.ClassifyWaterBody(tile.isRiver, tile.isLand, tile.isLake);
		tile.iceCover01 = CryosphereRules.AdvanceIceCover(tile.iceCover01, currentTemp, tile.annualTemp, kind, stepDays);
		tile.waterFrozen = kind != WaterBodyKind.None && CryosphereRules.IsFrozen(tile.iceCover01);
		tile.snowCover01 = CryosphereRules.AdvanceSnowCover(tile.snowCover01, currentTemp, tile.annualPrecipMm, tile.isLand && !tile.isRiver, stepDays);
	}

	private void ApplySeasonalHumidity(int index)
	{
		ref TileData tile = ref _tiles[index];
		tile.airHumidityPct = ResolveAirHumidity(index);
		tile.soilHumidityPct = ResolveSoilHumidity(tile.airHumidityPct, _circulation.Precipitation[index]);
	}

	private float ResolveAirHumidity(int index)
	{
		return Mathf.Clamp(_circulation.SpecificHumidity[index] * 10000f, 0f, 100f);
	}

	private static float ResolveSoilHumidity(float airHumidity, float precipitation)
	{
		return Mathf.Clamp(airHumidity * 0.7f + precipitation / 1000f * 30f, 0f, 100f);
	}

	private float GetTileLatitude(int index)
	{
		float maxLat = _config != null ? _config.planetMaxLat : 90f;
		return maxLat - (float)(index / _width) / (float)_height * (maxLat * 2f);
	}
}
}
