using System;
using MyriadCreation.Core.Enums;
using UnityEngine;

namespace MyriadCreation.World.Climate
{
/// <summary>生成、地形重算与换季共用的年度气候基准；季节值不得写回 annual 字段。</summary>
public static class AnnualClimateModel
{
	public static float ComputeBaseTemperature(float latitude, float elevationForTemperature,
		bool isLand, bool isCoast, float globalTempOffset)
	{
		float baseTemp = -10f + Mathf.Cos(latitude * (MathF.PI / 180f)) * 38f;
		float elevationTerm = Mathf.Clamp01(elevationForTemperature) * 45f;
		float waterOrCoastTerm = isLand ? (isCoast ? 0f : -2f) : 3f;
		return baseTemp - elevationTerm + waterOrCoastTerm + globalTempOffset;
	}

	public static GameEnums.ClimateZone ClassifyClimateZone(float temp, float precip)
	{
		if (temp < -5f) return GameEnums.ClimateZone.PolarFrigid;
		if (temp < 5f) return GameEnums.ClimateZone.Subarctic;
		if (temp < 10f) return GameEnums.ClimateZone.TemperateCold;
		if (temp < 15f)
			return precip < 400f ? GameEnums.ClimateZone.InlandAridTemperate : GameEnums.ClimateZone.TemperateMild;
		if (temp < 20f)
			return precip < 400f ? GameEnums.ClimateZone.InlandAridTemperate : GameEnums.ClimateZone.TemperateWarm;
		if (temp < 24f) return GameEnums.ClimateZone.Subtropical;
		return GameEnums.ClimateZone.Tropical;
	}
}
}
