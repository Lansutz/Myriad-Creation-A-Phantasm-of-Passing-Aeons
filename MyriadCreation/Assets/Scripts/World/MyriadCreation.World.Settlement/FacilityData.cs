using System;

namespace MyriadCreation.World.Settlement
{
[Serializable]
public sealed class FacilityData
{
	public string facilityId = Guid.NewGuid().ToString("D");

	public FacilityType facilityType;

	public ConstructionState constructionState;

	public FacilityDamageState damageState;

	public string material = string.Empty;

	public FacilityForm facilityForm = new FacilityForm();

	/// <summary>设施对应的建筑节点；空值仅用于城防等旧式独立设施。</summary>
	public string hostBlockId = string.Empty;

	/// <summary>所属区划建筑 ID；空值表示聚落公共区，不参与单一区划容量统计。</summary>
	public string districtBlockId = string.Empty;

	public float repairProgress;
}
}
