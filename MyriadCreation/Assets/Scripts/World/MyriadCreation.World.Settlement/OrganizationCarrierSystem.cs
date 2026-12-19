using System;
using System.Collections.Generic;
using MyriadCreation.Core.Data;

namespace MyriadCreation.World.Settlement
{
    /// <summary>组织创建与承载物生命周期；不建立无空间地点的组织。</summary>
    public static class OrganizationCarrierSystem
    {
        public static bool TryCreate(IList<OrganizationData> organizations, SettlementData settlement,
            OrganizationType type, string displayName, string districtBlockId,
            WorldRuleSettings settings, out OrganizationData organization, out string reason)
        {
            organization = null;
            reason = string.Empty;
            if (organizations == null)
            {
                reason = "组织集合不存在。";
                return false;
            }
            if (settlement == null || settlement.IsRuined)
            {
                reason = "组织必须依托未毁灭的聚落。";
                return false;
            }
            if (string.IsNullOrWhiteSpace(displayName))
            {
                reason = "组织名称不能为空。";
                return false;
            }

            SettlementBlock district = null;
            if (!string.IsNullOrEmpty(districtBlockId))
            {
                district = settlement.FindBlock(districtBlockId);
                if (district == null || district.kind != SettlementBlockKind.District)
                {
                    reason = "组织所属区划不存在。";
                    return false;
                }
            }

            SettlementBlockKind blockKind = type == OrganizationType.Guild
                ? SettlementBlockKind.GuildHall
                : SettlementBlockKind.Administration;
            FacilityType facilityType = type == OrganizationType.Guild
                ? FacilityType.GuildHall
                : FacilityType.AssociationHall;

            // 先同时检查两种容量，再一次性落地，避免只留下半个承载物。
            if (!SettlementStructureCapacity.CanAddBlock(
                    settlement, blockKind, district, settings, out reason)
                || !SettlementStructureCapacity.CanAddFacility(
                    settlement, settlement, districtBlockId, settings, out reason)) return false;

            SettlementBlock block = settlement.AddBlock(blockKind, district, builderName: displayName.Trim());
            FacilityData facility = SettlementStructureCapacity.AddFacility(
                settlement, settlement, facilityType, block.blockId, districtBlockId, settings, out reason);
            if (facility == null)
            {
                // 前置检查后的单线程创建不应失败；若未来规则改变，立即回滚建筑，保持原子性。
                RemoveBlock(settlement.blocks, block.blockId);
                return false;
            }

            organization = new OrganizationData
            {
                organizationType = type,
                displayName = displayName.Trim(),
                settlementSiteId = settlement.siteId,
                hostBlockId = block.blockId,
                hostFacilityId = facility.facilityId,
                isActive = true
            };
            organizations.Add(organization);
            return true;
        }

        /// <summary>读档、拆除或损毁后统一对账；身份和关联 ID 保留，活跃状态由真实承载物决定。</summary>
        public static void Reconcile(IList<OrganizationData> organizations,
            IEnumerable<SettlementData> settlements)
        {
            if (organizations == null) return;
            var bySite = new Dictionary<string, SettlementData>(StringComparer.Ordinal);
            if (settlements != null)
            {
                foreach (SettlementData settlement in settlements)
                {
                    if (settlement != null && !string.IsNullOrEmpty(settlement.siteId))
                        bySite[settlement.siteId] = settlement;
                }
            }

            for (int i = 0; i < organizations.Count; i++)
            {
                OrganizationData organization = organizations[i];
                if (organization == null) continue;
                organization.isActive = false;
                if (!organization.HasCarrier
                    || !bySite.TryGetValue(organization.settlementSiteId, out SettlementData settlement)
                    || settlement.IsRuined) continue;

                SettlementBlock block = settlement.FindBlock(organization.hostBlockId);
                FacilityData facility = FindFacility(settlement, organization.hostFacilityId);
                organization.isActive = block != null && block.enabled
                    && facility != null
                    && facility.constructionState == ConstructionState.Complete
                    && facility.damageState != FacilityDamageState.Destroyed
                    && facility.damageState != FacilityDamageState.Disabled;
            }
        }

        public static OrganizationData FindByFacility(IList<OrganizationData> organizations, string facilityId)
        {
            if (organizations == null || string.IsNullOrEmpty(facilityId)) return null;
            for (int i = 0; i < organizations.Count; i++)
            {
                OrganizationData organization = organizations[i];
                if (organization != null && string.Equals(
                    organization.hostFacilityId, facilityId, StringComparison.Ordinal)) return organization;
            }
            return null;
        }

        private static FacilityData FindFacility(HabitationSite site, string facilityId)
        {
            if (site?.facilities == null) return null;
            for (int i = 0; i < site.facilities.Count; i++)
            {
                FacilityData facility = site.facilities[i];
                if (facility != null && string.Equals(facility.facilityId, facilityId, StringComparison.Ordinal))
                    return facility;
            }
            return null;
        }

        private static bool RemoveBlock(IList<SettlementBlock> blocks, string blockId)
        {
            if (blocks == null) return false;
            for (int i = 0; i < blocks.Count; i++)
            {
                SettlementBlock block = blocks[i];
                if (block == null) continue;
                if (block.blockId == blockId)
                {
                    blocks.RemoveAt(i);
                    return true;
                }
                if (RemoveBlock(block.children, blockId)) return true;
            }
            return false;
        }
    }
}
