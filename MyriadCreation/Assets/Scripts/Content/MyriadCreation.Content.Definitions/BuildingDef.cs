using System;
using System.Collections.Generic;

namespace MyriadCreation.Content.Definitions
{
[Serializable]
public struct BuildingDef
{
	public int buildingId;

	public string buildingName;

	public BuildingCategory category;

	public int tier;

	public float buildCost;

	[NonSerialized]
	public Dictionary<int, float> materialCost;

	public int buildDays;

	public float maintenanceCost;

	/// <summary>建造门槛：政权须已掌握该革新；0 表示无门槛。</summary>
	public int requiredInnovation;

	/// <summary>实际仓储类别；None 表示该建筑不提供实体仓储容量。</summary>
	public StorageKind storageKind;

	/// <summary>每一建筑等级提供的容量；只有真实完工且未失效的设施计入。</summary>
	public float capacityPerTier;

	/// <summary>升级前置建筑 id；0 表示新建而非升级。</summary>
	public int upgradeFrom;

	/// <summary>升级实际消耗的材料；为空时回退 materialCost。</summary>
	[NonSerialized]
	public Dictionary<int, float> upgradeMaterials;

	/// <summary>升级工期；0 时回退 buildDays。</summary>
	public int upgradeDays;
}
}
