using System;
using System.Collections.Generic;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Enums;

namespace MyriadCreation.Simulation.Units
{
/// <summary>
/// D258 兵种战斗纯规则：地形修正、角色克制、装甲/破甲、冲击/结阵、混编协同与差异化伤亡。
/// 不依赖 UnityEngine / 世界状态，供 Army、CombatManager 与纯核心 verifier 共用。
///
/// 设计边界（对应 DESIGN_CHARTER §0.6–0.7）：
/// - 不是“石头剪刀布”硬克制表：克制强度由 UnitDef.countersRole/counterStrength 数据声明，
///   并按敌方克制单位相对于本方该角色权重的覆盖率折算，封顶 45%，不存在绝对免疫。
/// - 不奖励单一兵种堆叠：混编协同只对达到 8% 权重门槛的多样角色生效，封顶 +12%。
/// - 不走“时代=进步”的辉格数值：地形、装甲、冲击都是情境参数，不按 tier 自动加成。
/// </summary>
public static class UnitCombatRules
{
	public const int RoleCount = (int)GameEnums.UnitTacticalRole.Transport + 1;

	/// <summary>单一角色被克制时的最高伤害压制（1:1 及以上覆盖率均不超过此值）。</summary>
	public const float CounterReductionCap = 0.45f;

	/// <summary>每多一个有效角色（权重占比≥8%）的混编协同加成。</summary>
	public const float CombinedArmsPerExtraRole = 0.03f;

	public const float CombinedArmsCap = 0.12f;

	public const float CombinedArmsMinShare = 0.08f;

	/// <summary>装甲减免曲线：有效装甲 / (有效装甲 + 10)，再乘以下限系数 0.6。</summary>
	public const float ArmorSoftness = 10f;

	public const float ArmorMitigationCap = 0.6f;

	public const float DefenseLossScale = 30f;

	public const float ArmorLossScale = 30f;

	public static float TerrainMultiplier(UnitDef def, GameEnums.TerrainTacticType terrain)
	{
		if (def.terrainModifiers != null && def.terrainModifiers.TryGetValue(terrain, out float multiplier) && multiplier > 0f)
		{
			return multiplier;
		}
		return 1f;
	}

	/// <summary>目标装甲经攻击方破甲抵消后的伤害倍率（0.4..1）。</summary>
	public static float ArmorDamageMultiplier(float targetArmor, float attackerArmorPenetration)
	{
		float effectiveArmor = Math.Max(0f, targetArmor - Math.Max(0f, attackerArmorPenetration));
		float mitigation = effectiveArmor / (effectiveArmor + ArmorSoftness) * ArmorMitigationCap;
		return 1f - mitigation;
	}

	public static float GetRosterWeight(Dictionary<int, float> roster, IReadOnlyDictionary<int, UnitDef> unitDefs)
	{
		if (roster == null || unitDefs == null)
		{
			return 0f;
		}
		float total = 0f;
		foreach (KeyValuePair<int, float> pair in roster)
		{
			if (pair.Value > 0f && unitDefs.TryGetValue(pair.Key, out UnitDef def) && def.manpowerCost > 0f)
			{
				total += pair.Value * def.manpowerCost;
			}
		}
		return total;
	}

	/// <summary>按人力权重统计各战术角色占比（用于克制覆盖率与混编判定）。</summary>
	public static float[] BuildRoleWeights(Dictionary<int, float> roster, IReadOnlyDictionary<int, UnitDef> unitDefs)
	{
		float[] weights = new float[RoleCount];
		if (roster == null || unitDefs == null)
		{
			return weights;
		}
		foreach (KeyValuePair<int, float> pair in roster)
		{
			if (pair.Value <= 0f || !unitDefs.TryGetValue(pair.Key, out UnitDef def) || def.manpowerCost <= 0f)
			{
				continue;
			}
			int role = RoleOf(def);
			if (role >= 0)
			{
				weights[role] += pair.Value * def.manpowerCost;
			}
		}
		return weights;
	}

	/// <summary>
	/// 己方每个角色被敌方克制时的伤害压制比例。
	/// 敌方 counterStrength 按“克制方权重 / 己方被克制角色权重”折算，超过 1:1 的堆叠不再线性叠加。
	/// </summary>
	public static float[] ComputeCounterReduction(Dictionary<int, float> ownRoster, Dictionary<int, float> enemyRoster, IReadOnlyDictionary<int, UnitDef> unitDefs)
	{
		float[] reduction = new float[RoleCount];
		if (ownRoster == null || enemyRoster == null || unitDefs == null)
		{
			return reduction;
		}
		float[] ownWeights = BuildRoleWeights(ownRoster, unitDefs);
		float[] pressure = new float[RoleCount];
		foreach (KeyValuePair<int, float> pair in enemyRoster)
		{
			if (pair.Value <= 0f || !unitDefs.TryGetValue(pair.Key, out UnitDef enemyDef) || enemyDef.manpowerCost <= 0f)
			{
				continue;
			}
			if (enemyDef.countersRole < 0 || enemyDef.countersRole >= RoleCount || enemyDef.counterStrength <= 0f)
			{
				continue;
			}
			pressure[enemyDef.countersRole] += pair.Value * enemyDef.manpowerCost * Math.Min(CounterReductionCap, enemyDef.counterStrength);
		}
		for (int role = 0; role < RoleCount; role++)
		{
			if (ownWeights[role] > 0f && pressure[role] > 0f)
			{
				reduction[role] = Math.Min(CounterReductionCap, pressure[role] / ownWeights[role]);
			}
		}
		return reduction;
	}

	/// <summary>
	/// 混编协同：只计算达到 8% 人力权重门槛的陆战角色（不含舰船/运输船），
	/// 防止“带一队象征性杂兵吃满加成”，也防止纯海军被误判为混编。
	/// </summary>
	public static float ComputeCombinedArmsBonus(Dictionary<int, float> roster, IReadOnlyDictionary<int, UnitDef> unitDefs)
	{
		float total = GetRosterWeight(roster, unitDefs);
		if (total <= 0f)
		{
			return 0f;
		}
		float[] weights = BuildRoleWeights(roster, unitDefs);
		int distinct = 0;
		for (int role = 0; role <= (int)GameEnums.UnitTacticalRole.Chariot; role++)
		{
			if (weights[role] / total >= CombinedArmsMinShare)
			{
				distinct++;
			}
		}
		if (distinct <= 1)
		{
			return 0f;
		}
		return Math.Min(CombinedArmsCap, (distinct - 1) * CombinedArmsPerExtraRole);
	}

	public static float AverageEnemyBrace(Dictionary<int, float> enemyRoster, IReadOnlyDictionary<int, UnitDef> unitDefs)
	{
		if (enemyRoster == null || unitDefs == null)
		{
			return 0f;
		}
		float totalWeight = 0f;
		float totalValue = 0f;
		foreach (KeyValuePair<int, float> pair in enemyRoster)
		{
			if (pair.Value <= 0f || !unitDefs.TryGetValue(pair.Key, out UnitDef def) || def.manpowerCost <= 0f)
			{
				continue;
			}
			float weight = pair.Value * def.manpowerCost;
			totalWeight += weight;
			totalValue += weight * Math.Max(0f, def.brace);
		}
		return totalWeight > 0f ? totalValue / totalWeight : 0f;
	}

	public static float AverageEnemyArmor(Dictionary<int, float> enemyRoster, IReadOnlyDictionary<int, UnitDef> unitDefs)
	{
		if (enemyRoster == null || unitDefs == null)
		{
			return 0f;
		}
		float totalWeight = 0f;
		float totalValue = 0f;
		foreach (KeyValuePair<int, float> pair in enemyRoster)
		{
			if (pair.Value <= 0f || !unitDefs.TryGetValue(pair.Key, out UnitDef def) || def.manpowerCost <= 0f)
			{
				continue;
			}
			float weight = pair.Value * def.manpowerCost;
			totalWeight += weight;
			totalValue += weight * Math.Max(0f, def.armor);
		}
		return totalWeight > 0f ? totalValue / totalWeight : 0f;
	}

	/// <summary>
	/// 单边战力估计：攻击值（近战+远程）× 地形 × 克制残余 × 破甲后伤害倍率 × 冲击开战加成，
	/// 再乘混编协同。防御与装甲不直接加战力，而是通过 ApplyWeightedLosses 降低单位损失，避免重复计权。
	/// enemyRoster 为空/null 时按无克制、无装甲、无结阵处理（用于无对手的预览与旧接口）。
	/// </summary>
	public static float EvaluatePower(Dictionary<int, float> ownRoster, Dictionary<int, float> enemyRoster, IReadOnlyDictionary<int, UnitDef> unitDefs, GameEnums.TerrainTacticType terrain, UnitCultureProfile culture = null)
	{
		if (ownRoster == null || unitDefs == null)
		{
			return 0f;
		}
		float[] counterReduction = ComputeCounterReduction(ownRoster, enemyRoster, unitDefs);
		float enemyArmor = AverageEnemyArmor(enemyRoster, unitDefs);
		float enemyBrace = AverageEnemyBrace(enemyRoster, unitDefs);
		float total = 0f;
		foreach (KeyValuePair<int, float> pair in ownRoster)
		{
			if (pair.Value <= 0f || !unitDefs.TryGetValue(pair.Key, out UnitDef def))
			{
				continue;
			}
			int role = RoleOf(def);
			float counterFactor = role >= 0 ? 1f - counterReduction[role] : 1f;
			float attack = Math.Max(0f, def.meleeAttack) + Math.Max(0f, def.rangedAttack);
			float armorFactor = ArmorDamageMultiplier(enemyArmor, def.armorPenetration);
			float shockFactor = 1f + Math.Max(0f, def.shock) * (1f - enemyBrace);
			// D259：文化传统/族群气质只提供有上限的乘区，不替代兵种数据与地形/克制。
			float cultureFactor = culture != null ? culture.GetPowerMultiplier(def) : 1f;
			total += attack * pair.Value * TerrainMultiplier(def, terrain) * counterFactor * armorFactor * shockFactor * cultureFactor;
		}
		return total * (1f + ComputeCombinedArmsBonus(ownRoster, unitDefs));
	}

	/// <summary>低防低甲单位在同等损失压力下承担更多单位损失，体现区分兵种结算。</summary>
	public static float UnitVulnerability(UnitDef def)
	{
		float defense = Math.Max(0f, def.defense);
		float armor = Math.Max(0f, def.armor);
		return 1f / (1f + defense / DefenseLossScale + armor / ArmorLossScale);
	}

	/// <summary>
	/// 按损失率对全军施加差异化伤亡：总损失单位数 = 当前总单位数 × lossRate，
	/// 但按 UnitVulnerability 归一化分配给各兵种（高防高甲兵种存活更多）。
	/// 原地修改 roster，返回实际损失单位总数（与旧 ApplyLosses 返回值口径一致）。
	/// </summary>
	public static float ApplyWeightedLosses(Dictionary<int, float> roster, IReadOnlyDictionary<int, UnitDef> unitDefs, float lossRate, UnitCultureProfile culture = null)
	{
		if (roster == null || roster.Count == 0 || lossRate <= 0f)
		{
			return 0f;
		}
		List<int> ids = new List<int>(roster.Keys);
		ids.Sort();
		float totalUnits = 0f;
		for (int i = 0; i < ids.Count; i++)
		{
			totalUnits += Math.Max(0f, roster[ids[i]]);
		}
		if (totalUnits <= 0f)
		{
			return 0f;
		}
		if (lossRate >= 1f)
		{
			roster.Clear();
			return totalUnits;
		}
		// D259：文化防御/坚韧修正缩放全军总损失（按当前构成加权），兵种间仍按脆弱度分配。
		float cultureCasualty = culture != null ? culture.GetArmyCasualtyMultiplier(roster, unitDefs) : 1f;
		float intended = totalUnits * lossRate * cultureCasualty;
		if (intended >= totalUnits)
		{
			roster.Clear();
			return totalUnits;
		}
		float totalWeight = 0f;
		float[] weights = new float[ids.Count];
		for (int i = 0; i < ids.Count; i++)
		{
			float count = Math.Max(0f, roster[ids[i]]);
			float vulnerability = unitDefs != null && unitDefs.TryGetValue(ids[i], out UnitDef def) ? UnitVulnerability(def) : 1f;
			weights[i] = count * vulnerability;
			totalWeight += weights[i];
		}
		if (totalWeight <= 0f)
		{
			return 0f;
		}
		float lost = 0f;
		for (int i = 0; i < ids.Count; i++)
		{
			float count = Math.Max(0f, roster[ids[i]]);
			float share = intended * (weights[i] / totalWeight);
			float loss = Math.Min(count, share);
			float remaining = count - loss;
			lost += loss;
			if (remaining <= 0.0001f)
			{
				roster.Remove(ids[i]);
			}
			else
			{
				roster[ids[i]] = remaining;
			}
		}
		return lost;
	}

	private static int RoleOf(UnitDef def)
	{
		int role = (int)def.tacticalRole;
		return role >= 0 && role < RoleCount ? role : -1;
	}
}
}
