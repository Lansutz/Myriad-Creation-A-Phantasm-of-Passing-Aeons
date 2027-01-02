using System;
using System.Collections.Generic;

namespace MyriadCreation.Core.Enums
{
public static class GameEnums
{
	public enum CirculationMode
	{
		SingleCell,
		DoubleCell,
		TripleCell
	}

	public enum ClimateZone
	{
		PolarFrigid,
		Subarctic,
		TemperateCold,
		TemperateMild,
		TemperateWarm,
		Subtropical,
		Tropical,
		HighlandAlpine,
		InlandAridTemperate
	}

	public enum BiomeType
	{
		AlluvialPlain,
		GreatRiverPlain,
		Delta,
		Interfluvial,
		WetMarshPlain,
		Swamp,
		SedimentaryBasin,
		PiedmontBasin,
		EnclosedBasin,
		InlandAridBasin,
		VolcanicAshPlain,
		PluvialFan,
		LoessPlateau,
		LoessKarst,
		FoldMountains,
		LowHills,
		HighMountains,
		BrokenPlateau,
		CoastalLowland,
		Fjord,
		KarstMountains,
		ErodedBadlands,
		VolcanicIslands,
		ContinentalIslands,
		CoralAtoll,
		ContinentalIslet,
		PlateauMarsh,
		CoastalSaltMarsh,
		ImpactCraterAtoll,
		VolcanicIslandArc,
		IceSheet,
		MountainGlacier,
		Tundra,
		BorealForest,
		DeciduousForest,
		EvergreenForest,
		MonsoonForest,
		Savanna,
		TropicalRainforest,
		TropicalMonsoon,
		Mangrove,
		HotDesert,
		InlandDesert,
		ColdDesert,
		CoastalDesert,
		SemiAridShrubland,
		SaltDesert,
		DesertOasis,
		EndorheicLake,
		RiverSourceMarsh,
		AlpineMeadow,
		TemperateGrassland,
		GravelGobi,
		Yardang,
		LandBridgeIsthmus,
		CoralReef,
		KelpForest,
		SeagrassMeadow,
		HydrothermalVent,
		AbyssalPlain,
		OceanicTrench,
		ContinentalShelf,
		ContinentalSlope,
		MidOceanRidge,
		SeaMount,
		Estuary,
		Lagoon,
		TidalFlat,
		UpwellingZone,
		PolarSea,
		SeaIce,
		CloudForest,
		TropicalSeasonalForest,
		TemperateMixedForest,
		MediterraneanScrub,
		Parkland,
		TundraWetland,
		HotSpringOasis,
		PermafrostPlateau,
		Thermokarst,
		BadlandsDesert,
		ErgSea,
		CalderaLake,
		GeyserField,
		TowerKarst,
		GlacialValley,
		RiftValley,
		CustomBiome1,
		CustomBiome2,
		CustomBiome3,
		CustomBiome4,
		CustomBiome5
	}

	public enum OceanTier
	{
		None,
		Land,
		Coast,
		NearSea,
		MidSea,
		FarSea,
		DeepSea
	}

	public enum RoadLevel
	{
		None,
		DirtRoad,
		OfficialRoad,
		ImperialHighway
	}

	public enum MovementControlLevel
	{
		None,
		Loose,
		Limited,
		Strict
	}

	public enum ConflictLevel
	{
		Peace,
		Tension,
		Hostility,
		LimitedWar,
		TotalWar
	}

	public enum RaidType
	{
		BorderSkirmish,
		VillageRaid,
		TownAttack,
		SupplyRaiding,
		SlaveRaiding,
		Massacre
	}

	public enum CasusBelliType
	{
		None,
		RaidReprisal,
		BorderIncident,
		TerritorialDispute,
		ReligiousConflict,
		AllianceObligation,
		HegemonyExpansion,
		DynasticClaim,
		TradeDispute,
		IndependenceWar,
		Reconquest,
		Crusade,
		ImperialConquest,
		CivilWar,
		Intervention
	}

	public enum WarGoalType
	{
		None,
		ConquerTerritory,
		ConquerRegion,
		Vassalization,
		PersonalUnion,
		Indemnity,
		ReleaseVassal,
		ConvertReligion,
		EnforceTradeRights,
		Disarmament,
		Humiliation,
		Annihilation,
		BorderAdjustment,
		Independence,
		InstallRuler
	}

	public enum SocialClass
	{
		Royalty,
		NobilityClergy,
		MerchantFreeman,
		Peasant,
		Slave
	}

	public enum SocialSubclass
	{
		Freeholder,
		Tenant,
		Serf,
		HiredLaborer,
		Citizen,
		Merchant,
		Artisan,
		Scholar,
		DomesticSlave,
		StateSlave,
		DebtSlave,
		WarCaptiveSlave
	}

	public static class SocialClassHierarchy
	{
		public static SocialClass GetClass(SocialSubclass subclass)
		{
			switch (subclass)
			{
			case SocialSubclass.Freeholder:
			case SocialSubclass.Tenant:
			case SocialSubclass.Serf:
			case SocialSubclass.HiredLaborer:
				return SocialClass.Peasant;
			case SocialSubclass.Citizen:
			case SocialSubclass.Merchant:
			case SocialSubclass.Artisan:
			case SocialSubclass.Scholar:
				return SocialClass.MerchantFreeman;
			default:
				return SocialClass.Slave;
			}
		}

		public static List<SocialSubclass> GetSubclasses(SocialClass socialClass)
		{
			List<SocialSubclass> list = new List<SocialSubclass>();
			foreach (SocialSubclass value in Enum.GetValues(typeof(SocialSubclass)))
			{
				if (GetClass(value) == socialClass)
				{
					list.Add(value);
				}
			}
			return list;
		}

		public static SocialSubclass? GetDefaultSubclass(SocialClass socialClass)
		{
			return socialClass switch
			{
				SocialClass.Peasant => (SocialSubclass?)SocialSubclass.Freeholder, 
				SocialClass.MerchantFreeman => SocialSubclass.Citizen, 
				SocialClass.Slave => SocialSubclass.DomesticSlave, 
				_ => null, 
			};
		}
	}

	public enum CultureStage
	{
		Band,
		Tribe,
		Chiefdom,
		EthnicGroup,
		HighCivilization
	}

	/// <summary>
	/// 兵种军种大类（步兵/骑兵/海军，用于 UnitDef 等队伍编制定义）。
	/// 与 Simulation.Units.UnitCategory（Military/Trade/Migration/Bandit/Wilderness，运行时单位类别）不是同一概念，
	/// 故命名为 UnitArmType 以避免同名混淆（枚举值顺序不变，存档/资产数值语义不变）。
	/// </summary>
	public enum UnitArmType
	{
		Infantry,
		Cavalry,
		Navy
	}

	/// <summary>
	/// D260 战术职能：按主战装备、机动方式与战术用途划分的纯职能轴，不含兵员质量/训练等级。
	/// 与 UnitArmType（步兵/骑兵/海军兵科）和质量轴 UnitQualityGrade 正交；
	/// 角色值只用于统计、混编与克制匹配（UnitDef.countersRole 指向本枚举），不创建树级抽象数值。
	/// </summary>
	public enum UnitTacticalRole
	{
		LineInfantry = 0,
		HeavyInfantry = 1,
		MissileInfantry = 2,
		LightCavalry = 3,
		ShockCavalry = 4,
		Chariot = 5,
		Warship = 6,
		Transport = 7
	}

	/// <summary>
	/// D260 兵员质量等级：军队/编制层的训练、纪律与经验分档，按 Army.training 连续值派生。
	/// 精锐（Elite）只是最高一档的质量状态，不是兵种类型、不是战术职能、不是 UnitDef 字段；
	/// 同一兵种可由民兵/新兵/常备/老兵/精锐任何等级编成。
	/// </summary>
	public enum UnitQualityGrade
	{
		Militia = 0,
		Recruit = 1,
		Regular = 2,
		Veteran = 3,
		Elite = 4
	}

	public enum GoodsCategory
	{
		Food,
		Crop,
		Livestock,
		Wood,
		Stone,
		MetalOre,
		Metal,
		Gem,
		Equipment,
		Luxury,
		Slave,
		Cloth,
		Leather,
		Fiber,
		Hide,
		Fur,
		Clay,
		Ceramic,
		Glass
	}

	public enum CurrencyStage
	{
		Barter,
		Bullion,
		MintedCoin,
		PaperMoney
	}

	public enum CombatState
	{
		Idle,
		Marching,
		Besieging,
		InCombat,
		Retreating,
		Routed,
		Dead
	}

	/// <summary>
	/// D263：地形类别（由 92 个生物群系 + 水文/海陆布尔归类得到的作战环境类别，不是群系本身，也不含“要塞”）。
	/// 数值 0–5 与 D262 兼容（平原/森林/山地/河流/湿地/荒漠）；6 由 Fortress 改为 Hill（丘陵），新增 7 Cold、8 Coast。
	/// 设防/攻城是 ArmyModifierContext.Fortified 作战情境，不再混入地形类别。
	/// </summary>
	public enum TerrainCategory
	{
		Plain = 0,
		Forest = 1,
		Mountain = 2,
		River = 3,
		Wetland = 4,
		Desert = 5,
		Hill = 6,
		Cold = 7,
		Coast = 8
	}

	/// <summary>D263：军务修正的作战情境（与地形类别正交）。Fortified = 地块有要塞/城防建筑（buildingLevels[3]&gt;0）。</summary>
	public enum ArmyModifierContext
	{
		Field = 0,
		Fortified = 1
	}

	public enum SovereigntyStatus
	{
		Core,
		VassalTribute,
		Foreign
	}

	/// <summary>D265：Beck et al. (2018) / Kottek et al. (2006) 更新 Köppen-Geiger 气候分类（31 类，含第三字母）。</summary>
	public enum KoppenClimate
	{
		Af = 0,
		Am = 1,
		As = 2,
		Aw = 3,
		BWh = 4,
		BWk = 5,
		BSh = 6,
		BSk = 7,
		Csa = 8,
		Csb = 9,
		Csc = 10,
		Cwa = 11,
		Cwb = 12,
		Cwc = 13,
		Cfa = 14,
		Cfb = 15,
		Cfc = 16,
		Dsa = 17,
		Dsb = 18,
		Dsc = 19,
		Dsd = 20,
		Dwa = 21,
		Dwb = 22,
		Dwc = 23,
		Dwd = 24,
		Dfa = 25,
		Dfb = 26,
		Dfc = 27,
		Dfd = 28,
		ET = 29,
		EF = 30
	}

	/// <summary>D265：UNEP (1992) 干旱指数分级：AI &lt;0.05 极旱、0.05–0.20 干旱、0.20–0.50 半干旱、0.50–0.65 半湿润干旱、≥0.65 湿润。</summary>
	public enum AridityZone
	{
		HyperArid = 0,
		Arid = 1,
		SemiArid = 2,
		DrySubhumid = 3,
		Humid = 4
	}
}

}
