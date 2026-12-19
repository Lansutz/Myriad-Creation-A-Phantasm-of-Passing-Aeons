using System.Collections.Generic;
using MyriadCreation.Core.Data;
using UnityEngine;

namespace MyriadCreation.Simulation.Systems
{
/// <summary>
/// 农业实物与知识生产要素。农具是区域库存中的耐用品，知识来自真实已完成革新；
/// 本类只计算有界覆盖、磨损和倍率，不持有或复制第二份库存／革新状态。
/// </summary>
public static class AgricultureProductionFactors
{
	public const int FarmToolsGoodsId = 72;
	public const int ChemicalFertilizerGoodsId = 144;
	public const int PhosphateRockGoodsId = 145;
	public const int CropRotationInnovationId = 102;
	public const int ThreeFieldInnovationId = 103;
	public const int HeavyPlowInnovationId = 104;
	public const int HorseCollarInnovationId = 105;
	public const int IrrigationCanalsInnovationId = 107;
	public const int TerracingInnovationId = 2213;
	public const int ChemicalFertilizerInnovationId = 2006;
	public const int PlowAgricultureInnovationId = 921;

	public const int HorseGoodsId = 20;
	private static readonly int[] DraftAnimalGoods = { HorseGoodsId, 21, 24, 25, 26 };

	public const float FarmersPerToolSet = 50f;
	public const float MaxToolBonus = 0.5f;
	public const float CropRotationBonus = 0.10f;
	// TODO_M05：三圃制在轮作之后的增量加成，待自然局长跑校准。
	public const float ThreeFieldBonus = 0.15f;
	public const float PlowAgricultureBonus = 0.15f;
	public const float HeavyPlowBonus = 0.20f;
	// TODO_M05：马轭只增强已有重犁、农具与实货役畜共同覆盖的生产，待自然局长跑校准。
	public const float HorseCollarBonus = 0.25f;
	// TODO_M05：化肥为区域当日实货投入，剂量与满覆盖增量待自然局长跑校准。
	public const float FertilizerPerFarmerPerDay = 0.0005f;
	public const float MaxFertilizerBonus = 0.50f;
	public const float ToolWearPerSetPerYear = 0.20f;
	public const float DaysPerYear = 360f;
	// TODO_M05：渠系水土门槛为可校准的游戏机制参数，待自然局长跑校准。
	public const float MinIrrigationPrecipitationMm = 250f;
	public const float MinIrrigationSoilHumidityPct = 35f;
	public const float MaxIrrigationSlopeDegree = 15f;
	// TODO_M05：梯田只改造有真实坡度和水源的耕地；2–25 度为待长跑校准的游戏机制坡带。
	public const float MinTerracingSlopeDegree = 2f;
	public const float MaxTerracingSlopeDegree = 25f;

	/// <summary>
	/// 渠系必须落在真实陆地，且有河流、足够降水或土壤墒情之一；海岸本身不冒充淡水。
	/// 陡坡和非法地形输入不能借完工建筑或革新标记获得灌溉效果。
	/// </summary>
	public static bool CanSupportIrrigation(TileData tile)
	{
		if (!tile.exists || !tile.isLand || !IsFinite(tile.slopeDegree)
			|| tile.slopeDegree < 0f || tile.slopeDegree > MaxIrrigationSlopeDegree) return false;
		return HasAgriculturalWater(tile);
	}

	/// <summary>
	/// 梯田是有水源的坡地农田改造：平地和过陡地都不算，非陆地与非法输入同样拒绝。
	/// 水源条件与渠系共用真实 TileData，海岸身份本身仍不构成淡水。
	/// </summary>
	public static bool CanSupportTerracing(TileData tile)
	{
		if (!tile.exists || !tile.isLand || !IsFinite(tile.slopeDegree)
			|| tile.slopeDegree < MinTerracingSlopeDegree
			|| tile.slopeDegree > MaxTerracingSlopeDegree) return false;
		return HasAgriculturalWater(tile);
	}

	private static bool HasAgriculturalWater(TileData tile)
	{
		if (tile.isRiver) return true;
		bool rainfall = IsFinite(tile.annualPrecipMm)
			&& tile.annualPrecipMm >= MinIrrigationPrecipitationMm;
		bool soilWater = IsFinite(tile.soilHumidityPct)
			&& tile.soilHumidityPct >= MinIrrigationSoilHumidityPct;
		return rainfall || soilWater;
	}

	/// <summary>同一批农具按区域总农业劳动分摊，不能在每个地块分别按满额重复生效。</summary>
	public static float ToolCoverage(float regionalFarmers, float toolStock)
	{
		if (!IsFinite(regionalFarmers) || !IsFinite(toolStock)
			|| regionalFarmers <= 0f || toolStock <= 0f) return 0f;
		float requiredSets = regionalFarmers / FarmersPerToolSet;
		if (!IsFinite(requiredSets) || requiredSets <= 0f) return 0f;
		return Mathf.Clamp01(toolStock / requiredSets);
	}

	/// <summary>役畜只从既有区域实货库存汇总；任何非法役畜数量都使本次覆盖保持中性。</summary>
	public static float DraftAnimalStock(IReadOnlyDictionary<int, float> inventory)
	{
		if (inventory == null) return 0f;
		double total = 0.0;
		for (int i = 0; i < DraftAnimalGoods.Length; i++)
		{
			if (!inventory.TryGetValue(DraftAnimalGoods[i], out float amount) || amount == 0f) continue;
			if (!IsFinite(amount) || amount < 0f) return 0f;
			total += amount;
		}
		return total <= float.MaxValue ? (float)total : float.MaxValue;
	}

	/// <summary>每个农具组需要一支役畜队；区域总劳动共享同一库存，不逐地块复制。</summary>
	public static float DraftAnimalCoverage(float regionalFarmers, float draftAnimalStock)
	{
		if (!IsFinite(regionalFarmers) || !IsFinite(draftAnimalStock)
			|| regionalFarmers <= 0f || draftAnimalStock <= 0f) return 0f;
		float requiredTeams = regionalFarmers / FarmersPerToolSet;
		if (!IsFinite(requiredTeams) || requiredTeams <= 0f) return 0f;
		return Mathf.Clamp01(draftAnimalStock / requiredTeams);
	}

	/// <summary>同一区域合格农业劳动共享当日化肥库存，不逐地块复制满额投入。</summary>
	public static float FertilizerCoverage(float regionalFarmers, float fertilizerStock, float days)
	{
		if (!IsFinite(regionalFarmers) || !IsFinite(fertilizerStock) || !IsFinite(days)
			|| regionalFarmers <= 0f || fertilizerStock <= 0f || days <= 0f) return 0f;
		double required = (double)regionalFarmers * days * FertilizerPerFarmerPerDay;
		if (double.IsNaN(required) || double.IsInfinity(required) || required <= 0.0) return 0f;
		return Mathf.Clamp01((float)(fertilizerStock / required));
	}

	/// <summary>化肥按实际接收产量比例结算消耗；未交付、零天数和非法输入不扣货。</summary>
	public static float FertilizerConsumption(float farmers, float days, float coverage, float deliveredFraction)
	{
		if (!IsFinite(farmers) || !IsFinite(days) || !IsFinite(coverage) || !IsFinite(deliveredFraction)
			|| farmers <= 0f || days <= 0f || coverage <= 0f || deliveredFraction <= 0f) return 0f;
		double amount = (double)farmers * days * FertilizerPerFarmerPerDay
			* Mathf.Clamp01(coverage) * Mathf.Clamp01(deliveredFraction);
		if (double.IsNaN(amount) || double.IsInfinity(amount) || amount <= 0.0) return 0f;
		return amount <= float.MaxValue ? (float)amount : float.MaxValue;
	}

	public static float FertilizerMultiplier(float coverage)
	{
		return IsFinite(coverage) ? 1f + MaxFertilizerBonus * Mathf.Clamp01(coverage) : 1f;
	}

	public static float ToolMultiplier(float coverage)
	{
		return IsFinite(coverage) ? 1f + MaxToolBonus * Mathf.Clamp01(coverage) : 1f;
	}

	/// <summary>只有实际投入生产的工具组磨损；零天数、无劳动和非法库存不消耗农具。</summary>
	public static float ToolWear(float regionalFarmers, float toolStock, float days)
	{
		if (!IsFinite(regionalFarmers) || !IsFinite(toolStock) || !IsFinite(days)
			|| regionalFarmers <= 0f || toolStock <= 0f || days <= 0f) return 0f;
		float requiredSets = regionalFarmers / FarmersPerToolSet;
		if (!IsFinite(requiredSets) || requiredSets <= 0f) return 0f;
		float usedSets = Mathf.Min(toolStock, requiredSets);
		float wear = usedSets * days * (ToolWearPerSetPerYear / DaysPerYear);
		return IsFinite(wear) ? Mathf.Clamp(wear, 0f, toolStock) : 0f;
	}

	/// <summary>
	/// 轮作、三圃与犁耕是知识效果；三圃只作为轮作之后的一次增量，休耕／轮作前置不重复结算。
	/// 重犁还必须有实物农具覆盖，马轭则同时受重犁前置、农具和实货役畜覆盖约束。
	/// </summary>
	public static float InnovationMultiplier(
		bool cropRotation, bool plowAgriculture, bool heavyPlow, float toolCoverage,
		bool threeField = false, bool horseCollar = false, float draftAnimalCoverage = 0f)
	{
		float multiplier = 1f;
		if (cropRotation) multiplier += CropRotationBonus;
		if (cropRotation && threeField) multiplier += ThreeFieldBonus;
		if (plowAgriculture) multiplier += PlowAgricultureBonus;
		if (heavyPlow && IsFinite(toolCoverage))
			multiplier += HeavyPlowBonus * Mathf.Clamp01(toolCoverage);
		if (heavyPlow && horseCollar && IsFinite(toolCoverage) && IsFinite(draftAnimalCoverage))
			multiplier += HorseCollarBonus * Mathf.Min(
				Mathf.Clamp01(toolCoverage), Mathf.Clamp01(draftAnimalCoverage));
		return IsFinite(multiplier) ? multiplier : 1f;
	}

	private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
}
