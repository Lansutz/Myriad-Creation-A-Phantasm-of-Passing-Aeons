using System;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.Units;
using UnityEngine;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Simulation.State;

namespace MyriadCreation.Simulation.Systems
{
[Serializable]
public class CurrencySystem
{
	public GameEnums.CurrencyStage currentStage;

	public string currencyName = "";

	/// <summary>纸币锁定准备金中的真实金数量；已从可用国家金库移出，不是金库镜像。</summary>
	public float goldReserve;

	/// <summary>纸币锁定准备金中的真实银数量；已从可用国家金库移出，不是金库镜像。</summary>
	public float silverReserve;

	/// <summary>锁定准备金按发行时物产标准价值计算的面值支持额。</summary>
	public float paperReserveValue;

	/// <summary>旧档金银字段只估值一次，防止每次读档重复增加准备价值。</summary>
	public bool paperReserveValued;

	public float coinPurity = 1f;

	/// <summary>累计发行纸币面值；支付余额仍只读 realm.treasury。</summary>
	public float paperMoneyInCirculation;

	/// <summary>已铸硬币的面值总量；不代表另一份可支付余额，支付仍只读 realm.treasury。</summary>
	public float mintedCoinInCirculation;

	public float inflationRate;

	public TreasuryVault vault = new TreasuryVault();

	public const int CoinageInnovationId = 701;
	public const int PaperMoneyInnovationId = 703;
	public const int GoldGoodsId = 60;
	public const int SilverGoodsId = 61;
	public const float PaperReserveMultiplier = 3f;
	public const float MinCoinPurity = 0.1f;
	private const float Epsilon = 0.0001f;

	public float GetCurrencyValue()
	{
		EnsurePaperReserveValue(null, null);
		switch (currentStage)
		{
			case GameEnums.CurrencyStage.Barter:
			case GameEnums.CurrencyStage.Bullion:
				return 1f;
			case GameEnums.CurrencyStage.MintedCoin:
				return coinPurity;
			case GameEnums.CurrencyStage.PaperMoney:
				return Mathf.Clamp(paperReserveValue / Mathf.Max(1f, paperMoneyInCirculation), 0.01f, 2f);
			default:
				return 1f;
		}
	}

	/// <summary>革新只解锁铸币能力，不凭空发行货币；实际发行必须经 TryMintCoin 消耗真实金属。</summary>
	public bool UnlockCoinage()
	{
		if (currentStage >= GameEnums.CurrencyStage.MintedCoin) return false;
		currentStage = GameEnums.CurrencyStage.MintedCoin;
		if (string.IsNullOrEmpty(currencyName)) currencyName = "铸币";
		return true;
	}

	/// <summary>纸币革新只解锁发行能力，不增加国库、不移动金银，也不创造准备金。</summary>
	public bool UnlockPaperMoney()
	{
		if (currentStage != GameEnums.CurrencyStage.MintedCoin) return false;
		currentStage = GameEnums.CurrencyStage.PaperMoney;
		currencyName = "纸币";
		return true;
	}

	/// <summary>
	/// 把国家实物金库中的金属铸成面值货币。purity 是单位面值所含标准金属比例；
	/// 降低纯度后，同样金属可铸出更多面值，但不会增加实物财富。
	/// </summary>
	public bool TryMintCoin(RealmData realm, int metalGoodsId, float metalAmount,
		GoodsDef metalDef, out float faceValue, out string reason)
	{
		faceValue = 0f;
		reason = string.Empty;
		if (realm == null || !ReferenceEquals(realm.currencySystem, this))
		{
			reason = "政权与货币系统不匹配";
			return false;
		}
		if (currentStage < GameEnums.CurrencyStage.MintedCoin)
		{
			reason = "尚未解锁铸币";
			return false;
		}
		if (metalDef.goodsId != metalGoodsId
			|| metalDef.category != GameEnums.GoodsCategory.Metal || metalDef.baseValue <= 0f)
		{
			reason = "铸币原料必须是有效金属物产";
			return false;
		}
		TreasuryVault nationalVault = TreasuryLedger.NationalVault(realm);
		float amount = Mathf.Min(Mathf.Max(0f, metalAmount), nationalVault.Get(metalGoodsId));
		if (amount <= Epsilon)
		{
			reason = "国家实物金库缺少铸币金属";
			return false;
		}
		float purity = Mathf.Max(MinCoinPurity, coinPurity);
		faceValue = amount * metalDef.baseValue / purity;
		if (faceValue <= Epsilon || float.IsNaN(faceValue) || float.IsInfinity(faceValue)
			|| !nationalVault.TrySpend(metalGoodsId, amount))
		{
			faceValue = 0f;
			reason = "铸币金属结算失败";
			return false;
		}
		RealmTreasury.Add(realm, faceValue);
		mintedCoinInCirculation += faceValue;
		return true;
	}

	/// <summary>返回当前法令实际还能降低的纯度；纯查询，不改变货币状态。</summary>
	public float GetDebaseAmount(float purityReduction)
	{
		if (currentStage < GameEnums.CurrencyStage.MintedCoin
			|| float.IsNaN(purityReduction) || float.IsInfinity(purityReduction)
			|| purityReduction <= 0f) return 0f;
		float current = float.IsNaN(coinPurity) || float.IsInfinity(coinPurity)
			? 1f : Mathf.Clamp(coinPurity, MinCoinPurity, 1f);
		return Mathf.Max(0f, current - Mathf.Max(MinCoinPurity, current - purityReduction));
	}

	/// <summary>法令成功后调用的一次性纯度变化；返回是否真的发生贬损。</summary>
	public bool TryDebaseCoin(float purityReduction, out float actualReduction)
	{
		actualReduction = GetDebaseAmount(purityReduction);
		if (actualReduction <= Epsilon) return false;
		float current = float.IsNaN(coinPurity) || float.IsInfinity(coinPurity)
			? 1f : Mathf.Clamp(coinPurity, MinCoinPurity, 1f);
		coinPurity = current - actualReduction;
		float currentInflation = float.IsNaN(inflationRate) || float.IsInfinity(inflationRate)
			? 0f : Mathf.Max(0f, inflationRate);
		inflationRate = currentInflation + actualReduction * 0.5f;
		return true;
	}

	/// <summary>兼容旧直接调用；法令主链使用可查询结果的 TryDebaseCoin。</summary>
	public void DebaseCoin(float purityReduction)
	{
		TryDebaseCoin(purityReduction, out _);
	}

	/// <summary>
	/// 以真实金银准备金发行纸币。先使用既有准备金的未占用支持额度，再从国家金库锁定金属；
	/// 锁定后金库可用库存减少、准备金实物增加，支付只增加 realm.treasury。
	/// </summary>
	public bool TryIssuePaperMoney(RealmData realm, float requestedFaceValue,
		GoodsDef goldDef, GoodsDef silverDef, out float faceValue, out string reason)
	{
		faceValue = 0f;
		reason = string.Empty;
		if (realm == null || !ReferenceEquals(realm.currencySystem, this))
		{
			reason = "政权与货币系统不匹配";
			return false;
		}
		if (currentStage != GameEnums.CurrencyStage.PaperMoney)
		{
			reason = "尚未解锁纸币";
			return false;
		}
		if (float.IsNaN(requestedFaceValue) || float.IsInfinity(requestedFaceValue)
			|| requestedFaceValue <= Epsilon)
		{
			reason = "发行面值必须为正数";
			return false;
		}
		if (!IsReserveMetal(goldDef, GoldGoodsId) || !IsReserveMetal(silverDef, SilverGoodsId))
		{
			reason = "纸币准备金必须是有效金银物产";
			return false;
		}

		EnsurePaperReserveValue(goldDef, silverDef);
		SanitizePaperState();
		float previousExcessRatio = Mathf.Max(0f,
			paperMoneyInCirculation / Mathf.Max(Epsilon, paperReserveValue) - 1.5f);
		float supportedFace = paperReserveValue * PaperReserveMultiplier;
		float fromExistingReserve = Mathf.Min(requestedFaceValue,
			Mathf.Max(0f, supportedFace - paperMoneyInCirculation));
		float remaining = requestedFaceValue - fromExistingReserve;
		float issuedByNewMetal = 0f;
		TreasuryVault nationalVault = TreasuryLedger.NationalVault(realm);
		LockReserveMetal(nationalVault, goldDef, ref remaining, ref issuedByNewMetal, true);
		LockReserveMetal(nationalVault, silverDef, ref remaining, ref issuedByNewMetal, false);
		faceValue = fromExistingReserve + issuedByNewMetal;
		if (faceValue <= Epsilon || float.IsNaN(faceValue) || float.IsInfinity(faceValue))
		{
			faceValue = 0f;
			reason = "国家实物金库缺少可用金银准备金";
			return false;
		}

		RealmTreasury.Add(realm, faceValue);
		paperMoneyInCirculation += faceValue;
		float excessRatio = Mathf.Max(0f,
			paperMoneyInCirculation / Mathf.Max(Epsilon, paperReserveValue) - 1.5f);
		inflationRate = Mathf.Max(0f, inflationRate)
			+ Mathf.Max(0f, excessRatio - previousExcessRatio) * 0.1f;
		return true;
	}

	private void LockReserveMetal(TreasuryVault nationalVault, GoodsDef def,
		ref float remaining, ref float issuedFaceValue, bool gold)
	{
		if (remaining <= Epsilon) return;
		float facePerUnit = def.baseValue * PaperReserveMultiplier;
		if (facePerUnit <= Epsilon || float.IsNaN(facePerUnit) || float.IsInfinity(facePerUnit)) return;
		int goodsId = gold ? GoldGoodsId : SilverGoodsId;
		float amount = Mathf.Min(nationalVault.Get(goodsId), remaining / facePerUnit);
		if (amount <= Epsilon || float.IsNaN(amount) || float.IsInfinity(amount)) return;
		float reserveValue = amount * def.baseValue;
		float issued = amount * facePerUnit;
		if (reserveValue <= Epsilon || issued <= Epsilon
			|| float.IsNaN(reserveValue) || float.IsInfinity(reserveValue)
			|| float.IsNaN(issued) || float.IsInfinity(issued)
			|| !nationalVault.TrySpend(goodsId, amount)) return;
		if (gold) goldReserve += amount;
		else silverReserve += amount;
		paperReserveValue += reserveValue;
		issuedFaceValue += issued;
		remaining = Mathf.Max(0f, remaining - issued);
	}

	private static bool IsReserveMetal(GoodsDef def, int goodsId)
	{
		return def.goodsId == goodsId && def.category == GameEnums.GoodsCategory.Metal
			&& def.baseValue > 0f && !float.IsNaN(def.baseValue) && !float.IsInfinity(def.baseValue);
	}

	private void EnsurePaperReserveValue(GoodsDef? goldDef, GoodsDef? silverDef)
	{
		if (paperReserveValued) return;
		goldReserve = NonNegativeFinite(goldReserve);
		silverReserve = NonNegativeFinite(silverReserve);
		float goldValue = goldDef.HasValue && IsReserveMetal(goldDef.Value, GoldGoodsId)
			? goldDef.Value.baseValue : 100f;
		float silverValue = silverDef.HasValue && IsReserveMetal(silverDef.Value, SilverGoodsId)
			? silverDef.Value.baseValue : 15f;
		paperReserveValue = goldReserve * goldValue + silverReserve * silverValue;
		paperReserveValued = true;
	}

	private void SanitizePaperState()
	{
		goldReserve = NonNegativeFinite(goldReserve);
		silverReserve = NonNegativeFinite(silverReserve);
		paperReserveValue = NonNegativeFinite(paperReserveValue);
		paperMoneyInCirculation = NonNegativeFinite(paperMoneyInCirculation);
		inflationRate = NonNegativeFinite(inflationRate);
	}

	private static float NonNegativeFinite(float value)
	{
		return float.IsNaN(value) || float.IsInfinity(value) ? 0f : Mathf.Max(0f, value);
	}

	public void DailyTick()
	{
		inflationRate = Mathf.Max(0f, NonNegativeFinite(inflationRate) - 0.001f);
	}
}
}
