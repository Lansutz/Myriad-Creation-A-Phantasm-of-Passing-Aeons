using System.Collections.Generic;
using MyriadCreation.Core.Data;
using MyriadCreation.World.Settlement;

namespace MyriadCreation.Simulation.WorldState
{
    /// <summary>当前世界规则及聚落空间实体的唯一运行时入口。</summary>
    public partial class GameWorld
    {
        /// <summary>局内规则随 SaveSystem 入档；绝不写入 PlayerPrefs。</summary>
        public WorldRuleSettings WorldRules = WorldRuleSettings.CreateDefault();

        /// <summary>组织身份列表；每个组织必须由 OrganizationCarrierSystem 绑定空间承载物。</summary>
        public List<OrganizationData> Organizations = new List<OrganizationData>();

        public bool TryCreateOrganization(int settlementAnchorId, OrganizationType type,
            string displayName, string districtBlockId,
            out OrganizationData organization, out string reason)
        {
            organization = null;
            if (settlements == null || !settlements.TryGetValue(settlementAnchorId, out SettlementData settlement))
            {
                reason = "组织所属聚落不存在。";
                return false;
            }
            WorldRules = WorldRuleSettings.NormalizeOrDefault(WorldRules);
            return OrganizationCarrierSystem.TryCreate(Organizations, settlement, type,
                displayName, districtBlockId, WorldRules, out organization, out reason);
        }

        public bool TryCreateIndependentEstate(ProductionEstateKind kind, int anchorId,
            string displayName, out SettlementData settlement, out string reason)
        {
            settlement = null;
            if (settlements == null)
            {
                reason = "当前世界聚落表尚未初始化。";
                return false;
            }
            if (settlements.ContainsKey(anchorId))
            {
                reason = "该锚点已经存在聚落，不能重复创建独立农场或庄园。";
                return false;
            }
            if (anchors == null || !anchors.TryGetValue(anchorId, out var anchor) || anchor == null)
            {
                reason = "独立农场或庄园必须依托当前世界的真实锚点。";
                return false;
            }
            WorldRules = WorldRuleSettings.NormalizeOrDefault(WorldRules);
            if (!ProductionEstateFactory.TryCreateIndependent(kind, anchorId, displayName,
                    WorldRules, out settlement, out reason)) return false;
            settlement.anchor = anchor;
            settlements[anchorId] = settlement;
            _economyManager?.InvalidateCropYieldCache();
            return true;
        }

        public void ReconcileOrganizations()
        {
            OrganizationCarrierSystem.Reconcile(Organizations, settlements?.Values);
        }
    }
}
