using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using UnityEngine;
using MyriadCreation.Content.Definitions;

namespace MyriadCreation.Simulation.Units
{
public struct TerrainConditions
{
	public float TemperatureC;

	public float HumidityPct;

	public float SoilHumidityPct;

	public float PrecipitationMm;

	public float Elevation01;

	public float SlopeDegrees;

	public bool IsLand;

	public bool IsRiver;

	public bool IsCoast;

	public float OceanDepth01;

	public float WaterAdjacentWeight;

	public int RiverStreamOrder;

	public float RiverFlowAccumulation;

	public float RiverWidthMeters;

	public float RiverDepthMeters;

	public float RiverCurrentMps;

	public GameEnums.OceanTier OceanTier;

	/// <summary>D263：河流/湖泊/海洋是否封冻（冰盖 ≥ 50%）。</summary>
	public bool IsWaterFrozen;

	/// <summary>D263：水面冰盖覆盖 0–1。</summary>
	public float IceCover01;

	/// <summary>D263：陆地积雪覆盖 0–1。</summary>
	public float SnowCover01;

	/// <summary>D263：当季平均气温（℃）。</summary>
	public float CurrentTempC;

	/// <summary>D263：是否为内陆湖（与海/洋区分）。</summary>
	public bool IsLake;

	public bool IsDeepRiver
	{
		get
		{
			if (IsRiver)
			{
				if (!(RiverWidthMeters > 60f) && !(RiverDepthMeters > 1.2f))
				{
					if (RiverWidthMeters <= 0f)
					{
						if (!(WaterAdjacentWeight > 0.45f))
						{
							return PrecipitationMm > 1200f;
						}
						return true;
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	public bool RequiresBoat
	{
		get
		{
			if (!IsLand && OceanTier != GameEnums.OceanTier.Coast)
			{
				return OceanTier != GameEnums.OceanTier.Land;
			}
			return false;
		}
	}

	public bool IsNavigableRiver => IsRiver && MyriadCreation.World.Hydrology.RiverNavigability.IsNavigable(
		RiverStreamOrder, RiverWidthMeters, RiverDepthMeters, Elevation01, PrecipitationMm);

	public static TerrainConditions FromTile(TileData tile)
	{
		return new TerrainConditions
		{
			TemperatureC = tile.annualTemp,
			HumidityPct = tile.airHumidityPct,
			SoilHumidityPct = tile.soilHumidityPct,
			PrecipitationMm = tile.annualPrecipMm,
			Elevation01 = tile.elevation01,
			SlopeDegrees = tile.slopeDegree,
			IsLand = tile.isLand,
			IsRiver = tile.isRiver,
			IsCoast = tile.isCoast,
			OceanDepth01 = tile.oceanDepth01,
			WaterAdjacentWeight = tile.waterAdjacentWeight,
			RiverStreamOrder = tile.riverStreamOrder,
			RiverFlowAccumulation = tile.riverFlowAccumulation,
			RiverWidthMeters = tile.riverWidthMeters,
			RiverDepthMeters = tile.riverDepthMeters,
			RiverCurrentMps = tile.riverCurrentMps,
			OceanTier = tile.oceanTier,
			IsWaterFrozen = tile.waterFrozen,
			IceCover01 = tile.iceCover01,
			SnowCover01 = tile.snowCover01,
			CurrentTempC = tile.seasonalStateInitialized ? tile.currentTemp : tile.annualTemp,
			IsLake = tile.isLake
		};
	}

	public float CrossingMultiplier(bool hasBoat)
	{
		if (!IsLand)
		{
			// D263：封冻水面可以徒步/冰面通过，但比开阔水域慢且不能靠船；解冻后恢复水域规则。
			if (IsWaterFrozen)
			{
				return IsLake ? 0.25f : 0.2f;
			}
			switch (OceanTier)
			{
			case GameEnums.OceanTier.Coast:
				if (!hasBoat)
				{
					return 0.35f;
				}
				return 0.7f;
			case GameEnums.OceanTier.NearSea:
				if (!hasBoat)
				{
					return 0.15f;
				}
				return 0.6f;
			case GameEnums.OceanTier.MidSea:
				if (!hasBoat)
				{
					return 0.05f;
				}
				return 0.45f;
			default:
				if (!hasBoat)
				{
					return 0.05f;
				}
				return 0.3f;
			}
		}
		if (!IsRiver)
		{
			return 1f;
		}
		// D263：封冻河流按冰面/浅滩通行，深河不再按深水惩罚；仍比平原慢（0.65）。
		if (IsWaterFrozen)
		{
			return 0.65f;
		}
		if (hasBoat && IsNavigableRiver)
		{
			return 0.9f;
		}
		if (hasBoat)
		{
			if (!IsDeepRiver)
			{
				return 0.9f;
			}
			return 0.8f;
		}
		if (IsDeepRiver)
		{
			if (!(RiverDepthMeters > 2f))
			{
				return 0.35f;
			}
			return 0.2f;
		}
		return 0.7f;
	}

	public float GroundBearing()
	{
		if (!IsLand)
		{
			return 0f;
		}
		float num = Mathf.Clamp01(SoilHumidityPct / 100f);
		float num2 = Mathf.Clamp01(SlopeDegrees / 45f);
		return Mathf.Clamp01(1f - num * 0.7f - num2 * 0.3f);
	}
}
}
