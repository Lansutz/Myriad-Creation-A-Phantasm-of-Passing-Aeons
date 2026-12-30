using System;
using MyriadCreation.Content.Definitions;

namespace MyriadCreation.Simulation.State
{
[Serializable]
public class Alliance
{
	public AllianceType type;

	public int realmAId;

	public int realmBId;

	public int signedDay;

	public int durationDays;

	public bool isActive = true;

	public float tradeEfficiencyBonus;

	public float tariffReduction;

	public bool mutualDefense;

	public bool jointOffensive;

	public bool militaryAccess;

	public float relationRequirement;

	public bool IsExpired(int currentDay)
	{
		if (durationDays > 0)
		{
			return currentDay - signedDay > durationDays;
		}
		return false;
	}

	public bool CheckConditions(DiplomaticRelation relation)
	{
		if (relation.relation >= relationRequirement)
		{
			return !relation.isAtWar;
		}
		return false;
	}
}

/// <summary>同盟类型与稳定字符串键（事件 detail / 政权事实）之间的双向映射，避免各处重复硬编码。</summary>
public static class AllianceTypeKeys
{
	public const string NonAggression = "non_aggression";
	public const string Defensive = "defensive";
	public const string Offensive = "offensive";
	public const string Total = "total";
	public const string Faction = "faction";
	public const string All = "all";

	public static string ToKey(AllianceType type)
	{
		switch (type)
		{
			case AllianceType.NonAggressionPact: return NonAggression;
			case AllianceType.OffensiveAlliance: return Offensive;
			case AllianceType.TotalAlliance: return Total;
			case AllianceType.Faction: return Faction;
			default: return Defensive;
		}
	}

	public static bool TryParse(string key, out AllianceType type)
	{
		string normalized = (key ?? string.Empty).Trim().ToLowerInvariant();
		switch (normalized)
		{
			case NonAggression:
			case "nonaggression":
			case "non-aggression":
				type = AllianceType.NonAggressionPact;
				return true;
			case Defensive:
			case "":
				type = AllianceType.DefensiveAlliance;
				return true;
			case Offensive:
				type = AllianceType.OffensiveAlliance;
				return true;
			case Total:
				type = AllianceType.TotalAlliance;
				return true;
			case Faction:
				type = AllianceType.Faction;
				return true;
			default:
				type = AllianceType.DefensiveAlliance;
				return false;
		}
	}

	public static AllianceType ParseOrDefault(string key)
	{
		TryParse(key, out AllianceType type);
		return type;
	}
}
}
