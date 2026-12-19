using System.Collections.Generic;
using MyriadCreation.Core.Data;
using MyriadCreation.Simulation.WorldState;
using MyriadCreation.World;
using MyriadCreation.World.Anchor;
using MyriadCreation.World.Settlement;
using NUnit.Framework;
using UnityEngine;

namespace MyriadCreation.Tests.EditMode
{
    public sealed class WorldRuleAndCarrierTests
    {
        private static SettlementData Settlement()
        {
            return new SettlementData { settlementName = "测试聚落" };
        }

        private static SettlementBlock District(SettlementData settlement, CityDistrictType type)
        {
            SettlementBlock district = settlement.AddBlock(SettlementBlockKind.District);
            district.districtType = type;
            return district;
        }

        [Test]
        public void WorldRules_Normalize_ClonesAndClampsWithoutTouchingSource()
        {
            var source = new WorldRuleSettings
            {
                settlementBuildingLimit = -5,
                settlementFacilityLimit = 99999,
                districtBuildingLimit = 7,
                districtFacilityLimit = 8
            };
            WorldRuleSettings normalized = WorldRuleSettings.NormalizeOrDefault(source);
            Assert.AreNotSame(source, normalized);
            Assert.AreEqual(0, normalized.settlementBuildingLimit);
            Assert.AreEqual(WorldRuleSettings.MaxStructureLimit, normalized.settlementFacilityLimit);
            Assert.AreEqual(7, normalized.districtBuildingLimit);
            Assert.AreEqual(-5, source.settlementBuildingLimit, "读取设置副本不得反写调用方对象");
            Assert.AreEqual(WorldRuleSettings.DefaultSettlementBuildingLimit,
                WorldRuleSettings.NormalizeOrDefault(null).settlementBuildingLimit);
        }

        [Test]
        public void Capacity_LoweringLimitPreservesExistingButRejectsNew()
        {
            SettlementData settlement = Settlement();
            var rules = new WorldRuleSettings { settlementBuildingLimit = 1 };
            Assert.IsNotNull(SettlementStructureCapacity.AddBlock(
                settlement, SettlementBlockKind.Farm, null, rules, out _));
            int existing = SettlementStructureCapacity.CountBuildings(settlement);
            rules.settlementBuildingLimit = 0;
            Assert.IsNull(SettlementStructureCapacity.AddBlock(
                settlement, SettlementBlockKind.Manor, null, rules, out string reason));
            StringAssert.Contains("上限", reason);
            Assert.AreEqual(existing, SettlementStructureCapacity.CountBuildings(settlement));
            Assert.IsNotNull(settlement.GetBlock(SettlementBlockKind.Farm));
        }

        [Test]
        public void Capacity_DistrictsAreIndependentAndNestedDistrictIsNotDoubleCounted()
        {
            SettlementData settlement = Settlement();
            SettlementBlock first = District(settlement, CityDistrictType.Agricultural);
            SettlementBlock second = District(settlement, CityDistrictType.Commercial);
            var rules = new WorldRuleSettings { districtBuildingLimit = 1 };
            Assert.IsNotNull(SettlementStructureCapacity.AddBlock(
                settlement, SettlementBlockKind.Farm, first, rules, out _));
            Assert.IsNull(SettlementStructureCapacity.AddBlock(
                settlement, SettlementBlockKind.Manor, first, rules, out _));
            Assert.IsNotNull(SettlementStructureCapacity.AddBlock(
                settlement, SettlementBlockKind.Market, second, rules, out _));
            Assert.AreEqual(1, SettlementStructureCapacity.CountDistrictBuildings(settlement, first.blockId));
            Assert.AreEqual(1, SettlementStructureCapacity.CountDistrictBuildings(settlement, second.blockId));
            Assert.AreEqual(2, SettlementStructureCapacity.CountBuildings(settlement));
        }

        [Test]
        public void Capacity_BuildingsAndFacilitiesHaveSeparateBudgets()
        {
            SettlementData settlement = Settlement();
            SettlementBlock district = District(settlement, CityDistrictType.Artisanal);
            var rules = new WorldRuleSettings
            {
                settlementBuildingLimit = 10,
                settlementFacilityLimit = 1,
                districtBuildingLimit = 10,
                districtFacilityLimit = 1
            };
            Assert.IsNotNull(SettlementStructureCapacity.AddFacility(settlement, settlement,
                FacilityType.Farm, string.Empty, district.blockId, rules, out _));
            Assert.IsNotNull(SettlementStructureCapacity.AddBlock(
                settlement, SettlementBlockKind.Farm, district, rules, out _),
                "设施达到上限不应误占建筑预算");
            Assert.IsNull(SettlementStructureCapacity.AddFacility(settlement, settlement,
                FacilityType.Manor, string.Empty, district.blockId, rules, out _));
        }

        [Test]
        public void Capacity_RejectsForeignParentAndOrphanFacilityHost()
        {
            SettlementData settlement = Settlement();
            SettlementData other = Settlement();
            SettlementBlock foreignParent = other.AddBlock(SettlementBlockKind.District);
            Assert.IsNull(SettlementStructureCapacity.AddBlock(
                settlement, SettlementBlockKind.Farm, foreignParent, null, out string parentReason));
            StringAssert.Contains("不属于当前聚落", parentReason);
            Assert.AreEqual(0, SettlementStructureCapacity.CountBuildings(settlement));

            Assert.IsNull(SettlementStructureCapacity.AddFacility(settlement, settlement,
                FacilityType.Farm, "missing-block", string.Empty, null, out string hostReason));
            StringAssert.Contains("宿主建筑不存在", hostReason);
            Assert.AreEqual(0, SettlementStructureCapacity.CountFacilities(settlement));

            SettlementBlock district = District(settlement, CityDistrictType.Agricultural);
            SettlementBlock rootFarm = settlement.AddBlock(SettlementBlockKind.Farm);
            Assert.IsNull(SettlementStructureCapacity.AddFacility(settlement, settlement,
                FacilityType.Farm, rootFarm.blockId, district.blockId, null, out string mismatchReason));
            StringAssert.Contains("区划必须", mismatchReason);
            Assert.AreEqual(0, SettlementStructureCapacity.CountFacilities(settlement));
        }

        [Test]
        public void Organization_CreateAlwaysProducesStableSpatialCarrier()
        {
            SettlementData settlement = Settlement();
            SettlementBlock district = District(settlement, CityDistrictType.Artisanal);
            var organizations = new List<OrganizationData>();
            Assert.IsTrue(OrganizationCarrierSystem.TryCreate(organizations, settlement,
                OrganizationType.Guild, "织工行会", district.blockId,
                WorldRuleSettings.CreateDefault(), out OrganizationData guild, out _));
            Assert.IsTrue(guild.HasCarrier);
            Assert.AreEqual(settlement.siteId, guild.settlementSiteId);
            SettlementBlock block = settlement.FindBlock(guild.hostBlockId);
            Assert.IsNotNull(block);
            Assert.AreEqual(SettlementBlockKind.GuildHall, block.kind);
            Assert.AreEqual(district.blockId,
                SettlementStructureCapacity.FindContainingDistrictId(settlement, block));
            Assert.AreSame(guild, OrganizationCarrierSystem.FindByFacility(organizations, guild.hostFacilityId));
            OrganizationCarrierSystem.Reconcile(organizations, new[] { settlement });
            Assert.IsTrue(guild.isActive);
        }

        [Test]
        public void Organization_DestroyedCarrierBecomesInactiveWithoutLosingIdentity()
        {
            SettlementData settlement = Settlement();
            var organizations = new List<OrganizationData>();
            OrganizationCarrierSystem.TryCreate(organizations, settlement, OrganizationType.Guild,
                "石匠行会", string.Empty, null, out OrganizationData guild, out _);
            string id = guild.organizationId;
            FacilityData facility = settlement.facilities.Find(f => f.facilityId == guild.hostFacilityId);
            facility.damageState = FacilityDamageState.Destroyed;
            OrganizationCarrierSystem.Reconcile(organizations, new[] { settlement });
            Assert.IsFalse(guild.isActive);
            Assert.AreEqual(id, guild.organizationId);
            Assert.IsTrue(guild.HasCarrier, "毁损不等于抹除历史承载关系");
            facility.damageState = FacilityDamageState.Intact;
            OrganizationCarrierSystem.Reconcile(organizations, new[] { settlement });
            Assert.IsTrue(guild.isActive);
        }

        [Test]
        public void Organization_FailedCreationHasNoOrphanBlockOrFacility()
        {
            SettlementData settlement = Settlement();
            var organizations = new List<OrganizationData>();
            var rules = new WorldRuleSettings { settlementBuildingLimit = 0 };
            Assert.IsFalse(OrganizationCarrierSystem.TryCreate(organizations, settlement,
                OrganizationType.Guild, "空行会", string.Empty, rules, out _, out _));
            Assert.AreEqual(0, organizations.Count);
            Assert.AreEqual(0, SettlementStructureCapacity.CountBuildings(settlement));
            Assert.AreEqual(0, SettlementStructureCapacity.CountFacilities(settlement));
            Assert.IsFalse(OrganizationCarrierSystem.TryCreate(organizations, settlement,
                OrganizationType.Association, " ", string.Empty, null, out _, out _));
            Assert.AreEqual(0, organizations.Count);
        }

        [Test]
        public void ProductionEstates_SupportEmbeddedAndIndependentForms()
        {
            SettlementData settlement = Settlement();
            SettlementBlock district = District(settlement, CityDistrictType.Agricultural);
            Assert.IsTrue(ProductionEstateFactory.TryAddToSettlement(settlement,
                ProductionEstateKind.Farm, district.blockId, "河东农场", null,
                out SettlementBlock farmBlock, out FacilityData farmFacility, out _));
            Assert.AreEqual(SettlementBlockKind.Farm, farmBlock.kind);
            Assert.AreEqual(FacilityType.Farm, farmFacility.facilityType);
            Assert.AreEqual(farmBlock.blockId, farmFacility.hostBlockId);
            Assert.AreEqual(district.blockId, farmFacility.districtBlockId);

            Assert.IsTrue(ProductionEstateFactory.TryCreateIndependent(ProductionEstateKind.Manor,
                77, "北岭庄园", null, out SettlementData manor, out _));
            Assert.AreEqual(77, manor.anchorId);
            Assert.AreEqual("manor", manor.siteClass);
            Assert.AreEqual(SettlementFunction.Agricultural, manor.primaryFunction);
            Assert.IsNotNull(manor.GetBlock(SettlementBlockKind.Manor));
            Assert.AreEqual(1, manor.facilities.Count);
            Assert.AreEqual(FacilityType.Manor, manor.facilities[0].facilityType);
        }

        [Test]
        public void AnchorGenerator_CreatesFarmManorAndOrdinaryVillageOnSharedPopulationPipeline()
        {
            const int width = 12;
            const int height = 10;
            var tiles = new TileData[width * height];
            var province = new Province { provinceId = 0, centerTileIndex = 0 };
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i] = new TileData
                {
                    tileIndex = i,
                    exists = true,
                    isLand = true,
                    provinceId = 0,
                    fertility = 0.8f,
                    npp = 0.8f,
                    annualPrecipMm = 700f,
                    annualTemp = 16f
                };
                province.memberTiles.Add(i);
            }
            var provinces = new Dictionary<int, Province> { [0] = province };

            var generated = new AnchorGenerator(tiles, width, height, provinces, 17).Generate();
            Assert.AreEqual(4, generated.settlements.Count, "一个省治和三个额外村落，数量不得因庄园形态膨胀");
            int farms = 0;
            int manors = 0;
            int ordinaryVillages = 0;
            var occupiedTiles = new HashSet<int>();
            foreach (SettlementData settlement in generated.settlements.Values)
            {
                Assert.IsTrue(occupiedTiles.Add(settlement.tileIndex), "不同聚落不得占用同一地块");
                Assert.AreSame(generated.anchors[settlement.anchorId], settlement.anchor);
                if (settlement.siteClass == "farm") farms++;
                else if (settlement.siteClass == "manor") manors++;
                else ordinaryVillages++;
                if (settlement.siteClass != "farm" && settlement.siteClass != "manor") continue;

                Assert.AreEqual(1, settlement.facilities.Count);
                FacilityData facility = settlement.facilities[0];
                Assert.IsNotNull(settlement.FindBlock(facility.hostBlockId));
                Assert.Greater(tiles[settlement.tileIndex].populationBlocks.Count, 0,
                    "独立生产聚落必须沿用地块人口块权威");
            }
            Assert.AreEqual(1, farms);
            Assert.AreEqual(1, manors);
            Assert.AreEqual(2, ordinaryVillages, "省治和剩余额外村落仍保持普通聚落形态");
        }

        [Test]
        public void IndependentEstate_WorldEntryRequiresRealAnchorAndRegistersSameSettlement()
        {
            var go = new GameObject("IndependentEstateWorld");
            go.SetActive(false);
            try
            {
                GameWorld world = go.AddComponent<GameWorld>();
                var anchor = new AnchorData { anchorId = 7, tileIndex = 23, x = 0.4f, y = 0.6f };
                world.anchors[7] = anchor;

                Assert.IsFalse(world.TryCreateIndependentEstate(ProductionEstateKind.Farm, 8,
                    "无锚点农场", out _, out string missingReason));
                StringAssert.Contains("真实锚点", missingReason);
                Assert.AreEqual(0, world.settlements.Count);

                Assert.IsTrue(world.TryCreateIndependentEstate(ProductionEstateKind.Farm, 7,
                    "南河农场", out SettlementData farm, out _));
                Assert.AreSame(anchor, farm.anchor);
                Assert.AreEqual(23, farm.tileIndex);
                Assert.AreSame(farm, world.settlements[7]);
                Assert.IsFalse(world.TryCreateIndependentEstate(ProductionEstateKind.Manor, 7,
                    "重复庄园", out _, out string duplicateReason));
                StringAssert.Contains("已经存在聚落", duplicateReason);
                Assert.AreEqual(1, world.settlements.Count);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
