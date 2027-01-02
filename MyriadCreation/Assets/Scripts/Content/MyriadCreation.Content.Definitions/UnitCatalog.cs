using System;
using System.Collections.Generic;
using MyriadCreation.Core.Enums;

namespace MyriadCreation.Content.Definitions
{
[Serializable]
public sealed class UnitCostDef
{
	public int goodsId;

	public float amount;
}

/// <summary>D258：Units.json 的地形修正条目（Unity JsonUtility 不支持字典，故用列表声明再转字典）。</summary>
[Serializable]
public sealed class UnitTerrainModifierDef
{
	/// <summary>GameEnums.TerrainTacticType 的 int 值。</summary>
	public int terrain;

	public float multiplier = 1f;
}

/// <summary>兵种内容表行（JSON 形态；UnitDef 的字典字段为 NonSerialized，故分开声明）。</summary>
[Serializable]
public sealed class UnitContentDef
{
	public int unitId;

	public string unitName = "";

	/// <summary>GameEnums.UnitArmType 的 int 值（0=Infantry,1=Cavalry,2=Navy）。</summary>
	public int category;

	public int tier = 1;

	/// <summary>D260：GameEnums.UnitTacticalRole 的 int 值（纯职能轴，8 项，不含质量等级）。</summary>
	public int tacticalRole;

	/// <summary>D258：克制目标角色（GameEnums.UnitTacticalRole）；-1 表示无克制。</summary>
	public int countersRole = -1;

	public float counterStrength;

	public float armor;

	public float armorPenetration;

	public float shock;

	public float brace;

	public float meleeAttack;

	public float rangedAttack;

	public float defense;

	public float morale;

	public float speed;

	public float supplyConsumption;

	public float manpowerCost;

	/// <summary>D258：载货量（运输/船只）；此前 JSON 已有但未进入 DTO，导致加载后丢失。</summary>
	public float cargoCapacity;

	public List<UnitCostDef> recruitCost = new List<UnitCostDef>();

	public List<int> requiredInnovations = new List<int>();

	/// <summary>D258：地形修正列表（terrain 为 TerrainTacticType 的 int 值）。</summary>
	public List<UnitTerrainModifierDef> terrainModifiers = new List<UnitTerrainModifierDef>();
}

/// <summary>
/// 兵种外提表（P2.4）：内容加载后由 GameWorld 复制；未加载时仍走代码兜底表。
/// 同 id 后者覆盖前者（Base→Mods）。
/// </summary>
public static class UnitCatalog
{
	private static Dictionary<int, UnitDef> _defs;

	public static bool IsLoaded => _defs != null && _defs.Count > 0;

	public static IReadOnlyDictionary<int, UnitDef> All => _defs;

	public static void LoadFromContent(IEnumerable<UnitContentDef> defs)
	{
		_defs ??= new Dictionary<int, UnitDef>();
		if (defs == null)
		{
			return;
		}
		foreach (UnitContentDef def in defs)
		{
			if (def == null || def.unitId <= 0)
			{
				continue;
			}
			Dictionary<int, float> costs = new Dictionary<int, float>();
			if (def.recruitCost != null)
			{
				for (int i = 0; i < def.recruitCost.Count; i++)
				{
					UnitCostDef cost = def.recruitCost[i];
					if (cost != null && cost.goodsId > 0)
					{
						costs[cost.goodsId] = cost.amount;
					}
				}
			}
			Dictionary<GameEnums.TerrainTacticType, float> terrain = new Dictionary<GameEnums.TerrainTacticType, float>();
			if (def.terrainModifiers != null)
			{
				for (int i = 0; i < def.terrainModifiers.Count; i++)
				{
					UnitTerrainModifierDef mod = def.terrainModifiers[i];
					if (mod == null || mod.terrain < 0 || mod.terrain > (int)GameEnums.TerrainTacticType.Amphibious)
					{
						continue;
					}
					float multiplier = mod.multiplier <= 0f ? 1f : Math.Min(2f, Math.Max(0.25f, mod.multiplier));
					terrain[(GameEnums.TerrainTacticType)mod.terrain] = multiplier;
				}
			}
			GameEnums.UnitTacticalRole role = ClampRole(def.tacticalRole);
			int countersRole = -1;
			if (def.countersRole >= 0 && def.countersRole <= (int)GameEnums.UnitTacticalRole.Transport && def.counterStrength > 0f)
			{
				countersRole = def.countersRole;
			}
			_defs[def.unitId] = new UnitDef
			{
				unitId = def.unitId,
				unitName = def.unitName ?? "",
				category = (GameEnums.UnitArmType)ClampCategory(def.category),
				tier = def.tier <= 0 ? 1 : def.tier,
				tacticalRole = role,
				countersRole = countersRole,
				counterStrength = countersRole < 0 ? 0f : Math.Min(0.45f, Math.Max(0f, def.counterStrength)),
				armor = Math.Max(0f, def.armor),
				armorPenetration = Math.Max(0f, def.armorPenetration),
				shock = Math.Min(1f, Math.Max(0f, def.shock)),
				brace = Math.Min(1f, Math.Max(0f, def.brace)),
				meleeAttack = def.meleeAttack,
				rangedAttack = def.rangedAttack,
				defense = def.defense,
				morale = def.morale,
				speed = def.speed,
				supplyConsumption = def.supplyConsumption,
				manpowerCost = def.manpowerCost,
				cargoCapacity = Math.Max(0f, def.cargoCapacity),
				recruitCost = costs,
				terrainModifiers = terrain,
				requiredInnovations = def.requiredInnovations != null ? new List<int>(def.requiredInnovations) : new List<int>()
			};
		}
	}

	public static void ResetContent()
	{
		_defs = null;
	}

	private static int ClampCategory(int value)
	{
		return value < 0 || value > (int)GameEnums.UnitArmType.Navy ? (int)GameEnums.UnitArmType.Infantry : value;
	}

	private static GameEnums.UnitTacticalRole ClampRole(int value)
	{
		if (value < 0 || value > (int)GameEnums.UnitTacticalRole.Transport)
		{
			return GameEnums.UnitTacticalRole.LineInfantry;
		}
		return (GameEnums.UnitTacticalRole)value;
	}
}
}
