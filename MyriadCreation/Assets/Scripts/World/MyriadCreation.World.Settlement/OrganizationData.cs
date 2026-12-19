using System;

namespace MyriadCreation.World.Settlement
{
    public enum OrganizationType
    {
        Association,
        Guild
    }

    /// <summary>
    /// 世界中的组织实体。组织不是悬浮数据：settlementSiteId + hostBlockId + hostFacilityId
    /// 始终指向既有聚落空间链；承载物毁坏时保留历史身份但转为非活跃。
    /// </summary>
    [Serializable]
    public sealed class OrganizationData
    {
        public string organizationId = Guid.NewGuid().ToString("D");
        public OrganizationType organizationType;
        public string displayName = string.Empty;
        public string settlementSiteId = string.Empty;
        public string hostBlockId = string.Empty;
        public string hostFacilityId = string.Empty;
        public bool isActive = true;

        public bool HasCarrier =>
            !string.IsNullOrEmpty(settlementSiteId)
            && !string.IsNullOrEmpty(hostBlockId)
            && !string.IsNullOrEmpty(hostFacilityId);
    }
}
