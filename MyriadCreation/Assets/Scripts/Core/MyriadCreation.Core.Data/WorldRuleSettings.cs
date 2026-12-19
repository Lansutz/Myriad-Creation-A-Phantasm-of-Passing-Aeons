using System;

namespace MyriadCreation.Core.Data
{
    /// <summary>
    /// 当前世界／当前存档的局内规则。与 PlayerPrefs 中的应用偏好严格分离。
    /// 这里只放会改变当前世界模拟规则的值，不放分辨率、音量、UI 或自动存档偏好。
    /// </summary>
    [Serializable]
    public sealed class WorldRuleSettings
    {
        public const int MaxStructureLimit = 4096;

        public const int DefaultSettlementBuildingLimit = 128;
        public const int DefaultSettlementFacilityLimit = 64;
        public const int DefaultDistrictBuildingLimit = 32;
        public const int DefaultDistrictFacilityLimit = 16;

        /// <summary>单个聚落允许的建筑节点总数；0 表示禁止继续新建，不删除既有建筑。</summary>
        public int settlementBuildingLimit = DefaultSettlementBuildingLimit;

        /// <summary>单个聚落允许的设施总数；0 表示禁止继续新建，不删除既有设施。</summary>
        public int settlementFacilityLimit = DefaultSettlementFacilityLimit;

        /// <summary>单个区划允许的建筑节点总数；不重复计算嵌套区划。</summary>
        public int districtBuildingLimit = DefaultDistrictBuildingLimit;

        /// <summary>单个区划允许的设施总数。</summary>
        public int districtFacilityLimit = DefaultDistrictFacilityLimit;

        public static WorldRuleSettings CreateDefault() => new WorldRuleSettings();

        public WorldRuleSettings Clone()
        {
            return new WorldRuleSettings
            {
                settlementBuildingLimit = settlementBuildingLimit,
                settlementFacilityLimit = settlementFacilityLimit,
                districtBuildingLimit = districtBuildingLimit,
                districtFacilityLimit = districtFacilityLimit
            };
        }

        public void Normalize()
        {
            settlementBuildingLimit = ClampLimit(settlementBuildingLimit);
            settlementFacilityLimit = ClampLimit(settlementFacilityLimit);
            districtBuildingLimit = ClampLimit(districtBuildingLimit);
            districtFacilityLimit = ClampLimit(districtFacilityLimit);
        }

        public static WorldRuleSettings NormalizeOrDefault(WorldRuleSettings value)
        {
            WorldRuleSettings result = value?.Clone() ?? CreateDefault();
            result.Normalize();
            return result;
        }

        private static int ClampLimit(int value)
        {
            return Math.Min(MaxStructureLimit, Math.Max(0, value));
        }
    }
}
