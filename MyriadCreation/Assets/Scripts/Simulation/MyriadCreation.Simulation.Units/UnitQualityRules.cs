using System;
using MyriadCreation.Core.Enums;

namespace MyriadCreation.Simulation.Units
{
/// <summary>
/// D260 兵员质量纯规则：把 Army.training（0..100）解释为连续质量与五档质量等级，
/// 并集中所有既有训练修正公式（战力、组织损失、溃退、追击），避免再散落在 Army/CombatManager。
///
/// 设计边界（对应 DESIGN_CHARTER §0.6–0.7，研究笔记 §24）：
/// - 质量是编制层状态，不是兵种类型/战术职能：同一 unitId 可以由任何质量等级的部队编成；
///   “精锐”只是最高档名称，不进入 GameEnums.UnitTacticalRole，也不产生额外叠乘（连续 training 已经计入，
///   等级分档只用于 UI/AI/规则查询，防止“精锐标签”再叠一层成为拼合元件）。
/// - 阈值与旧 Army.GetTrainingLevel 完全一致（20/40/60/80），旧存档 training 值不改写，
///   读档后由 training 直接派生 QualityGrade，无需新增存档字段。
/// - 不做“质量等级=固定战力乘数”的离散跃迁：训练从 79 到 80 只是跨过“精锐”档名，
///   战力仍按同一连续曲线连续变化（反抽象数值驱动、避免阈值处突然跳变）。
/// </summary>
public static class UnitQualityRules
{
	public const float RecruitThreshold = 20f;

	public const float RegularThreshold = 40f;

	public const float VeteranThreshold = 60f;

	public const float EliteThreshold = 80f;

	public const float MinTraining = 0f;

	public const float MaxTraining = 100f;

	/// <summary>兵员质量等级数（Militia..Elite）。</summary>
	public const int GradeCount = (int)GameEnums.UnitQualityGrade.Elite + 1;

	/// <summary>把任意输入钳到 0..100；NaN 视为 0（未训练民兵），避免非法存档传播。</summary>
	public static float ClampTraining(float training)
	{
		if (float.IsNaN(training))
		{
			return MinTraining;
		}
		if (training < MinTraining)
		{
			return MinTraining;
		}
		if (training > MaxTraining)
		{
			return MaxTraining;
		}
		return training;
	}

	public static GameEnums.UnitQualityGrade GradeFromTraining(float training)
	{
		float value = ClampTraining(training);
		if (value >= EliteThreshold)
		{
			return GameEnums.UnitQualityGrade.Elite;
		}
		if (value >= VeteranThreshold)
		{
			return GameEnums.UnitQualityGrade.Veteran;
		}
		if (value >= RegularThreshold)
		{
			return GameEnums.UnitQualityGrade.Regular;
		}
		if (value >= RecruitThreshold)
		{
			return GameEnums.UnitQualityGrade.Recruit;
		}
		return GameEnums.UnitQualityGrade.Militia;
	}

	public static string GetGradeName(GameEnums.UnitQualityGrade grade)
	{
		switch (grade)
		{
			case GameEnums.UnitQualityGrade.Elite:
				return "精锐";
			case GameEnums.UnitQualityGrade.Veteran:
				return "老兵";
			case GameEnums.UnitQualityGrade.Regular:
				return "常备";
			case GameEnums.UnitQualityGrade.Recruit:
				return "新兵";
			default:
				return "民兵";
		}
	}

	public static string GetGradeName(float training)
	{
		return GetGradeName(GradeFromTraining(training));
	}

	/// <summary>战力训练乘区：0→0.85、50→1.00、100→1.15（与 D258/D259 旧公式逐值一致）。</summary>
	public static float PowerMultiplier(float training)
	{
		return 0.85f + ClampTraining(training) / MaxTraining * 0.30f;
	}

	/// <summary>战损导致组织度下降的乘区：0→1.0、100→0.5（与旧 CombatManager 公式一致）。</summary>
	public static float OrganizationDamageMultiplier(float training)
	{
		return 1f - ClampTraining(training) / MaxTraining * 0.50f;
	}

	/// <summary>溃退倾向的训练项增量：50→0、0→+0.10、100→-0.10（与旧 Army.ShouldRetreat 一致）。</summary>
	public static float RetreatModifier(float training)
	{
		return (50f - ClampTraining(training)) / MaxTraining * 0.20f;
	}

	/// <summary>追击效率的训练乘区：0→0.8、100→1.2（与旧 Army.CalculatePursuitEfficiency 一致）。</summary>
	public static float PursuitEfficiencyMultiplier(float training)
	{
		return 0.80f + ClampTraining(training) / MaxTraining * 0.40f;
	}
}
}
