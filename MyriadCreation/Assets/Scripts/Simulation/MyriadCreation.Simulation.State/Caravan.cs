using System;
using System.Collections.Generic;
using MyriadCreation.Core.Data;
using MyriadCreation.Content.Definitions;

namespace MyriadCreation.Simulation.State
{
public class Caravan
{
	public int caravanId;

	public int fromRegionId;

	public int toRegionId;

	/// <summary>真实目的聚落 anchorId；-1 表示旧档或区域级商队尚未绑定聚落。</summary>
	public int toSettlementId = -1;

	public int currentNodeIndex;

	[NonSerialized]
	public Dictionary<int, float> cargo = new Dictionary<int, float>();

	public float capacity = 500f;

	public float speed = 1f;

	public bool isMoving = true;

	/// <summary>本次运输方式（陆运/河运/海运）。</summary>
	public MyriadCreation.World.Hydrology.TransportMode transportMode;

	public float moveProgress;

	public float GetCargoWeight(Dictionary<int, GoodsDef> goodsDefs)
	{
		float num = 0f;
		foreach (KeyValuePair<int, float> item in cargo)
		{
			if (goodsDefs.TryGetValue(item.Key, out var value))
			{
				num += item.Value * value.weight;
			}
		}
		return num;
	}

	public bool MoveTick(TradeRoute route, TileData[] tiles)
	{
		if (!isMoving || route == null || route.isBlocked || route.nodeTileIndices == null
			|| route.nodeTileIndices.Count == 0 || float.IsNaN(route.currentEfficiency)
			|| float.IsInfinity(route.currentEfficiency) || route.currentEfficiency <= 0f)
		{
			return false;
		}
		moveProgress += speed * route.currentEfficiency;
		if (moveProgress >= 1f)
		{
			moveProgress = 0f;
			currentNodeIndex++;
			if (currentNodeIndex >= route.nodeTileIndices.Count)
			{
				isMoving = false;
				return true;
			}
		}
		return false;
	}
}

[Serializable]
public class CaravanCargoSaveData
{
	public int goodsId;
	public float amount;
}

/// <summary>在途商队的显式存档投影；cargo 字典本身仍不直接序列化。</summary>
[Serializable]
public class CaravanSaveData
{
	public int caravanId;
	public int fromRegionId;
	public int toRegionId;
	/// <summary>旧 JSON 缺省 -1；恢复时按真实路线确定性补绑定，不引入新存档段。</summary>
	public int toSettlementId = -1;
	public int currentNodeIndex;
	public float capacity = 500f;
	public float speed = 1f;
	public bool isMoving = true;
	public MyriadCreation.World.Hydrology.TransportMode transportMode;
	public float moveProgress;
	public int stuckDays;
	public List<CaravanCargoSaveData> cargo = new List<CaravanCargoSaveData>();
}
}
