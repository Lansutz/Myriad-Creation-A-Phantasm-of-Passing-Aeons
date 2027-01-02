using System;
using System.Collections.Generic;
using MyriadCreation.Core.Enums;

namespace MyriadCreation.Core.Data
{
[Serializable]
public struct TileData
{
	public int tileIndex;

	public int regionId;

	public int provinceId;

	public int ownerRealmId;

	public int occupyingRealmId;

	public bool isRiver;

	public int riverStreamOrder;

	public float riverFlowAccumulation;

	public float riverWidthMeters;

	public float riverDepthMeters;

	public float riverCurrentMps;

	public bool exists;

	public bool locked;

	public float elevation01;

	public float slopeDegree;

	public float terrainShade;

	public bool isGate;

	public GameEnums.RoadLevel roadLevel;

	public bool passable;

	public float movementCost;

	public bool hasBarrier;

	public int barrierOwnerRealmId;

	public float barrierStrength;

	public int nearbyFortId;

	public int fortInfluenceLevel;

	public bool isLand;

	public bool isCoast;

	/// <summary>D263：内陆湖（与海/洋区分；由 SeaLandGenerator 根据不触地图边界的水体连通组标记，供河湖封冻与地形类别使用）。</summary>
	public bool isLake;

	public GameEnums.OceanTier oceanTier;

	public float oceanDepth01;

	public int seaConnectId;

	public float waterAdjacentWeight;

	public float annualTemp;

	public float diurnalTempRange;

	public float annualPrecipMm;

	public float airHumidityPct;

	public float soilHumidityPct;

	public float accumulatedTemp;

	public float frostFreeDays;

	/// <summary>D263：当季平均气温（年度基准 annualTemp + 季节振幅；旧档 0 时以 annualTemp 回退）。</summary>
	public float currentTemp;

	/// <summary>D263：积雪覆盖 0–1（陆地季节状态；不影响年度基准）。</summary>
	public float snowCover01;

	/// <summary>D263：水面冰盖 0–1（河流/湖泊/海洋；≥ CryosphereRules.FreezeCoverThreshold 视为封冻）。</summary>
	public float iceCover01;

	/// <summary>D263：水面是否封冻（由 iceCover01 阈值派生；存档直接保留以避免旧档/外部工具不一致）。</summary>
	public bool waterFrozen;

	/// <summary>D263：季节气候状态是否已初始化（旧档回退/地形重算后重新初始化）。</summary>
	public bool seasonalStateInitialized;

	/// <summary>D263：板块编号（生成期从 SphericalVoronoi 写入；运行期仅作地质信息/未来板块漂移基础）。</summary>
	public int plateId;

	/// <summary>D263：是否位于板块边界（生成期写入；地质百年尺度抬升的判定依据之一）。</summary>
	public bool plateBoundary;

	public GameEnums.ClimateZone climateZone;

	/// <summary>D265：当季降水量 mm（由季节大气环流写入；年度基准仍为 annualPrecipMm）。</summary>
	public float seasonalPrecipMm;

	/// <summary>D265：当季 UNEP 干旱指数 AI = P/PET（P 为当季降水，PET 用当季均温）。</summary>
	public float seasonalAridityIndex;

	/// <summary>D265：年尺度 UNEP 干旱指数 AI = annualPrecipMm / PET(annualTemp)。</summary>
	public float aridityIndex;

	/// <summary>D265：≥5℃ 生长季天数（月均温线性年循环→12 月积分；新增指标，保留旧 frostFreeDays 兼容）。</summary>
	public float growingSeasonDays;

	/// <summary>D265：Beck et al. (2018) 更新 Köppen-Geiger 分类（仅供气候/生态/UI；不改写既有 Holdridge biome）。</summary>
	public GameEnums.KoppenClimate koppenClimate;

	/// <summary>D265：季节气候画像是否已初始化（旧档缺省 false，在下一次年/季重算时惰性补齐）。</summary>
	public bool seasonalClimateInitialized;

	public GameEnums.BiomeType biome;

	public float fertility;

	/// <summary>Miami 模型净初级生产力 0–1（借鉴 Earth Simulator）；是否已计算由 <see cref="nppInitialized"/> 区分。</summary>
	public float npp;

	/// <summary>气候模型是否已写入 NPP；旧档缺省 false，保留旧档中性回退，真实计算的零值不再混作未初始化。</summary>
	public bool nppInitialized;

	/// <summary>植被覆盖 0–1（生态演替状态）。0 = 旧档/未初始化，按 <see cref="npp"/> 惰性补齐。</summary>
	public float vegetation;

	/// <summary>野生草食动物密度 0–1（聚合口径；随植被与人口压力变化）。</summary>
	public float wildlife;

	/// <summary>沿海鱼群 0–1（P4.3；只在 isCoast 地块有效，捕捞与恢复同源）。</summary>
	public float fishStock;

	/// <summary>放牧压力 0–1（P4.3；随人口变化，压低植被目标）。</summary>
	public float livestock;

	public float development;

	public float stability;

	public float order;

	public int[] buildingLevels;

	public List<PopulationBlock> populationBlocks;

	public List<TileResource> resources;

	public int campId;

	public bool isTerrainDirty;

	public bool isClimateDirty;

	public bool isEconomyDirty;

	public bool isOcean => !isLand;

	public bool isCoastal => isCoast;
}
}
