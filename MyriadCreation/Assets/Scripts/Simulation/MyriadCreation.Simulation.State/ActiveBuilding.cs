using System;

namespace MyriadCreation.Simulation.State
{
[Serializable]
public class ActiveBuilding
{
	public int buildingId;

	public int tileIndex;

	public int realmId;

	public int constructionDays;

	public int remainingDays;

	public bool isComplete;

	public int constructionPlanId = -1;

	public int builderCharacterId = -1;

	public int innovationId = -1;

	/// <summary>升级前置建筑；0 表示新建。</summary>
	public int upgradeFromBuildingId;

	/// <summary>既有聚落建筑节点；升级完工前保持原建筑与容量不变。</summary>
	public string upgradeTargetBlockId = string.Empty;

	/// <summary>新建仓储完工后的真实建筑节点；用于拆除与读档后的实体对账。</summary>
	public string completedBlockId = string.Empty;

	public bool ManagedByPlan => constructionPlanId >= 0;
}
}
