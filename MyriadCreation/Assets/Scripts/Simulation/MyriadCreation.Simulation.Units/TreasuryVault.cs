using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyriadCreation.Simulation.Units
{
[Serializable]
public class TreasuryVault
{
	public List<TreasuryGoodsStack> goods = new List<TreasuryGoodsStack>();

	public bool legacyCurrencyMigrated;

	/// <summary>旧国库缺省 false，保持旧无限容量；首次出现真实金库后由 EconomyManager 切换。</summary>
	public bool useFacilityStorage;

	/// <summary>真实金库容量；只在 useFacilityStorage=true 时限制新增入库，不裁剪既有库存。</summary>
	public float storageCapacity;

	public float Get(int goodsId)
	{
		// 0 号是粮食（合法物产），"无效"用 -1
		if (goodsId < 0 || goods == null)
		{
			return 0f;
		}
		float num = 0f;
		for (int i = 0; i < goods.Count; i++)
		{
			if (goods[i].goodsId == goodsId)
			{
				num += goods[i].amount;
			}
		}
		return num;
	}

	public bool Has(int goodsId, float amount)
	{
		if (amount <= 0f)
		{
			return true;
		}
		return Get(goodsId) + 0.0001f >= amount;
	}

	/// <summary>兼容旧调用；正数可能部分入库，调用方需要守恒时应直接使用 AddReturningAccepted。</summary>
	public void Add(int goodsId, float amount)
	{
		if (amount > 0f)
		{
			AddReturningAccepted(goodsId, amount);
			return;
		}
		AddUnchecked(goodsId, amount);
	}

	/// <summary>返回实际入库量；容量调低不会删除既有超装库存，只会拒绝之后的新增。</summary>
	public float AddReturningAccepted(int goodsId, float amount)
	{
		if (goodsId < 0 || amount <= 0f) return 0f;
		float room = useFacilityStorage ? Mathf.Max(0f, storageCapacity - Total()) : amount;
		float accepted = Mathf.Min(amount, room);
		if (accepted > 0f) AddUnchecked(goodsId, accepted);
		return accepted;
	}

	private void AddUnchecked(int goodsId, float amount)
	{
		// 0 号是粮食（合法物产），"无效"用 -1
		if (goodsId < 0 || Mathf.Approximately(amount, 0f)) return;
		if (goods == null) goods = new List<TreasuryGoodsStack>();
		for (int i = 0; i < goods.Count; i++)
		{
			TreasuryGoodsStack value = goods[i];
			if (value.goodsId == goodsId)
			{
				value.amount = Mathf.Max(0f, value.amount + amount);
				goods[i] = value;
				return;
			}
		}
		if (amount > 0f) goods.Add(new TreasuryGoodsStack(goodsId, amount));
	}

	public bool TrySpend(int goodsId, float amount)
	{
		if (amount <= 0f)
		{
			return true;
		}
		if (goodsId < 0)
		{
			return false;
		}
		if (Get(goodsId) + 0.0001f < amount)
		{
			return false;
		}
		float num = amount;
		int num2 = goods.Count - 1;
		while (num2 >= 0 && num > 1E-05f)
		{
			TreasuryGoodsStack value = goods[num2];
			if (value.goodsId == goodsId)
			{
				float num3 = Mathf.Min(value.amount, num);
				value.amount -= num3;
				num -= num3;
				if (value.amount <= 0.0001f)
				{
					goods.RemoveAt(num2);
				}
				else
				{
					goods[num2] = value;
				}
			}
			num2--;
		}
		return true;
	}

	public float Total()
	{
		float num = 0f;
		if (goods == null)
		{
			return num;
		}
		for (int i = 0; i < goods.Count; i++)
		{
			num += goods[i].amount;
		}
		return num;
	}

	public float CurrencyAmount(int currencyGoodsId)
	{
		return Get(currencyGoodsId);
	}

	public void Clear()
	{
		goods?.Clear();
		legacyCurrencyMigrated = false;
	}
}
}
