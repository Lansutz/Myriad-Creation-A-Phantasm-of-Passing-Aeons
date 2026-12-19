using System;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;

namespace MyriadCreation.World.Settlement
{
    public enum ProductionEstateKind
    {
        Farm,
        Manor
    }

    /// <summary>
    /// 农场／庄园共享实体工厂：既可挂入既有聚落—区划链，也可创建独立聚落。
    /// 两种形态都产生 SettlementBlock + FacilityData，不另建抽象生产点。
    /// </summary>
    public static class ProductionEstateFactory
    {
        public static bool TryAddToSettlement(SettlementData settlement, ProductionEstateKind kind,
            string districtBlockId, string displayName, WorldRuleSettings settings,
            out SettlementBlock block, out FacilityData facility, out string reason)
        {
            block = null;
            facility = null;
            reason = string.Empty;
            if (settlement == null || settlement.IsRuined)
            {
                reason = "农场或庄园必须依托未毁灭的聚落。";
                return false;
            }

            SettlementBlock district = null;
            if (!string.IsNullOrEmpty(districtBlockId))
            {
                district = settlement.FindBlock(districtBlockId);
                if (district == null || district.kind != SettlementBlockKind.District)
                {
                    reason = "生产实体所属区划不存在。";
                    return false;
                }
            }

            SettlementBlockKind blockKind = kind == ProductionEstateKind.Farm
                ? SettlementBlockKind.Farm
                : SettlementBlockKind.Manor;
            FacilityType facilityType = kind == ProductionEstateKind.Farm
                ? FacilityType.Farm
                : FacilityType.Manor;
            if (!SettlementStructureCapacity.CanAddBlock(settlement, blockKind, district, settings, out reason)
                || !SettlementStructureCapacity.CanAddFacility(
                    settlement, settlement, districtBlockId, settings, out reason)) return false;

            string fallbackName = kind == ProductionEstateKind.Farm ? "农场" : "庄园";
            block = settlement.AddBlock(blockKind, district,
                builderName: string.IsNullOrWhiteSpace(displayName) ? fallbackName : displayName.Trim());
            block.hasSpatialData = true;
            facility = SettlementStructureCapacity.AddFacility(
                settlement, settlement, facilityType, block.blockId, districtBlockId, settings, out reason);
            if (facility == null)
            {
                // 与组织工厂一致：失败不能遗留无设施的生产建筑。
                if (district != null) district.children.Remove(block);
                else settlement.blocks.Remove(block);
                block = null;
                return false;
            }
            return true;
        }

        public static bool TryCreateIndependent(ProductionEstateKind kind, int anchorId,
            string displayName, WorldRuleSettings settings,
            out SettlementData settlement, out string reason)
        {
            settlement = null;
            reason = string.Empty;
            if (anchorId < 0)
            {
                reason = "独立农场或庄园必须拥有有效地块锚点。";
                return false;
            }

            string fallbackName = kind == ProductionEstateKind.Farm ? "独立农场" : "独立庄园";
            settlement = new SettlementData
            {
                siteMode = SiteMode.SedentarySettlement,
                anchorId = anchorId,
                settlementName = string.IsNullOrWhiteSpace(displayName) ? fallbackName : displayName.Trim(),
                siteClass = kind == ProductionEstateKind.Farm ? "farm" : "manor",
                settlementForm = SettlementForm.Village,
                settlementLevel = SettlementLevel.LevelI,
                primaryFunction = SettlementFunction.Agricultural,
                secondaryFunctions = SettlementFunction.Agricultural,
                primarySector = EconomicSector.Agriculture
            };
            settlement.InitializeModeData(SiteMode.SedentarySettlement);

            if (!TryAddToSettlement(settlement, kind, string.Empty, settlement.settlementName,
                    settings, out _, out _, out reason))
            {
                settlement = null;
                return false;
            }
            return true;
        }
    }
}
