using System;
using System.Collections.Generic;

namespace MyriadCreation.Simulation.State
{
/// <summary>预算报告的一条线：收入为正、支出为负，reason 是机制标签（税/建设/军费/外交/俸禄）。</summary>
[Serializable]
public class RealmBudgetLine
{
	public string reason = "";

	public float amount;

	public int count;
}

/// <summary>P1.2 只读收支报告：来自实际发生的国库流水，不预造税率/费率。</summary>
[Serializable]
public class RealmBudgetReport
{
	public int realmId;

	public int windowDays;

	public float treasury;

	public float income;

	public float expense;

	public float net;

	public List<RealmBudgetLine> lines = new List<RealmBudgetLine>();
}

/// <summary>国库流水的显式存档投影；realmId 来自运行时按政权分组的键。</summary>
[Serializable]
public class TreasuryTransactionSaveData
{
	public int realmId;
	public int absoluteDay;
	public float amount;
	public string reason = "";
}

/// <summary>一条国库流水；窗口报告只读，显式 DTO 负责主存档往返，不参与二次结算。</summary>
public readonly struct TreasuryTransaction
{
	public readonly int absoluteDay;

	public readonly float amount;

	public readonly string reason;

	public TreasuryTransaction(int absoluteDay, float amount, string reason)
	{
		this.absoluteDay = absoluteDay;
		this.amount = amount;
		this.reason = reason ?? "";
	}
}
}
