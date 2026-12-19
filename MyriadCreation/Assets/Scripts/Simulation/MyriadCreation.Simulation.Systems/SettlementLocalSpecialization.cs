using System.Collections.Generic;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.WorldState;
using MyriadCreation.World.Settlement;
using UnityEngine;

namespace MyriadCreation.Simulation.Systems
{
/// <summary>自然聚落的交换驱动分工；由既有聚落类型日步调用，不持有第二份人口或库存。</summary>
public static class SettlementLocalSpecialization
{
	public static bool HasCentralPlaceRole(SettlementData settlement)
	{
		return settlement.isCapital
			|| settlement.tradePower >= SettlementEvolutionSystem.CityTradePowerThreshold
			|| settlement.isPort
			|| (settlement.primaryFunction & (SettlementFunction.Commercial | SettlementFunction.Administrative
				| SettlementFunction.Religious | SettlementFunction.Cultural | SettlementFunction.Industrial)) != 0;
	}

	/// <summary>
	/// 自然聚落先以真实交换和口粮剩余供养自由民，再谈城市形态。
	/// 只从既有农民块逐步转移人口，无政权时不依赖建国后的社会分化或革新授予。
	/// </summary>
	public static float DifferentiateLocalLabor(GameWorld world, SettlementData settlement, int deltaDays)
	{
		if (world?.tiles == null || settlement == null || settlement.IsRuined
			|| !settlement.hasMarket || settlement.siteMode != SiteMode.SedentarySettlement
			|| settlement.tileIndex < 0 || settlement.tileIndex >= world.tiles.Length) return 0f;
		TileData tile = world.tiles[settlement.tileIndex];
		List<PopulationBlock> blocks = tile.populationBlocks;
		if (blocks == null || blocks.Count == 0) return 0f;
		float total = PopulationLedger.Total(tile);
		if (total < SettlementMarketEmergence.FormationPopulation) return 0f;
		float requiredFood = total * SettlementEvolutionSystem.PersonFoodPerDay * SettlementEvolutionSystem.CITY_SURPLUS_DAYS;
		if (StateFormationSystem.EdibleStock(world, tile.regionId) < requiredFood) return 0f;

		float nonFarm = 0f;
		foreach (PopulationBlock block in blocks)
			if (block.count > 0f && block.socialClass != GameEnums.SocialClass.Peasant) nonFarm += block.count;
		float tradeTarget = SettlementEvolutionSystem.NonFarmShareForCity
			* Mathf.Clamp01(settlement.tradePower / SettlementEvolutionSystem.CityTradePowerThreshold);
		float targetShare = HasCentralPlaceRole(settlement)
			? Mathf.Max(tradeTarget, SettlementEvolutionSystem.NonFarmShareForCity) : tradeTarget;
		float missing = total * targetShare - nonFarm;
		if (missing <= 0.0001f) return 0f;
		float remaining = Mathf.Min(missing,
			total * SettlementEvolutionSystem.LocalSpecializationPerPersonDay * Mathf.Max(1, deltaDays));
		float moved = 0f;
		int sourceBlockCount = blocks.Count;
		// 每个既有农民块最多参与一次，避免反复减半首块后提前停滞；SplitToNewBlock 始终保留源块。
		for (int peasantIndex = 0; peasantIndex < sourceBlockCount && remaining > 0.0001f; peasantIndex++)
		{
			PopulationBlock source = blocks[peasantIndex];
			if (source.socialClass != GameEnums.SocialClass.Peasant) continue;
			float amount = Mathf.Min(remaining, Mathf.Max(0f, source.count - 0.0001f));
			if (amount <= 0.0001f) continue;
			PopulationBlock template = source;
			template.socialClass = GameEnums.SocialClass.MerchantFreeman;
			PopulationLedger.SplitToNewBlock(blocks, peasantIndex, amount, template);
			remaining -= amount;
			moved += amount;
		}
		if (moved > 0f)
		{
			world.tiles[settlement.tileIndex] = tile;
			SettlementPopulationSystem.Recompute(world, settlement);
		}
		return moved;
	}
}
}
