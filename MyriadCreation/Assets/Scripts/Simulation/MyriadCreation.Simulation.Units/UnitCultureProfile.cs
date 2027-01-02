using System;
using System.Collections.Generic;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Enums;

namespace MyriadCreation.Simulation.Units
{
/// <summary>
/// D259 兵种—文化联动纯规则：把文化传统与族群气质的 effect 键折算为对具体兵种的乘区。
/// 不依赖 UnityEngine / 世界状态，供 GameWorld、Army、CombatManager 与纯核心 verifier 共用。
///
/// 设计取舍（DESIGN_CHARTER §0.6–0.7，研究笔记 §23）：
/// - 不照搬 CK3 传统直接解锁专属 MAA 的硬门槛：Myriad 的 14 个既有兵种仍以革新/内容解锁为准，
///   传统与气质只提供有上限的修正，避免某文化因缺少一条传统而永远造不出基础兵种。
/// - 不把可堆叠的 +MAA 数量做成传统效果（CK3 2026 平衡改动明确反对无上限堆叠）：
///   单一兵种战力加成封顶 +35%，伤亡修正限制在 0.5..1.5，速度封顶 +25%。
/// - 只读取已有 effects 键（levy/cavalry/navy/defense/warfare/combat_loss/mobility），
///   不另造平行文化数值；未映射的贸易/虔诚/团结等键留给各自系统。
/// </summary>
public sealed class UnitCultureProfile
{
	public const float PowerBonusCap = 0.35f;

	public const float CasualtyMultiplierMin = 0.5f;

	public const float CasualtyMultiplierMax = 1.5f;

	public const float SpeedBonusCap = 0.25f;

	public static readonly UnitCultureProfile Identity = new UnitCultureProfile((Dictionary<string, float>)null);

	private readonly Dictionary<string, float> _effects;

	public UnitCultureProfile(IReadOnlyDictionary<string, float> effectSums)
	{
		_effects = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
		if (effectSums != null)
		{
			foreach (KeyValuePair<string, float> effectSum in effectSums)
			{
				if (!string.IsNullOrEmpty(effectSum.Key) && !float.IsNaN(effectSum.Value) && !float.IsInfinity(effectSum.Value))
				{
					AddKey(_effects, effectSum.Key, effectSum.Value);
				}
			}
		}
	}

	/// <summary>由多条 EffectEntry（传统/气质）合并构造；同名键累加。</summary>
	public static UnitCultureProfile FromEffects(IEnumerable<KeyValuePair<string, float>> effects)
	{
		Dictionary<string, float> sums = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
		if (effects != null)
		{
			foreach (KeyValuePair<string, float> effect in effects)
			{
				if (!string.IsNullOrEmpty(effect.Key) && !float.IsNaN(effect.Value) && !float.IsInfinity(effect.Value))
				{
					AddKey(sums, effect.Key, effect.Value);
				}
			}
		}
		return sums.Count == 0 ? Identity : new UnitCultureProfile(sums);
	}

	public float GetEffect(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return 0f;
		}
		return _effects != null && _effects.TryGetValue(key, out float value) ? value : 0f;
	}

	/// <summary>兵种战力乘区：warfare 全体；levy 线列/重装步兵；cavalry 轻骑/冲击骑；navy 战舰/运输船。</summary>
	public float GetPowerMultiplier(UnitDef def)
	{
		if (_effects == null || _effects.Count == 0)
		{
			return 1f;
		}
		int role = (int)def.tacticalRole;
		float bonus = GetEffect("warfare");
		if (role == (int)GameEnums.UnitTacticalRole.LineInfantry || role == (int)GameEnums.UnitTacticalRole.HeavyInfantry)
		{
			bonus += GetEffect("levy");
		}
		if (role == (int)GameEnums.UnitTacticalRole.LightCavalry || role == (int)GameEnums.UnitTacticalRole.ShockCavalry)
		{
			bonus += GetEffect("cavalry");
		}
		if (role == (int)GameEnums.UnitTacticalRole.Warship || role == (int)GameEnums.UnitTacticalRole.Transport)
		{
			bonus += GetEffect("navy");
		}
		return 1f + Clamp(bonus, 0f, PowerBonusCap);
	}

	/// <summary>
	/// 兵种伤亡乘区：defense 只降低陆战角色伤亡（正值为更耐打），
	/// combat_loss 对所有角色生效（负值表示损失更少，如坚韧气质 -0.10）。
	/// </summary>
	public float GetCasualtyMultiplier(UnitDef def)
	{
		if (_effects == null || _effects.Count == 0)
		{
			return 1f;
		}
		int role = (int)def.tacticalRole;
		float factor = 1f;
		if (role >= 0 && role <= (int)GameEnums.UnitTacticalRole.Chariot)
		{
			factor -= GetEffect("defense");
		}
		factor += GetEffect("combat_loss");
		return Clamp(factor, CasualtyMultiplierMin, CasualtyMultiplierMax);
	}

	/// <summary>行军速度乘区：mobility 对全军生效（传统游牧/迁徙习俗），封顶 +25%。</summary>
	public float GetSpeedMultiplier(UnitDef def)
	{
		if (_effects == null || _effects.Count == 0)
		{
			return 1f;
		}
		return 1f + Clamp(GetEffect("mobility"), 0f, SpeedBonusCap);
	}

	/// <summary>整支军队的加权伤亡乘区（按现存单位数加权），供 ApplyWeightedLosses 缩放总损失。</summary>
	public float GetArmyCasualtyMultiplier(Dictionary<int, float> roster, IReadOnlyDictionary<int, UnitDef> unitDefs)
	{
		if (_effects == null || _effects.Count == 0 || roster == null || roster.Count == 0 || unitDefs == null)
		{
			return 1f;
		}
		float totalCount = 0f;
		float weighted = 0f;
		foreach (KeyValuePair<int, float> pair in roster)
		{
			if (pair.Value <= 0f || !unitDefs.TryGetValue(pair.Key, out UnitDef def))
			{
				continue;
			}
			totalCount += pair.Value;
			weighted += pair.Value * GetCasualtyMultiplier(def);
		}
		return totalCount > 0f ? Clamp(weighted / totalCount, CasualtyMultiplierMin, CasualtyMultiplierMax) : 1f;
	}

	private static void AddKey(Dictionary<string, float> target, string key, float value)
	{
		if (target.TryGetValue(key, out float existing))
		{
			target[key] = existing + value;
		}
		else
		{
			target[key] = value;
		}
	}

	private static float Clamp(float value, float min, float max)
	{
		if (value < min)
		{
			return min;
		}
		if (value > max)
		{
			return max;
		}
		return value;
	}
}
}
