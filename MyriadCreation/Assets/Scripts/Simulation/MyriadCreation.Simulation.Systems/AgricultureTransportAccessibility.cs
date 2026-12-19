using UnityEngine;

namespace MyriadCreation.Simulation.Systems
{
/// <summary>
/// 农业从生产地块进入区域实货库存时的运输可达性。
/// 只消费真实路径成本，不读取直线距离、道路等级或抽象繁荣度。
/// </summary>
public static class AgricultureTransportAccessibility
{
	/// <summary>基础单产已经包含一次本地短途集运，不为该段重复扣减，也不提供额外奖励。</summary>
	public const float IncludedLocalHaulCost = 1f;

	/// <summary>TODO_M05：额外 12 点实际路径成本使可交付比例减半，待自然局长跑校准。</summary>
	public const float HaulCostScale = 12f;

	public static float Multiplier(bool reachable, float pathCost)
	{
		if (!reachable || !IsFinite(pathCost) || pathCost < 0f) return 0f;
		float excessCost = Mathf.Max(0f, pathCost - IncludedLocalHaulCost);
		float multiplier = 1f / (1f + excessCost / HaulCostScale);
		return IsFinite(multiplier) ? Mathf.Clamp01(multiplier) : 0f;
	}

	private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
}
