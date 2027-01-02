using System;
using System.Collections.Generic;
using MyriadCreation.Core.Enums;

namespace MyriadCreation.Content.Definitions
{
[Serializable]
public struct UnitDef
{
	public int unitId;

	public string unitName;

	public GameEnums.UnitArmType category;

	public int tier;

	/// <summary>D260 战术职能（按主战装备/机动/用途划分的纯职能轴，不含兵员质量）；兵员质量见 Army.training → UnitQualityRules。</summary>
	public GameEnums.UnitTacticalRole tacticalRole;

	/// <summary>本兵种克制的敌方战术角色；-1 表示不克制任何角色。</summary>
	public int countersRole;

	/// <summary>1:1 对位时的最高伤害压制比例（0..0.45），由 UnitCombatRules 按覆盖率折算。</summary>
	public float counterStrength;

	/// <summary>装甲值（0..20，与破甲相减后按比例减免伤害）。</summary>
	public float armor;

	/// <summary>破甲值（0..20，抵消目标装甲）。</summary>
	public float armorPenetration;

	/// <summary>冲击（0..1，开战首轮加成；被目标 brace 削弱）。</summary>
	public float shock;

	/// <summary>结阵/稳固（0..1，抵御敌方 shock）。</summary>
	public float brace;

	public float meleeAttack;

	public float rangedAttack;

	public float defense;

	public float morale;

	public float speed;

	public float supplyConsumption;

	[NonSerialized]
	public Dictionary<int, float> recruitCost;

	public float manpowerCost;

	/// <summary>载货量（仅运输/船只单位有意义）；0 表示不承担货运。</summary>
	public float cargoCapacity;

	[NonSerialized]
	public Dictionary<GameEnums.TerrainTacticType, float> terrainModifiers;

	public List<int> requiredInnovations;
}
}
