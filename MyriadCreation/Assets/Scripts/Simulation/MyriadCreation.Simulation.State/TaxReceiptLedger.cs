using System.Collections.Generic;

namespace MyriadCreation.Simulation.State
{
/// <summary>实物税收凭据的显式存档投影；只保存凭据，不据此再次征税或入库。</summary>
[System.Serializable]
public class TaxReceiptSaveData
{
	public int realmId;
	public int absoluteDay;
	public int regionId;
	public int goodsId;
	public float delivered;
}

/// <summary>一条实物税收凭据：哪个政权、哪天、从哪个地区、征了什么、实际入库多少。</summary>
public readonly struct TaxReceipt
{
	public readonly int realmId;

	public readonly int absoluteDay;

	public readonly int regionId;

	public readonly int goodsId;

	public readonly float delivered;

	public TaxReceipt(int realmId, int absoluteDay, int regionId, int goodsId, float delivered)
	{
		this.realmId = realmId;
		this.absoluteDay = absoluteDay;
		this.regionId = regionId;
		this.goodsId = goodsId;
		this.delivered = delivered;
	}
}

/// <summary>
/// 实物税流水：用于 UI/长跑断言“税真的从地方仓储征到了国家仓”，经显式 DTO 随主存档往返。
/// 货币流水仍走 <see cref="MyriadCreation.Simulation.Units.TreasuryLedger"/>；这里只记实物，不参与结算。
/// </summary>
public static class TaxReceiptLedger
{
	private static readonly Dictionary<int, List<TaxReceipt>> _history = new Dictionary<int, List<TaxReceipt>>();

	private const int HistoryLimit = 4000;

	public static void Record(int realmId, int absoluteDay, int regionId, int goodsId, float delivered)
	{
		if (realmId < 0 || regionId < 0 || goodsId < 0
			|| float.IsNaN(delivered) || float.IsInfinity(delivered) || delivered <= 0.0001f) return;
		if (!_history.TryGetValue(realmId, out List<TaxReceipt> list))
		{
			list = new List<TaxReceipt>();
			_history[realmId] = list;
		}
		list.Add(new TaxReceipt(realmId, absoluteDay, regionId, goodsId, delivered));
		if (list.Count > HistoryLimit) list.RemoveRange(0, list.Count - HistoryLimit);
	}

	public static List<TaxReceipt> GetHistory(int realmId, int fromAbsoluteDay)
	{
		List<TaxReceipt> result = new List<TaxReceipt>();
		if (!_history.TryGetValue(realmId, out List<TaxReceipt> list)) return result;
		foreach (TaxReceipt receipt in list)
		{
			if (receipt.absoluteDay >= fromAbsoluteDay) result.Add(receipt);
		}
		return result;
	}

	/// <summary>按 realmId 稳定次序捕获实物税凭据；不重新计算税额。</summary>
	public static List<TaxReceiptSaveData> CaptureHistory()
	{
		List<TaxReceiptSaveData> result = new List<TaxReceiptSaveData>();
		List<int> realmIds = new List<int>(_history.Keys);
		realmIds.Sort();
		for (int i = 0; i < realmIds.Count; i++)
		{
			int realmId = realmIds[i];
			List<TaxReceipt> list = _history[realmId];
			for (int j = 0; j < list.Count; j++)
			{
				TaxReceipt receipt = list[j];
				result.Add(new TaxReceiptSaveData
				{
					realmId = realmId,
					absoluteDay = receipt.absoluteDay,
					regionId = receipt.regionId,
					goodsId = receipt.goodsId,
					delivered = receipt.delivered
				});
			}
		}
		return result;
	}

	/// <summary>旧档 null 恢复空表；凭据恢复不再次扣地方库存、入国库或记货币收入。</summary>
	public static void RestoreHistory(List<TaxReceiptSaveData> saved)
	{
		Clear();
		if (saved == null) return;
		for (int i = 0; i < saved.Count; i++)
		{
			TaxReceiptSaveData receipt = saved[i];
			if (receipt == null) continue;
			Record(receipt.realmId, receipt.absoluteDay, receipt.regionId, receipt.goodsId, receipt.delivered);
		}
	}

	public static void Clear()
	{
		_history.Clear();
	}
}
}
