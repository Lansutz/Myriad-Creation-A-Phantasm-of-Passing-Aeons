// 仅供 v27 之前、未覆盖畜牧行为的验证工程适配最新 EconomyManager／BuildingSystem 签名。
// v27 本身不得引用本文件；真实行为由 LivestockProduction.cs 直接编译验证。
using System.Collections.Generic;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Data;
using MyriadCreation.Simulation.State;

namespace MyriadCreation.Simulation.Systems
{
public static class LivestockProduction
{
	public const int PastureBuildingId = 107;
	public const int PastureManagementInnovationId = 2215;
	public const int CattleGoodsId = 21;
	public const int SheepGoodsId = 22;
	public const int CattleDomesticationInnovationId = 971;
	public const int SheepDomesticationInnovationId = 970;
	public const int FeedGoodsId = 0;
	public const float PastureCapacityPerBuilding = 100f;
	public const float NaturalDeathRatePerDay = 0.0001f;
	public const float StarvationDeathRatePerDay = 0.01f;
	public const float SlaughterMeatPerHead = 1f;

	public static bool CanSupportPasture(TileData tile) => tile.exists && tile.isLand;

	public static float ManagedCapacity(TileData[] tiles, BuildingSystem buildings,
		InnovationTree innovations, int regionId, int goodsId, int requiredRealmId = -1) => 0f;

	public static float ProcessRegion(TradeCenter center, float cattleCapacity,
		float sheepCapacity, float days, out float feedConsumed, out float deaths)
	{
		feedConsumed = 0f;
		deaths = 0f;
		return 0f;
	}

	public static bool TrySlaughter(TradeCenter center,
		IReadOnlyDictionary<int, GoodsDef> goodsDefs, int livestockGoodsId,
		int count, out float meatProduced)
	{
		meatProduced = 0f;
		return false;
	}
}
}
