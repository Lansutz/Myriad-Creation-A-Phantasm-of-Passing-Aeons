using System;
using System.Collections.Generic;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Data;
using MyriadCreation.Simulation.State;
using UnityEngine;

namespace MyriadCreation.Simulation.Systems
{
/// <summary>
/// 牧场管理的首个实货生命周期切片。区域库存仍是唯一牲畜与饲料真源；
/// 这里不建立年龄、性别或畜群对象，也不把畜牧效果混入作物单产。
/// </summary>
public static class LivestockProduction
{
	public const int PastureBuildingId = 107;
	public const int PastureManagementInnovationId = 2215;
	public const int CattleGoodsId = 21;
	public const int SheepGoodsId = 22;
	public const int CattleDomesticationInnovationId = 971;
	public const int SheepDomesticationInnovationId = 970;
	public const int FeedGoodsId = 0;

	// TODO_M05：以下均为待自然局长跑校准的游戏抽象，不是历史实测常数。
	public const float PastureCapacityPerBuilding = 100f;
	public const float NaturalDeathRatePerDay = 0.0001f;
	public const float StarvationDeathRatePerDay = 0.01f;
	public const float SlaughterMeatPerHead = 1f;

	private readonly struct SpeciesProfile
	{
		public readonly int goodsId;
		public readonly int domesticationInnovationId;
		public readonly float feedPerHeadPerDay;
		public readonly float birthRatePerDay;

		public SpeciesProfile(int goodsId, int domesticationInnovationId,
			float feedPerHeadPerDay, float birthRatePerDay)
		{
			this.goodsId = goodsId;
			this.domesticationInnovationId = domesticationInnovationId;
			this.feedPerHeadPerDay = feedPerHeadPerDay;
			this.birthRatePerDay = birthRatePerDay;
		}
	}

	// TODO_M05：牛羊饲料与繁育系数只用于可测试的最小闭环，待长周期平衡。
	private static readonly SpeciesProfile Cattle = new SpeciesProfile(
		CattleGoodsId, CattleDomesticationInnovationId, 0.02f, 0.001f);
	private static readonly SpeciesProfile Sheep = new SpeciesProfile(
		SheepGoodsId, SheepDomesticationInnovationId, 0.01f, 0.002f);

	public static bool CanSupportPasture(TileData tile)
	{
		return tile.exists && tile.isLand;
	}

	private static bool TryGetProfile(int goodsId, out SpeciesProfile profile)
	{
		if (goodsId == CattleGoodsId) profile = Cattle;
		else if (goodsId == SheepGoodsId) profile = Sheep;
		else
		{
			profile = default;
			return false;
		}
		return true;
	}

	public static bool HasSpeciesInnovation(InnovationTree innovations, int realmId, int goodsId)
	{
		return realmId >= 0 && TryGetProfile(goodsId, out SpeciesProfile profile)
			&& innovations != null
			&& innovations.HasInnovation(realmId, PastureManagementInnovationId)
			&& innovations.HasInnovation(realmId, profile.domesticationInnovationId);
	}

	/// <summary>只汇总当前政权、对应物种革新与真实完工牧场提供的区域管理容量。</summary>
	public static float ManagedCapacity(TileData[] tiles, BuildingSystem buildings,
		InnovationTree innovations, int regionId, int goodsId, int requiredRealmId = -1)
	{
		if (tiles == null || buildings == null || innovations == null || regionId < 0
			|| !TryGetProfile(goodsId, out _)) return 0f;
		int start = regionId * 16;
		if (start < 0 || start >= tiles.Length) return 0f;
		int end = Mathf.Min(tiles.Length, start + 16);
		float capacity = 0f;
		for (int i = start; i < end; i++)
		{
			TileData tile = tiles[i];
			if (tile.regionId != regionId || !CanSupportPasture(tile)
				|| (requiredRealmId >= 0 && tile.ownerRealmId != requiredRealmId)
				|| !HasSpeciesInnovation(innovations, tile.ownerRealmId, goodsId)) continue;
			List<ActiveBuilding> active = buildings.GetBuildingsAtTile(i);
			for (int b = 0; b < active.Count; b++)
				if (active[b] != null && active[b].isComplete
					&& active[b].buildingId == PastureBuildingId)
					capacity += PastureCapacityPerBuilding;
		}
		return capacity;
	}

	private static float ValidStock(TradeCenter center, int goodsId)
	{
		if (center?.inventory == null) return 0f;
		float stock = center.inventory.GetValueOrDefault(goodsId, 0f);
		return stock > 0f && !float.IsNaN(stock) && !float.IsInfinity(stock) ? stock : 0f;
	}

	private static float ManagedStock(TradeCenter center, SpeciesProfile profile, float capacity)
	{
		if (float.IsNaN(capacity) || float.IsInfinity(capacity) || capacity <= 0f) return 0f;
		return Mathf.Min(ValidStock(center, profile.goodsId), capacity);
	}

	private static float FeedRequirement(float managed, SpeciesProfile profile, float days)
	{
		float required = managed * profile.feedPerHeadPerDay * days;
		return required > 0f && !float.IsNaN(required) && !float.IsInfinity(required) ? required : 0f;
	}

	/// <summary>
	/// 结算一个区域的牛羊管理存栏。返回实际接收入库的新生数；饲料和死亡按同一 days 结算。
	/// 超容量旧存栏不删除，也不参与本次管理；新生受牧场余量与仓库实际接收双重约束。
	/// </summary>
	public static float ProcessRegion(TradeCenter center, float cattleCapacity,
		float sheepCapacity, float days, out float feedConsumed, out float deaths)
	{
		feedConsumed = 0f;
		deaths = 0f;
		if (center?.inventory == null || days <= 0f || float.IsNaN(days) || float.IsInfinity(days))
			return 0f;
		float cattle = ManagedStock(center, Cattle, cattleCapacity);
		float sheep = ManagedStock(center, Sheep, sheepCapacity);
		float cattleFeed = FeedRequirement(cattle, Cattle, days);
		float sheepFeed = FeedRequirement(sheep, Sheep, days);
		float totalFeed = cattleFeed + sheepFeed;
		if (float.IsNaN(totalFeed) || float.IsInfinity(totalFeed)) return 0f;
		float feedStock = ValidStock(center, FeedGoodsId);
		float coverage = totalFeed > 0f ? Mathf.Clamp01(feedStock / totalFeed) : 0f;
		float requestedFeed = Mathf.Min(feedStock, totalFeed);
		if (requestedFeed > 0f)
		{
			if (!center.RemoveGoods(FeedGoodsId, requestedFeed)) return 0f;
			feedConsumed = requestedFeed;
		}

		float born = ProcessSpecies(center, Cattle, cattle, cattleCapacity,
			days, coverage, out float cattleDeaths);
		born += ProcessSpecies(center, Sheep, sheep, sheepCapacity,
			days, coverage, out float sheepDeaths);
		deaths = cattleDeaths + sheepDeaths;
		return born;
	}

	private static float ProcessSpecies(TradeCenter center, SpeciesProfile profile,
		float managed, float capacity, float days, float feedCoverage, out float deaths)
	{
		deaths = 0f;
		if (managed <= 0f) return 0f;
		float starvationExponent = days * (1f - feedCoverage);
		if (float.IsNaN(starvationExponent) || float.IsInfinity(starvationExponent)) return 0f;
		float survivors = managed
			* Mathf.Pow(1f - NaturalDeathRatePerDay, days)
			* Mathf.Pow(1f - StarvationDeathRatePerDay, starvationExponent);
		if (float.IsNaN(survivors) || float.IsInfinity(survivors)) return 0f;
		survivors = Mathf.Clamp(survivors, 0f, managed);
		float requestedDeaths = managed - survivors;
		if (requestedDeaths > 0f)
		{
			if (!center.RemoveGoods(profile.goodsId, requestedDeaths)) return 0f;
			deaths = requestedDeaths;
		}

		if (managed < 2f || feedCoverage <= 0f) return 0f;
		float birthExponent = days * feedCoverage;
		float birthFactor = Mathf.Pow(1f + profile.birthRatePerDay, birthExponent) - 1f;
		float potential = survivors * birthFactor;
		if (potential <= 0f || float.IsNaN(potential) || float.IsInfinity(potential)) return 0f;
		float remainingStock = ValidStock(center, profile.goodsId);
		float pastureRoom = Mathf.Max(0f, capacity - remainingStock);
		float requestedBirths = Mathf.Min(potential, pastureRoom);
		return requestedBirths > 0f
			? center.AddGoodsReturningAccepted(profile.goodsId, requestedBirths) : 0f;
	}

	/// <summary>
	/// 整批屠宰事务。扣畜后若肉类不能整批入库，直接恢复两侧原值，不依赖反向入库回滚。
	/// </summary>
	public static bool TrySlaughter(TradeCenter center,
		IReadOnlyDictionary<int, GoodsDef> goodsDefs, int livestockGoodsId,
		int count, out float meatProduced)
	{
		meatProduced = 0f;
		if (center?.inventory == null || goodsDefs == null || count <= 0
			|| !TryGetProfile(livestockGoodsId, out _)
			|| !goodsDefs.TryGetValue(livestockGoodsId, out GoodsDef livestock)
			|| !livestock.isLiving || !livestock.canBeSlaughtered
			|| livestock.slaughterGoodsId < 0
			|| livestock.slaughterGoodsId == livestockGoodsId
			|| !goodsDefs.ContainsKey(livestock.slaughterGoodsId)) return false;
		int meatGoodsId = livestock.slaughterGoodsId;
		float livestockBefore = ValidStock(center, livestockGoodsId);
		if (livestockBefore < count) return false;
		float expectedMeat = count * SlaughterMeatPerHead;
		if (expectedMeat <= 0f || float.IsNaN(expectedMeat) || float.IsInfinity(expectedMeat)) return false;
		bool hadLivestock = center.inventory.ContainsKey(livestockGoodsId);
		bool hadMeat = center.inventory.ContainsKey(meatGoodsId);
		float rawLivestockBefore = center.inventory.GetValueOrDefault(livestockGoodsId, 0f);
		float meatBefore = center.inventory.GetValueOrDefault(meatGoodsId, 0f);
		if (meatBefore < 0f || float.IsNaN(meatBefore) || float.IsInfinity(meatBefore)) return false;
		if (!center.RemoveGoods(livestockGoodsId, count)) return false;
		meatProduced = center.AddGoodsReturningAccepted(meatGoodsId, expectedMeat);
		if (meatProduced >= expectedMeat - TradeCenter.AcceptedEpsilon) return true;

		center.inventory[livestockGoodsId] = rawLivestockBefore;
		center.inventory[meatGoodsId] = meatBefore;
		if (!hadLivestock) center.inventory.Remove(livestockGoodsId);
		if (!hadMeat) center.inventory.Remove(meatGoodsId);
		meatProduced = 0f;
		return false;
	}
}
}
