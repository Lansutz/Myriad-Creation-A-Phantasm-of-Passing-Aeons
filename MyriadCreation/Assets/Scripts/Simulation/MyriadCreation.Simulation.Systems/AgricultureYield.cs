using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using UnityEngine;

namespace MyriadCreation.Simulation.Systems
{
/// <summary>
/// 农业产出（P3.0）：由“耕作者 × 肥力 × NPP × 基础设施”推导，不读抽象繁荣度。
/// 产出进入地区 TradeCenter 的小麦（goodsId=0），与既有消费/饥荒链衔接。
/// </summary>
public static class AgricultureYield
{
	public const int FoodGoodsId = 0;

	/// <summary>
	/// 每名农业劳动者每日的食物产出基数。校准：中等肥力/NPP/开发（三项乘子乘积约 0.34）
	/// 下一名农夫日产 0.02，可养 2 人——自身 + 一个脱产者/工匠；好地可养 3–4 人。
	/// 0.03 的旧校准只能“农夫自养”，社会一旦分化出商人/贵族，全城就净缺粮。
	/// </summary>
	public const float OutputPerFarmerPerDay = 0.06f;

	public const int FarmBuildingId = 100;
	public const int IrrigationBuildingId = 101;
	public const float FarmFacilityBonus = 0.25f;
	public const float ManorFacilityBonus = 0.20f;
	public const float FarmBuildingBonus = 0.40f;
	public const float IrrigationBuildingBonus = 0.30f;
	// TODO_M05：梯田是完工农田的额外改造增量，待自然局长跑校准。
	public const float TerracedFarmBuildingBonus = 0.20f;
	public const float MaxAssetMultiplier = 2.5f;

	/// <summary>由真实完工农业资产计数得到有界倍率；只增强既有劳动—土地产出，不创造生产条件。</summary>
	public static float AssetMultiplier(int farmFacilities, int manorFacilities, int farmBuildings,
		int irrigationBuildings, int terracedFarmBuildings = 0)
	{
		float multiplier = 1f
			+ Mathf.Max(0, farmFacilities) * FarmFacilityBonus
			+ Mathf.Max(0, manorFacilities) * ManorFacilityBonus
			+ Mathf.Max(0, farmBuildings) * FarmBuildingBonus
			+ Mathf.Max(0, irrigationBuildings) * IrrigationBuildingBonus
			+ Mathf.Max(0, terracedFarmBuildings) * TerracedFarmBuildingBonus;
		return IsFinite(multiplier) ? Mathf.Clamp(multiplier, 1f, MaxAssetMultiplier) : 1f;
	}

	public static float Compute(TileData tile, float assetMultiplier = 1f)
	{
		return ComputeForLabor(tile, AgriculturalLabor(tile), assetMultiplier);
	}

	/// <summary>真实农业劳动人口；区域农具覆盖也使用同一口径，避免产量与工具需求各算一套。</summary>
	public static float AgriculturalLabor(TileData tile)
	{
		if (!tile.exists || !tile.isLand || tile.populationBlocks == null) return 0f;
		float farmers = 0f;
		for (int i = 0; i < tile.populationBlocks.Count; i++)
		{
			PopulationBlock block = tile.populationBlocks[i];
			// 奴隶在多数前现代经济里也下地干活；只数 Peasant 会把农业劳动力系统性算少。
			if (block != null
				&& (block.socialClass == GameEnums.SocialClass.Peasant || block.socialClass == GameEnums.SocialClass.Slave)
				&& block.count > 0f)
			{
				farmers += block.count;
			}
		}
		return IsFinite(farmers) && farmers > 0f ? farmers : 0f;
	}

	/// <summary>
	/// 农业可用 NPP：河流/海岸提供灌溉与运输，不能按当地降水算 NPP。
	/// 干旱河谷（npp≈0.02）在生成期仍可能被判定为高肥力冲积土；若直接用 NPP 乘，
	/// 会被算成“沃土但几乎不产粮”，长跑里城市粮仓必然被吃空。
	/// </summary>
	public static float EffectiveNpp(TileData tile)
	{
		if (!IsFinite(tile.npp) || tile.npp < 0f) return 0f;
		// 只有真正旧档的未初始化零值使用中性回退；气候模型已经算出的零值是有效生态状态。
		float npp = tile.nppInitialized
			? Mathf.Clamp01(tile.npp)
			: tile.npp > 0f ? Mathf.Clamp01(tile.npp) : 0.5f;
		if (tile.isRiver) npp = Mathf.Max(npp, 0.65f);
		else if (tile.isCoast) npp = Mathf.Max(npp, 0.45f);
		return npp;
	}

	/// <summary>
	/// 给定劳动人口（不要求已写成地块人口块）的农业日产出。
	/// 营地/迁徙队伍等“尚未落入地块人口块”的人群也能按同一劳动—土地关系产粮。
	/// </summary>
	public static float ComputeForLabor(TileData tile, float farmers, float assetMultiplier = 1f)
	{
		if (!tile.exists || !tile.isLand || !IsFinite(farmers) || farmers <= 0f
			|| !IsFinite(tile.fertility) || !IsFinite(tile.development)
			|| !IsFinite(tile.npp) || tile.npp < 0f)
		{
			return 0f;
		}
		float fertility = Mathf.Clamp01(tile.fertility);
		if (fertility <= 0.02f)
		{
			return 0f;
		}
		// 普通陆地的真实零 NPP 是不毛状态；河流／海岸另有既有灌溉与运输下限。
		if (tile.nppInitialized && tile.npp <= 0f && !tile.isRiver && !tile.isCoast) return 0f;
		float npp = EffectiveNpp(tile);
		float development = Mathf.Clamp01(tile.development);
		float assets = !IsFinite(assetMultiplier) ? 1f : Mathf.Clamp(assetMultiplier, 1f, MaxAssetMultiplier);
		float result = farmers * OutputPerFarmerPerDay
			* (0.2f + 0.8f * fertility)
			* (0.5f + 0.5f * npp)
			* (0.7f + 0.3f * development)
			* assets;
		return IsFinite(result) && result > 0f ? result : 0f;
	}

	private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
}
