using System;
using System.Collections.Generic;
using MyriadCreation.Core.Data;
using UnityEngine;
using MyriadCreation.Content.Definitions;

namespace MyriadCreation.Simulation.State
{
public class TradeCenter
{
	public int regionId;

	public string centerName;

	public int centerTileIndex;

	[NonSerialized]
	public Dictionary<int, float> inventory = new Dictionary<int, float>();

	public float inventoryCapacity = 10000f;

	/// <summary>真实世界使用分类实体仓储；旧档缺省 false，继续沿用旧总容量公式直到出现真实仓储。</summary>
	public bool useFacilityStorage;

	/// <summary>无粮仓时的临时口粮堆场容量。</summary>
	public float foodStorageCapacity = 1000f;

	/// <summary>盐没有临时专用仓，需真实盐仓／盐库提供容量。</summary>
	public float saltStorageCapacity;

	/// <summary>普通货物的临时堆场容量；初始货币储备不会因此堵死全部建材入库。</summary>
	public float goodsStorageCapacity = 2000f;

	[NonSerialized]
	private HashSet<int> _edibleGoods = new HashSet<int> { 0, 1, 2, 10 };

	public List<TradeRoute> tradeRoutes = new List<TradeRoute>();

	[NonSerialized]
	public Dictionary<int, float> localDemand = new Dictionary<int, float>();

	[NonSerialized]
	public Dictionary<int, float> localSupply = new Dictionary<int, float>();

	public float GetGoodsPrice(int goodsId, Dictionary<int, GoodsDef> goodsDefs)
	{
		if (!goodsDefs.TryGetValue(goodsId, out var value))
		{
			return 1f;
		}
		float valueOrDefault = inventory.GetValueOrDefault(goodsId, 0f);
		float valueOrDefault2 = localDemand.GetValueOrDefault(goodsId, 0f);
		float valueOrDefault3 = localSupply.GetValueOrDefault(goodsId, 0f);
		float num = ((valueOrDefault3 > 0f) ? (valueOrDefault2 / Mathf.Max(0.01f, valueOrDefault3)) : 2f);
		num = Mathf.Clamp(num, 0.2f, 5f);
		float num2 = Mathf.Clamp(1.5f - valueOrDefault / Mathf.Max(1f, inventoryCapacity), 0.3f, 1.5f);
		return value.baseValue * num * num2;
	}

	/// <summary>整单入库判定容差：实际入库量与申请量相差不超过该值即视为整单成功。</summary>
	public const float AcceptedEpsilon = 0.001f;

	/// <summary>
	/// 把 goodsId 的 amount 入库，返回**实际入库量**（容量不足时返回剩余容量，即部分入账）。
	/// 调用方用返回值结算，超出的部分由调用方决定去向，不再出现"人以为失败了、货其实已部分进库"的歧义。
	/// </summary>
	public float AddGoodsReturningAccepted(int goodsId, float amount)
	{
		if (goodsId < 0 || amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount)) return 0f;
		float stock = inventory.GetValueOrDefault(goodsId, 0f);
		float accepted = Mathf.Min(amount, GetCapacityLeftForGoods(goodsId));
		float resultingStock = stock + accepted;
		if (accepted <= 0f || float.IsNaN(accepted) || float.IsInfinity(accepted)
			|| stock < 0f || float.IsNaN(stock) || float.IsInfinity(stock)
			|| float.IsNaN(resultingStock) || float.IsInfinity(resultingStock)) return 0f;
		inventory[goodsId] = resultingStock;
		return accepted;
	}

	public void ConfigureEdibleGoods(IEnumerable<int> goodsIds)
	{
		_edibleGoods = new HashSet<int>();
		if (goodsIds == null) return;
		foreach (int goodsId in goodsIds)
			if (goodsId >= 0) _edibleGoods.Add(goodsId);
	}

	private bool IsEdible(int goodsId) => _edibleGoods != null && _edibleGoods.Contains(goodsId);

	public float GetCapacityLeftForGoods(int goodsId)
	{
		if (!useFacilityStorage) return Mathf.Max(0f, inventoryCapacity - GetTotalInventory());
		if (goodsId == 3) return Mathf.Max(0f, saltStorageCapacity - GetSaltStock());
		if (IsEdible(goodsId)) return Mathf.Max(0f, foodStorageCapacity - GetEdibleStock());
		return Mathf.Max(0f, goodsStorageCapacity - GetGeneralGoodsStock());
	}

	public float GetEdibleStock()
	{
		float total = 0f;
		if (inventory == null || _edibleGoods == null) return total;
		foreach (int goodsId in _edibleGoods)
			total += Mathf.Max(0f, inventory.GetValueOrDefault(goodsId, 0f));
		return total;
	}

	public float GetSaltStock() => inventory == null ? 0f : Mathf.Max(0f, inventory.GetValueOrDefault(3, 0f));

	public float GetGeneralGoodsStock()
	{
		float total = 0f;
		if (inventory == null) return total;
		foreach (KeyValuePair<int, float> pair in inventory)
			if (pair.Value > 0f && pair.Key != 3 && !IsEdible(pair.Key)) total += pair.Value;
		return total;
	}

	/// <summary>
	/// 向后兼容的布尔版本：只有整单入库才返回 true；部分入库返回 false 但已收下的部分仍在库里
	/// （与旧实现一致），需要区分"部分入库 / 完全拒绝"时请用 AddGoodsReturningAccepted。
	/// </summary>
	public bool AddGoods(int goodsId, float amount)
	{
		if (amount <= 0f)
		{
			return amount >= 0f;
		}
		return AddGoodsReturningAccepted(goodsId, amount) >= amount - AcceptedEpsilon;
	}

	public bool RemoveGoods(int goodsId, float amount)
	{
		if (goodsId < 0 || amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount)) return false;
		float valueOrDefault = inventory.GetValueOrDefault(goodsId, 0f);
		if (valueOrDefault < amount || valueOrDefault < 0f
			|| float.IsNaN(valueOrDefault) || float.IsInfinity(valueOrDefault)) return false;
		inventory[goodsId] = valueOrDefault - amount;
		return true;
	}

	public float GetTotalInventory()
	{
		float num = 0f;
		foreach (KeyValuePair<int, float> item in inventory)
		{
			num += item.Value;
		}
		return num;
	}

	public void UpdateSupplyDemand(TileData[] tiles, Dictionary<int, GoodsDef> goodsDefs, int regionTileStart, int regionTileEnd)
	{
		localSupply.Clear();
		localDemand.Clear();
		for (int i = regionTileStart; i < regionTileEnd && i < tiles.Length; i++)
		{
			if (tiles[i].isLand)
			{
				float num = tiles[i].fertility * tiles[i].development * 0.5f;
				AddToDict(localSupply, 0, num);
				AddToDict(localSupply, 10, num * 0.8f);
				float regionPopulation = GetRegionPopulation(tiles, i);
				AddToDict(localDemand, 0, regionPopulation * 0.01f);
				AddToDict(localDemand, 3, regionPopulation * 0.002f);
				if (tiles[i].buildingLevels[1] > 0)
				{
					AddToDict(localSupply, 70, (float)tiles[i].buildingLevels[1] * 0.1f);
					AddToDict(localSupply, 31, (float)tiles[i].buildingLevels[1] * 0.2f);
				}
			}
		}
	}

	private float GetRegionPopulation(TileData[] tiles, int tileIndex)
	{
		return PopulationLedger.TotalAt(tiles, tileIndex);
	}

	private void AddToDict(Dictionary<int, float> dict, int key, float value)
	{
		dict[key] = dict.GetValueOrDefault(key, 0f) + value;
	}
}
}
