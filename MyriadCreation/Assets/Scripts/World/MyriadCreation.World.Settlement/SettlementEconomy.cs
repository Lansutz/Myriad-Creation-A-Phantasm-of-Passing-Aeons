using System;

namespace MyriadCreation.World.Settlement
{
public static class SettlementEconomy
{
	/// <summary>
	/// 读取聚落本地经济。storageCapacity 由模拟层按建筑定义提供，World 不反向依赖 Content；
	/// 未提供时仅保留旧式块树世界的兼容读数。
	/// </summary>
	public static SettlementEconomySnapshot Read(SettlementData settlement,
		Func<SettlementBlock, float> storageCapacity = null)
	{
		if (settlement == null)
		{
			return default;
		}
		SettlementBlock block = settlement.GetBlock(SettlementBlockKind.Market);
		SettlementBlock block3 = settlement.GetBlock(SettlementBlockKind.Workshop);
		SettlementBlock block4 = settlement.GetBlock(SettlementBlockKind.RoadNetwork);
		SettlementBlock block5 = settlement.GetBlock(SettlementBlockKind.Port);
		float marketSize = 0f;
		if (block != null)
		{
			marketSize = (float)block.level * 120f + (float)CountAttachments(block, SettlementBlockSubtype.Stall) * 30f + (float)CountAttachments(block, SettlementBlockSubtype.Exchange) * 80f + (float)CountAttachments(block, SettlementBlockSubtype.Caravanserai) * 40f + settlement.population * 0.05f + settlement.development * 2f + settlement.tradePower * 0.5f;
		}
		float warehouseCapacity = GetWarehouseCapacity(settlement, storageCapacity);
		int productionSlots = 0;
		if (block3 != null)
		{
			productionSlots = Math.Max(1, block3.level) + CountAttachments(block3, SettlementBlockSubtype.Forge) + CountAttachments(block3, SettlementBlockSubtype.Kiln) + CountAttachments(block3, SettlementBlockSubtype.Loom) + CountAttachments(block3, SettlementBlockSubtype.WorkshopHall);
		}
		float num = 0f;
		if (block4 != null)
		{
			num += (float)block4.level * 0.2f + (float)CountAttachments(block4, SettlementBlockSubtype.Bridge) * 0.1f + (float)CountAttachments(block4, SettlementBlockSubtype.PostStation) * 0.05f + (float)CountAttachments(block4, SettlementBlockSubtype.Causeway) * 0.05f;
		}
		if (block5 != null)
		{
			num += (float)block5.level * 0.25f + (float)CountAttachments(block5, SettlementBlockSubtype.Pier) * 0.05f + (float)CountAttachments(block5, SettlementBlockSubtype.Crane) * 0.05f;
		}
		num = Math.Min(num, 1.5f);
		return new SettlementEconomySnapshot(block != null, marketSize, warehouseCapacity, productionSlots, num);
	}

	public static float GetMarketSize(SettlementData settlement)
	{
		return Read(settlement).marketSize;
	}

	public static float GetWarehouseCapacity(SettlementData settlement,
		Func<SettlementBlock, float> storageCapacity = null)
	{
		if (settlement == null) return 0f;
		if (storageCapacity == null) return GetLegacyWarehouseCapacity(settlement);

		// 本地市场是所有非国库实货的汇总库存，区域 TradeCenter 则另按货类分库；
		// 两者库存不同，但容量都必须来自同一批真实宿主，不能各自维护建筑公式。
		bool hasDefinedStorage = false;
		float total = 0f;
		foreach (SettlementBlock host in settlement.GetBlocks(SettlementBlockKind.Warehouse))
		{
			if (host == null) continue;
			bool validFacility = false;
			if (settlement.facilities != null)
			{
				foreach (FacilityData facility in settlement.facilities)
				{
					if (facility == null || facility.facilityType != FacilityType.Warehouse
						|| !string.Equals(facility.hostBlockId, host.blockId, StringComparison.Ordinal)) continue;
					hasDefinedStorage = true;
					if (facility.constructionState == ConstructionState.Complete
						&& facility.damageState != FacilityDamageState.Disabled
						&& facility.damageState != FacilityDamageState.Destroyed)
						validFacility = true;
				}
			}
			// 有建筑定义 id 的节点即使设施已失效，也留在新模型中，避免回退公式让容量复活。
			hasDefinedStorage |= host.buildingDefId >= 0;
			if (!validFacility || !host.enabled) continue;
			total += Math.Max(0f, storageCapacity(host));
		}
		return hasDefinedStorage ? total : GetLegacyWarehouseCapacity(settlement);
	}

	private static float GetLegacyWarehouseCapacity(SettlementData settlement)
	{
		SettlementBlock host = settlement.GetBlock(SettlementBlockKind.Warehouse);
		if (host == null) return 0f;
		return 800f * Math.Max(1, host.level)
			+ CountAttachments(host, SettlementBlockSubtype.Granary) * 400f
			+ CountAttachments(host, SettlementBlockSubtype.Depot) * 600f
			+ CountAttachments(host, SettlementBlockSubtype.Cellar) * 200f;
	}

	public static int GetProductionSlots(SettlementData settlement)
	{
		return Read(settlement).productionSlots;
	}

	public static float GetTradeConnectivity(SettlementData settlement)
	{
		return Read(settlement).tradeConnectivity;
	}

	public static int CountAttachments(SettlementBlock block, SettlementBlockSubtype subtype)
	{
		if (block?.children == null)
		{
			return 0;
		}
		int num = 0;
		foreach (SettlementBlock child in block.children)
		{
			if (child != null)
			{
				if (child.subtype == subtype)
				{
					num++;
				}
				num += CountAttachments(child, subtype);
			}
		}
		return num;
	}
}
}
