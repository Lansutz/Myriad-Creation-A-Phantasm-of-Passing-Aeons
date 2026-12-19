using System;
using System.Collections.Generic;

namespace MyriadCreation.World.Settlement;

public sealed class SettlementMarket
{
	public readonly Dictionary<int, float> inventory = new Dictionary<int, float>();

	public readonly Dictionary<int, float> demand = new Dictionary<int, float>();

	public readonly Dictionary<int, float> supply = new Dictionary<int, float>();

	public float capacity;

	public SettlementMarket(float capacity)
	{
		this.capacity = float.IsNaN(capacity) || float.IsInfinity(capacity)
			? 0f : Math.Max(0f, capacity);
	}

	private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

	public float TotalStock()
	{
		float num = 0f;
		foreach (KeyValuePair<int, float> item in inventory)
		{
			num += item.Value;
		}
		return num;
	}

	public float GetStock(int goodsId)
	{
		return inventory.GetValueOrDefault(goodsId, 0f);
	}

	public bool AddStock(int goodsId, float amount)
	{
		if (goodsId < 0 || !IsFinite(amount) || amount <= 0f || !IsFinite(capacity)) return false;
		float total = TotalStock();
		float stock = GetStock(goodsId);
		float resultingTotal = total + amount;
		float resultingStock = stock + amount;
		if (!IsFinite(total) || !IsFinite(stock) || total < 0f || stock < 0f
			|| !IsFinite(resultingTotal) || !IsFinite(resultingStock)
			|| resultingTotal > capacity + 0.0001f) return false;
		inventory[goodsId] = resultingStock;
		return true;
	}

	public bool TryTake(int goodsId, float amount)
	{
		if (goodsId < 0 || !IsFinite(amount) || amount <= 0f) return false;
		float stock = GetStock(goodsId);
		if (!IsFinite(stock) || stock < 0f || stock + 0.0001f < amount) return false;
		inventory[goodsId] = stock - amount;
		if (inventory[goodsId] <= 1E-05f)
		{
			inventory.Remove(goodsId);
		}
		return true;
	}

	public float GetPrice(int goodsId, float baseValue)
	{
		float valueOrDefault = supply.GetValueOrDefault(goodsId, 0f);
		float valueOrDefault2 = demand.GetValueOrDefault(goodsId, 0f);
		float num = 0f;
		foreach (KeyValuePair<int, float> item in supply)
		{
			if (item.Key != goodsId)
			{
				num += item.Value * 0.5f;
			}
		}
		float num2 = DerivedEconomicProperties.Scarcity(valueOrDefault, valueOrDefault2, num);
		float num3 = valueOrDefault2 / (valueOrDefault + 1f);
		return Math.Max(0.01f, baseValue * (1f + num2 + 0.5f * num3));
	}
}

/// <summary>固定市场的形成只接受人口与真实成交证据，不读年份或随机概率。</summary>
public static class SettlementMarketEmergence
{
	public const float FormationPopulation = 50f;

	/// <summary>实际交付价值转化为贸易积累的比例；只由真实货物流入驱动。</summary>
	public const float TradePowerPerDeliveredValue = 0.01f;

	/// <summary>只累计真实交换证据；固定市场仍由 TryForm 按人口与交付门槛单独判定。</summary>
	public static void RecordExchange(SettlementData settlement, float deliveredValue)
	{
		if (settlement == null || settlement.IsRuined || deliveredValue <= 0f
			|| float.IsNaN(deliveredValue) || float.IsInfinity(deliveredValue)) return;
		float current = float.IsNaN(settlement.tradePower) || float.IsInfinity(settlement.tradePower)
			? 0f : Math.Max(0f, settlement.tradePower);
		settlement.tradePower = current + deliveredValue * TradePowerPerDeliveredValue;
	}

	/// <summary>返回本次是否补建了市场状态；已有市场及其库存原样保留。</summary>
	public static bool TryForm(SettlementData settlement, float deliveredValue,
		Func<SettlementBlock, float> storageCapacity = null)
	{
		if (settlement == null || settlement.IsRuined || deliveredValue <= 0f
			|| settlement.population < FormationPopulation) return false;
		bool created = !settlement.hasMarket || settlement.market == null;
		settlement.hasMarket = true;
		settlement.GetOrCreateMarket(storageCapacity);
		return created;
	}
}
