using System;
using System.Collections.Generic;

namespace MyriadCreation.Simulation.Units
{
[Serializable]
public class PackAnimalProvisioningRequest
{
	public int goodsId;

	public int count;
}

[Serializable]
public struct UnitProvisioningCost
{
	/// <summary>物产 id 的"无效/未指定"哨兵。0 号是粮食，是合法 id，不能当哨兵用。</summary>
	public const int InvalidGoodsId = -1;
	public const int HorseGoodsId = 20;

	public float food;

	public float money;

	public int horses;

	/// <summary>单一通用驮畜批次的真实货号与数量；与旧 horses 批次互斥。</summary>
	public int packAnimalGoodsId;

	public int packAnimals;

	/// <summary>一次请求内的多物种清单；与旧 horses、单物种 packAnimals 批次互斥。</summary>
	public List<PackAnimalProvisioningRequest> packAnimalRequests;

	public int carts;

	public int foodGoodsId;

	public int currencyGoodsId;

	/// <summary>
	/// 传令官补给：口粮按"每日需求 × 预计行程天数 + 缓冲"算，而不是拍脑袋线性式。
	/// 骑马队伍每日消耗 = 1 人 + 1 马 = 2/天；无实货马匹时由调用方改走步行，只有 1 人口粮。
	/// 行军保守按 1 格/天估（MapActor 逐格移动），再留 3 天缓冲与 15% 损耗余量。
	/// </summary>
	public static UnitProvisioningCost ForCourier(
		float distanceTiles, int foodGoodsId = InvalidGoodsId,
		int currencyGoodsId = InvalidGoodsId, bool mounted = true)
	{
		float num = Math.Max(0f, distanceTiles);
		float days = num; // 保守：1 格/天
		float demandPerDay = mounted ? 2f : 1f;
		return new UnitProvisioningCost
		{
			food = demandPerDay * (days + 3f) * 1.15f,
			money = 4f + num * 0.04f,
			horses = mounted ? 1 : 0,
			packAnimalGoodsId = InvalidGoodsId,
			packAnimals = 0,
			packAnimalRequests = null,
			carts = 0,
			foodGoodsId = foodGoodsId,
			currencyGoodsId = currencyGoodsId
		};
	}
}
}
