using System.Collections.Generic;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.WorldState;
using UnityEngine;
using MyriadCreation.Content.Definitions;

namespace MyriadCreation.Simulation.Units
{
public static class TreasuryLedger
{
	public static TreasuryVault NationalVault(RealmData realm)
	{
		if (realm == null)
		{
			return null;
		}
		if (realm.currencySystem == null)
		{
			realm.currencySystem = new CurrencySystem();
		}
		if (realm.currencySystem.vault == null)
		{
			realm.currencySystem.vault = new TreasuryVault();
		}
		return realm.currencySystem.vault;
	}

	public static int SelectCurrencyGoodsId(IReadOnlyDictionary<int, GoodsDef> goodsDefs)
	{
		if (goodsDefs == null)
		{
			return -1;
		}
		int num = -1;
		float metalValue = -1f;
		int num2 = -1;
		foreach (KeyValuePair<int, GoodsDef> goodsDef in goodsDefs)
		{
			GoodsDef value = goodsDef.Value;
			if (value.category == GameEnums.GoodsCategory.Metal && value.baseValue > metalValue)
			{
				metalValue = value.baseValue;
				num = goodsDef.Key;
			}
			if (value.category == GameEnums.GoodsCategory.Gem && num2 < 0)
			{
				num2 = goodsDef.Key;
			}
		}
		if (num < 0)
		{
			return num2;
		}
		return num;
	}

	public static int SelectFoodGoodsId(IReadOnlyDictionary<int, GoodsDef> goodsDefs)
	{
		if (goodsDefs == null)
		{
			return -1;
		}
		int num = -1;
		int num2 = -1;
		foreach (KeyValuePair<int, GoodsDef> goodsDef in goodsDefs)
		{
			GoodsDef value = goodsDef.Value;
			if (value.category == GameEnums.GoodsCategory.Food)
			{
				return goodsDef.Key;
			}
			if (value.category == GameEnums.GoodsCategory.Crop && num < 0)
			{
				num = goodsDef.Key;
			}
			if (value.category == GameEnums.GoodsCategory.Livestock && num2 < 0)
			{
				num2 = goodsDef.Key;
			}
		}
		if (num < 0)
		{
			return num2;
		}
		return num;
	}

	public static TradeCenter GetRegionalVault(GameWorld world, int regionId)
	{
		if ((Object)(object)world == (Object)null || world.tradeCenters == null || regionId < 0)
		{
			return null;
		}
		if (!world.tradeCenters.TryGetValue(regionId, out var value))
		{
			return null;
		}
		return value;
	}

	private static readonly Dictionary<int, List<TreasuryTransaction>> _history = new Dictionary<int, List<TreasuryTransaction>>();

	private const int HistoryLimit = 2000;

	/// <summary>记录一条真实国库流水；只用于只读收支报告，不参与结算。</summary>
	public static void Record(int realmId, int absoluteDay, float amount, string reason)
	{
		if (realmId < 0 || float.IsNaN(amount) || float.IsInfinity(amount) || Mathf.Abs(amount) < 0.0001f)
		{
			return;
		}
		if (!_history.TryGetValue(realmId, out List<TreasuryTransaction> list))
		{
			list = new List<TreasuryTransaction>();
			_history[realmId] = list;
		}
		list.Add(new TreasuryTransaction(absoluteDay, amount, reason));
		if (list.Count > HistoryLimit)
		{
			list.RemoveRange(0, list.Count - HistoryLimit);
		}
	}

	public static List<TreasuryTransaction> GetHistory(int realmId, int fromAbsoluteDay)
	{
		List<TreasuryTransaction> result = new List<TreasuryTransaction>();
		if (_history.TryGetValue(realmId, out List<TreasuryTransaction> list))
		{
			foreach (TreasuryTransaction transaction in list)
			{
				if (transaction.absoluteDay >= fromAbsoluteDay)
				{
					result.Add(transaction);
				}
			}
		}
		return result;
	}

	/// <summary>按 realmId 稳定次序捕获只读流水；不改变国库余额，也不在捕获时新增交易。</summary>
	public static List<TreasuryTransactionSaveData> CaptureHistory()
	{
		List<TreasuryTransactionSaveData> result = new List<TreasuryTransactionSaveData>();
		List<int> realmIds = new List<int>(_history.Keys);
		realmIds.Sort();
		for (int i = 0; i < realmIds.Count; i++)
		{
			int realmId = realmIds[i];
			List<TreasuryTransaction> list = _history[realmId];
			for (int j = 0; j < list.Count; j++)
			{
				TreasuryTransaction transaction = list[j];
				result.Add(new TreasuryTransactionSaveData
				{
					realmId = realmId,
					absoluteDay = transaction.absoluteDay,
					amount = transaction.amount,
					reason = transaction.reason ?? ""
				});
			}
		}
		return result;
	}

	/// <summary>旧档 null 恢复空表；恢复只重建报告凭据，绝不再次修改 treasury 或实物库存。</summary>
	public static void RestoreHistory(List<TreasuryTransactionSaveData> saved)
	{
		ClearHistory();
		if (saved == null) return;
		for (int i = 0; i < saved.Count; i++)
		{
			TreasuryTransactionSaveData transaction = saved[i];
			if (transaction == null || transaction.realmId < 0
				|| float.IsNaN(transaction.amount) || float.IsInfinity(transaction.amount)) continue;
			Record(transaction.realmId, transaction.absoluteDay, transaction.amount, transaction.reason ?? "");
		}
	}

	public static void ClearHistory()
	{
		_history.Clear();
	}

	public static bool TryPay(RealmData realm, GameWorld world, UnitFundingSource source, int regionId, IReadOnlyDictionary<int, GoodsDef> goodsDefs, UnitProvisioningCost cost, int payerCharacterId, out UnitFunding funding, out string reason)
	{
		reason = "";
		funding = new UnitFunding
		{
			source = source,
			payerCharacterId = payerCharacterId,
			foodGoodsId = cost.foodGoodsId,
			currencyGoodsId = cost.currencyGoodsId
		};
		if (cost.horses < 0)
		{
			reason = "马匹数量非法";
			return false;
		}
		if (cost.packAnimals < 0)
		{
			reason = "驮畜数量非法";
			return false;
		}
		bool hasPackAnimalRequests = cost.packAnimalRequests != null && cost.packAnimalRequests.Count > 0;
		if (hasPackAnimalRequests && (cost.horses > 0 || cost.packAnimals > 0))
		{
			reason = "多物种清单不能与旧马匹或单物种批次同时请求";
			return false;
		}
		if (hasPackAnimalRequests)
		{
			HashSet<int> requestedGoods = new HashSet<int>();
			for (int i = 0; i < cost.packAnimalRequests.Count; i++)
			{
				PackAnimalProvisioningRequest request = cost.packAnimalRequests[i];
				if (request == null)
				{
					reason = "多物种清单包含空项目";
					return false;
				}
				if (request.count <= 0)
				{
					reason = "多物种清单数量必须为正整数";
					return false;
				}
				if (!PackAnimalGoods.TryGetKind(request.goodsId, out _))
				{
					reason = "多物种清单包含非驮畜物产";
					return false;
				}
				if (!requestedGoods.Add(request.goodsId))
				{
					reason = "多物种清单货号重复";
					return false;
				}
			}
		}
		if (cost.horses > 0 && cost.packAnimals > 0)
		{
			reason = "旧马匹批次与通用驮畜批次不能同时请求";
			return false;
		}
		if (cost.packAnimals > 0 && !PackAnimalGoods.TryGetKind(cost.packAnimalGoodsId, out _))
		{
			reason = "驮畜物产未注册为可装备驮畜";
			return false;
		}
		funding.horseGoodsId = cost.horses > 0 ? UnitProvisioningCost.HorseGoodsId : UnitProvisioningCost.InvalidGoodsId;
		funding.packAnimalGoodsId = cost.packAnimals > 0
			? cost.packAnimalGoodsId : UnitProvisioningCost.InvalidGoodsId;
		if (cost.money <= 0f && cost.food <= 0f && cost.horses <= 0 && cost.packAnimals <= 0
			&& !hasPackAnimalRequests)
		{
			return true;
		}
		if (realm == null)
		{
			reason = "没有政权金库";
			return false;
		}
		if (funding.currencyGoodsId < 0)
		{
			funding.currencyGoodsId = SelectCurrencyGoodsId(goodsDefs);
		}
		if (funding.foodGoodsId < 0)
		{
			funding.foodGoodsId = SelectFoodGoodsId(goodsDefs);
		}
		// 结算前必须拿到真实物产 id：粮食没有别的兜底（没有"国库粮食账本"），拿不到就不能假成功；
		// 货币则允许在没有任何货币物产时回退到 realm.treasury 旧账本（见 TryPayNational）。
		if (cost.food > 0f && funding.foodGoodsId < 0)
		{
			reason = "缺少粮食物产";
			return false;
		}
		// 钱粮与动物若错误地指向同一货号，分别验货会让同一批库存被重复授权。
		if ((cost.food > 0f && UsesAnimalGoods(cost, funding.foodGoodsId))
			|| (cost.money > 0f && UsesAnimalGoods(cost, funding.currencyGoodsId)))
		{
			reason = "驮畜与钱粮不能共用同一物产货号";
			return false;
		}
		switch (source)
		{
		case UnitFundingSource.Personal:
		case UnitFundingSource.Household:
			// 个人/家族钱包尚未接入（CharacterData 无可用账户结算），不能凭空记账。
			// 先由国家金库垫付；国库没有实物粮草时回退区域库（生成局的城/省库有粮），
			// 并把 funding.source 回写成真实付款方——否则传令官/队伍会"根本发不出"。
			{
				funding.source = UnitFundingSource.NationalTreasury;
				if (TryPayNational(realm, funding, cost, out reason))
				{
					reason = "";
					return true;
				}
				TradeCenter fallbackVault = GetRegionalVault(world, regionId);
				if (fallbackVault != null && CanPayFromRegional(fallbackVault, funding, cost))
				{
					SpendRegional(fallbackVault, funding, cost);
					funding.source = UnitFundingSource.CityTreasury;
					funding.moneyPaid = cost.money;
					funding.foodPaid = cost.food;
					funding.horsesPaid = cost.horses;
					funding.packAnimalsPaid = cost.packAnimals;
					RecordPackAnimalPayments(funding, cost);
					reason = "";
					return true;
				}
				return false;
			}
		case UnitFundingSource.CityTreasury:
		case UnitFundingSource.ProvinceTreasury:
		{
			TradeCenter regionalVault = GetRegionalVault(world, regionId);
			if (regionalVault != null && CanPayFromRegional(regionalVault, funding, cost))
			{
				SpendRegional(regionalVault, funding, cost);
				funding.moneyPaid = cost.money;
				funding.foodPaid = cost.food;
				funding.horsesPaid = cost.horses;
				funding.packAnimalsPaid = cost.packAnimals;
				RecordPackAnimalPayments(funding, cost);
				return true;
			}
			if (TryPayNational(realm, funding, cost, out reason))
			{
				// 实际是国库付的，来源必须回写，避免 UI/统计把账记在城库/省库上。
				funding.source = UnitFundingSource.NationalTreasury;
				reason = "";
				return true;
			}
			if (string.IsNullOrEmpty(reason))
			{
				reason = ((source == UnitFundingSource.CityTreasury) ? "城库货物不足" : "省库货物不足");
			}
			return false;
		}
		default:
			return TryPayNational(realm, funding, cost, out reason);
		}
	}

	private static bool UsesAnimalGoods(UnitProvisioningCost cost, int goodsId)
	{
		if (goodsId < 0) return false;
		if (cost.horses > 0 && goodsId == UnitProvisioningCost.HorseGoodsId) return true;
		if (cost.packAnimals > 0 && goodsId == cost.packAnimalGoodsId) return true;
		if (cost.packAnimalRequests == null) return false;
		for (int i = 0; i < cost.packAnimalRequests.Count; i++)
		{
			PackAnimalProvisioningRequest request = cost.packAnimalRequests[i];
			if (request != null && request.count > 0 && request.goodsId == goodsId) return true;
		}
		return false;
	}

	/// <summary>只有付款成功后才把请求清单复制为实际支付事实；非清单请求保持 null。</summary>
	private static void RecordPackAnimalPayments(UnitFunding funding, UnitProvisioningCost cost)
	{
		if (cost.packAnimalRequests == null || cost.packAnimalRequests.Count == 0)
		{
			funding.packAnimalPayments = null;
			return;
		}
		funding.packAnimalPayments = new List<PackAnimalPayment>(cost.packAnimalRequests.Count);
		for (int i = 0; i < cost.packAnimalRequests.Count; i++)
		{
			PackAnimalProvisioningRequest request = cost.packAnimalRequests[i];
			funding.packAnimalPayments.Add(new PackAnimalPayment
			{
				goodsId = request.goodsId,
				count = request.count
			});
		}
	}

	private static bool CanPayFromRegional(TradeCenter tc, UnitFunding funding, UnitProvisioningCost cost)
	{
		if (tc == null || tc.inventory == null)
		{
			return false;
		}
		if (cost.money > 0f)
		{
			if (funding.currencyGoodsId < 0)
			{
				return false;
			}
			if (!tc.inventory.TryGetValue(funding.currencyGoodsId, out var value))
			{
				return false;
			}
			if (value + 0.0001f < cost.money)
			{
				return false;
			}
		}
		if (cost.food > 0f)
		{
			if (funding.foodGoodsId < 0)
			{
				return false;
			}
			if (!tc.inventory.TryGetValue(funding.foodGoodsId, out var value2))
			{
				return false;
			}
			if (value2 + 0.0001f < cost.food)
			{
				return false;
			}
		}
		if (cost.horses > 0)
		{
			if (!tc.inventory.TryGetValue(UnitProvisioningCost.HorseGoodsId, out float horses)
				|| float.IsNaN(horses) || float.IsInfinity(horses) || horses + 0.0001f < cost.horses)
				return false;
		}
		if (cost.packAnimals > 0)
		{
			if (!tc.inventory.TryGetValue(cost.packAnimalGoodsId, out float packAnimals)
				|| float.IsNaN(packAnimals) || float.IsInfinity(packAnimals)
				|| packAnimals + 0.0001f < cost.packAnimals) return false;
		}
		if (cost.packAnimalRequests != null)
		{
			for (int i = 0; i < cost.packAnimalRequests.Count; i++)
			{
				PackAnimalProvisioningRequest request = cost.packAnimalRequests[i];
				if (!tc.inventory.TryGetValue(request.goodsId, out float packAnimals)
					|| float.IsNaN(packAnimals) || float.IsInfinity(packAnimals)
					|| packAnimals + 0.0001f < request.count) return false;
			}
		}
		return true;
	}

	private static void SpendRegional(TradeCenter tc, UnitFunding funding, UnitProvisioningCost cost)
	{
		if (cost.money > 0f)
		{
			tc.inventory[funding.currencyGoodsId] = tc.inventory[funding.currencyGoodsId] - cost.money;
			if (tc.inventory[funding.currencyGoodsId] <= 0.0001f)
			{
				tc.inventory.Remove(funding.currencyGoodsId);
			}
		}
		if (cost.food > 0f)
		{
			tc.inventory[funding.foodGoodsId] = tc.inventory[funding.foodGoodsId] - cost.food;
			if (tc.inventory[funding.foodGoodsId] <= 0.0001f)
			{
				tc.inventory.Remove(funding.foodGoodsId);
			}
		}
		if (cost.horses > 0)
		{
			tc.inventory[UnitProvisioningCost.HorseGoodsId] -= cost.horses;
			if (tc.inventory[UnitProvisioningCost.HorseGoodsId] <= 0.0001f)
				tc.inventory.Remove(UnitProvisioningCost.HorseGoodsId);
		}
		if (cost.packAnimals > 0)
		{
			tc.inventory[cost.packAnimalGoodsId] -= cost.packAnimals;
			if (tc.inventory[cost.packAnimalGoodsId] <= 0.0001f)
				tc.inventory.Remove(cost.packAnimalGoodsId);
		}
		if (cost.packAnimalRequests != null)
		{
			for (int i = 0; i < cost.packAnimalRequests.Count; i++)
			{
				PackAnimalProvisioningRequest request = cost.packAnimalRequests[i];
				tc.inventory[request.goodsId] -= request.count;
				if (tc.inventory[request.goodsId] <= 0.0001f)
					tc.inventory.Remove(request.goodsId);
			}
		}
	}

	private static bool TryPayNational(RealmData realm, UnitFunding funding, UnitProvisioningCost cost, out string reason)
	{
		reason = "";
		TreasuryVault treasuryVault = NationalVault(realm);
		// D43：货币唯一真源是 realm.treasury。vault 里的货币物产是储备，不是第二本可支付余额；
		// 粮草仍从 vault 扣（它本来就是货物账）。
		if (cost.money > 0f && realm.treasury + 0.0001f < cost.money)
		{
			reason = "国库不足";
			return false;
		}
		// 所有实物先核验再支出，缺马不能留下已经扣除的货币或口粮。
		if (cost.food > 0f && (funding.foodGoodsId < 0 || !treasuryVault.Has(funding.foodGoodsId, cost.food)))
		{
			reason = "国库粮草货物不足";
			return false;
		}
		if (cost.horses > 0 && !treasuryVault.Has(UnitProvisioningCost.HorseGoodsId, cost.horses))
		{
			reason = "国库马匹货物不足";
			return false;
		}
		if (cost.packAnimals > 0 && !treasuryVault.Has(cost.packAnimalGoodsId, cost.packAnimals))
		{
			reason = "国库驮畜货物不足";
			return false;
		}
		if (cost.packAnimalRequests != null)
		{
			for (int i = 0; i < cost.packAnimalRequests.Count; i++)
			{
				PackAnimalProvisioningRequest request = cost.packAnimalRequests[i];
				if (!treasuryVault.Has(request.goodsId, request.count))
				{
					reason = "国库多物种驮畜货物不足";
					return false;
				}
			}
		}
		if (cost.money > 0f) RealmTreasury.Spend(realm, cost.money);
		if (cost.food > 0f) treasuryVault.TrySpend(funding.foodGoodsId, cost.food);
		if (cost.horses > 0) treasuryVault.TrySpend(UnitProvisioningCost.HorseGoodsId, cost.horses);
		if (cost.packAnimals > 0) treasuryVault.TrySpend(cost.packAnimalGoodsId, cost.packAnimals);
		if (cost.packAnimalRequests != null)
		{
			for (int i = 0; i < cost.packAnimalRequests.Count; i++)
			{
				PackAnimalProvisioningRequest request = cost.packAnimalRequests[i];
				treasuryVault.TrySpend(request.goodsId, request.count);
			}
		}
		funding.moneyPaid = cost.money;
		funding.foodPaid = ((cost.food > 0f && funding.foodGoodsId >= 0) ? cost.food : 0f);
		funding.horsesPaid = cost.horses;
		funding.packAnimalsPaid = cost.packAnimals;
		RecordPackAnimalPayments(funding, cost);
		return true;
	}
}
}
