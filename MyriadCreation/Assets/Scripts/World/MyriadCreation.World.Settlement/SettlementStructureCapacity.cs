using System;
using System.Collections.Generic;
using MyriadCreation.Core.Data;

namespace MyriadCreation.World.Settlement
{
    /// <summary>
    /// 聚落／区划建筑与设施容量的唯一规则实现。
    /// 调低上限不删除既有实体，只拒绝之后的超限新增。
    /// </summary>
    public static class SettlementStructureCapacity
    {
        public static int CountBuildings(SettlementData settlement)
        {
            int count = 0;
            if (settlement?.blocks == null) return 0;
            for (int i = 0; i < settlement.blocks.Count; i++)
                CountBuildingNodes(settlement.blocks[i], false, ref count);
            return count;
        }

        public static int CountDistrictBuildings(SettlementData settlement, string districtBlockId)
        {
            SettlementBlock district = FindDistrict(settlement, districtBlockId);
            if (district?.children == null) return 0;
            int count = 0;
            for (int i = 0; i < district.children.Count; i++)
                CountBuildingNodes(district.children[i], true, ref count);
            return count;
        }

        public static int CountFacilities(HabitationSite site)
        {
            if (site?.facilities == null) return 0;
            int count = 0;
            for (int i = 0; i < site.facilities.Count; i++)
                if (site.facilities[i] != null) count++;
            return count;
        }

        public static int CountDistrictFacilities(HabitationSite site, string districtBlockId)
        {
            if (site?.facilities == null || string.IsNullOrEmpty(districtBlockId)) return 0;
            int count = 0;
            for (int i = 0; i < site.facilities.Count; i++)
            {
                FacilityData facility = site.facilities[i];
                if (facility != null && string.Equals(
                    facility.districtBlockId, districtBlockId, StringComparison.Ordinal)) count++;
            }
            return count;
        }

        public static bool CanAddBlock(SettlementData settlement, SettlementBlockKind kind,
            SettlementBlock parent, WorldRuleSettings settings, out string reason)
        {
            reason = string.Empty;
            if (settlement == null)
            {
                reason = "聚落不存在。";
                return false;
            }
            if (settlement.IsRuined)
            {
                reason = "废墟不能新增建筑。";
                return false;
            }
            if (parent != null && !ContainsBlockReference(settlement, parent))
            {
                reason = "父级建筑不属于当前聚落。";
                return false;
            }
            if (kind == SettlementBlockKind.District) return true;

            WorldRuleSettings rules = WorldRuleSettings.NormalizeOrDefault(settings);
            if (CountBuildings(settlement) >= rules.settlementBuildingLimit)
            {
                reason = $"聚落建筑已达上限（{rules.settlementBuildingLimit}）。";
                return false;
            }

            string districtId = FindContainingDistrictId(settlement, parent);
            if (!string.IsNullOrEmpty(districtId)
                && CountDistrictBuildings(settlement, districtId) >= rules.districtBuildingLimit)
            {
                reason = $"区划建筑已达上限（{rules.districtBuildingLimit}）。";
                return false;
            }
            return true;
        }

        public static bool CanAddFacility(HabitationSite site, SettlementData settlement,
            string districtBlockId, WorldRuleSettings settings, out string reason)
        {
            reason = string.Empty;
            if (site == null)
            {
                reason = "承载聚落不存在。";
                return false;
            }
            WorldRuleSettings rules = WorldRuleSettings.NormalizeOrDefault(settings);
            if (CountFacilities(site) >= rules.settlementFacilityLimit)
            {
                reason = $"聚落设施已达上限（{rules.settlementFacilityLimit}）。";
                return false;
            }
            if (!string.IsNullOrEmpty(districtBlockId))
            {
                if (FindDistrict(settlement, districtBlockId) == null)
                {
                    reason = "设施所属区划不存在。";
                    return false;
                }
                if (CountDistrictFacilities(site, districtBlockId) >= rules.districtFacilityLimit)
                {
                    reason = $"区划设施已达上限（{rules.districtFacilityLimit}）。";
                    return false;
                }
            }
            return true;
        }

        public static SettlementBlock AddBlock(SettlementData settlement, SettlementBlockKind kind,
            SettlementBlock parent, WorldRuleSettings settings, out string reason)
        {
            if (!CanAddBlock(settlement, kind, parent, settings, out reason)) return null;
            return settlement.AddBlock(kind, parent);
        }

        public static FacilityData AddFacility(HabitationSite site, SettlementData settlement,
            FacilityType type, string hostBlockId, string districtBlockId,
            WorldRuleSettings settings, out string reason)
        {
            if (!CanAddFacility(site, settlement, districtBlockId, settings, out reason)) return null;
            if (!string.IsNullOrEmpty(hostBlockId))
            {
                SettlementBlock host = settlement?.FindBlock(hostBlockId);
                if (host == null || host.kind == SettlementBlockKind.District)
                {
                    reason = "设施宿主建筑不存在。";
                    return null;
                }
                string hostDistrictId = FindContainingDistrictId(settlement, host);
                if (!string.Equals(hostDistrictId, districtBlockId ?? string.Empty,
                    StringComparison.Ordinal))
                {
                    reason = "设施区划必须与宿主建筑一致。";
                    return null;
                }
            }
            if (site.facilities == null) site.facilities = new List<FacilityData>();
            var facility = new FacilityData
            {
                facilityType = type,
                constructionState = ConstructionState.Complete,
                damageState = FacilityDamageState.Intact,
                hostBlockId = hostBlockId ?? string.Empty,
                districtBlockId = districtBlockId ?? string.Empty
            };
            site.facilities.Add(facility);
            return facility;
        }

        public static string FindContainingDistrictId(SettlementData settlement, SettlementBlock parent)
        {
            if (settlement?.blocks == null || parent == null) return string.Empty;
            for (int i = 0; i < settlement.blocks.Count; i++)
            {
                string districtId = string.Empty;
                if (Contains(settlement.blocks[i], parent, ref districtId)) return districtId;
            }
            return string.Empty;
        }

        private static SettlementBlock FindDistrict(SettlementData settlement, string districtBlockId)
        {
            if (string.IsNullOrEmpty(districtBlockId)) return null;
            SettlementBlock block = settlement?.FindBlock(districtBlockId);
            return block != null && block.kind == SettlementBlockKind.District ? block : null;
        }

        private static bool ContainsBlockReference(SettlementData settlement, SettlementBlock target)
        {
            if (settlement?.blocks == null || target == null) return false;
            for (int i = 0; i < settlement.blocks.Count; i++)
            {
                string ignoredDistrictId = string.Empty;
                if (Contains(settlement.blocks[i], target, ref ignoredDistrictId)) return true;
            }
            return false;
        }

        private static bool Contains(SettlementBlock current, SettlementBlock target, ref string districtId)
        {
            if (current == null) return false;
            string previousDistrict = districtId;
            if (current.kind == SettlementBlockKind.District) districtId = current.blockId;
            if (ReferenceEquals(current, target)) return true;
            if (current.children != null)
            {
                for (int i = 0; i < current.children.Count; i++)
                    if (Contains(current.children[i], target, ref districtId)) return true;
            }
            districtId = previousDistrict;
            return false;
        }

        private static void CountBuildingNodes(SettlementBlock block, bool stopAtNestedDistrict, ref int count)
        {
            if (block == null) return;
            if (block.kind == SettlementBlockKind.District)
            {
                if (stopAtNestedDistrict) return;
            }
            else
            {
                count++;
            }
            if (block.children == null) return;
            for (int i = 0; i < block.children.Count; i++)
                CountBuildingNodes(block.children[i], stopAtNestedDistrict, ref count);
        }
    }
}
