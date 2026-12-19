using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Core.Data;
using MyriadCreation.World;
using MyriadCreation.World.Anchor;
using MyriadCreation.World.Settlement;

internal static class Program
{
    private static int _assertions;
    private static int _wiring;

    private static void Assert(bool condition, string message)
    {
        _assertions++;
        if (!condition) throw new InvalidOperationException($"ASSERT {_assertions}: {message}");
    }

    private static SettlementData Settlement() => new SettlementData { settlementName = "测试聚落" };

    private static SettlementBlock District(SettlementData settlement)
    {
        SettlementBlock district = settlement.AddBlock(SettlementBlockKind.District);
        district.districtType = CityDistrictType.Agricultural;
        return district;
    }

    public static int Main()
    {
        var invalid = new WorldRuleSettings
        {
            settlementBuildingLimit = -1,
            settlementFacilityLimit = 99999,
            districtBuildingLimit = 7,
            districtFacilityLimit = 8
        };
        WorldRuleSettings normalized = WorldRuleSettings.NormalizeOrDefault(invalid);
        Assert(normalized.settlementBuildingLimit == 0, "negative building limit clamps to zero");
        Assert(normalized.settlementFacilityLimit == WorldRuleSettings.MaxStructureLimit, "large limit clamps");
        Assert(!ReferenceEquals(invalid, normalized) && invalid.settlementBuildingLimit == -1, "normalization clones");
        Assert(WorldRuleSettings.NormalizeOrDefault(null).districtFacilityLimit
            == WorldRuleSettings.DefaultDistrictFacilityLimit, "legacy missing rules use defaults");

        SettlementData capped = Settlement();
        var oneBuilding = new WorldRuleSettings { settlementBuildingLimit = 1 };
        Assert(SettlementStructureCapacity.AddBlock(capped, SettlementBlockKind.Farm,
            null, oneBuilding, out _) != null, "first building accepted");
        Assert(SettlementStructureCapacity.AddBlock(capped, SettlementBlockKind.Manor,
            null, oneBuilding, out string fullReason) == null, "second building rejected");
        Assert(fullReason.Contains("上限"), "capacity rejection has a real reason");
        oneBuilding.settlementBuildingLimit = 0;
        Assert(capped.GetBlock(SettlementBlockKind.Farm) != null
            && SettlementStructureCapacity.CountBuildings(capped) == 1,
            "lowering limit never deletes existing entities");

        SettlementData districts = Settlement();
        SettlementBlock d1 = District(districts);
        SettlementBlock d2 = District(districts);
        var districtRules = new WorldRuleSettings { districtBuildingLimit = 1 };
        Assert(SettlementStructureCapacity.AddBlock(districts, SettlementBlockKind.Farm,
            d1, districtRules, out _) != null, "first district accepts one building");
        Assert(SettlementStructureCapacity.AddBlock(districts, SettlementBlockKind.Manor,
            d1, districtRules, out _) == null, "same district enforces its cap");
        Assert(SettlementStructureCapacity.AddBlock(districts, SettlementBlockKind.Market,
            d2, districtRules, out _) != null, "other district has an independent cap");
        Assert(SettlementStructureCapacity.CountDistrictBuildings(districts, d1.blockId) == 1
            && SettlementStructureCapacity.CountDistrictBuildings(districts, d2.blockId) == 1
            && SettlementStructureCapacity.CountBuildings(districts) == 2,
            "district nodes are not buildings and are not double counted");

        var facilityRules = new WorldRuleSettings
        {
            settlementBuildingLimit = 10,
            settlementFacilityLimit = 1,
            districtBuildingLimit = 10,
            districtFacilityLimit = 1
        };
        Assert(SettlementStructureCapacity.AddFacility(districts, districts, FacilityType.Farm,
            string.Empty, d1.blockId, facilityRules, out _) != null, "first facility accepted");
        Assert(SettlementStructureCapacity.AddBlock(districts, SettlementBlockKind.Manor,
            d2, facilityRules, out _) != null, "facility cap does not consume building budget");
        Assert(SettlementStructureCapacity.AddFacility(districts, districts, FacilityType.Manor,
            string.Empty, d1.blockId, facilityRules, out _) == null, "facility cap is enforced");

        SettlementData foreignSite = Settlement();
        SettlementBlock foreignParent = foreignSite.AddBlock(SettlementBlockKind.District);
        int districtBuildingCount = SettlementStructureCapacity.CountBuildings(districts);
        Assert(SettlementStructureCapacity.AddBlock(districts, SettlementBlockKind.Farm,
            foreignParent, null, out string foreignReason) == null
            && foreignReason.Contains("不属于当前聚落")
            && SettlementStructureCapacity.CountBuildings(districts) == districtBuildingCount,
            "foreign parent cannot bypass capacity or create an external child");
        SettlementData hostSite = Settlement();
        Assert(SettlementStructureCapacity.AddFacility(hostSite, hostSite, FacilityType.Farm,
            "missing-block", string.Empty, null, out string hostReason) == null
            && hostReason.Contains("宿主建筑不存在")
            && SettlementStructureCapacity.CountFacilities(hostSite) == 0,
            "orphan facility host is rejected without side effects");
        SettlementBlock hostDistrict = District(hostSite);
        SettlementBlock rootFarm = hostSite.AddBlock(SettlementBlockKind.Farm);
        Assert(SettlementStructureCapacity.AddFacility(hostSite, hostSite, FacilityType.Farm,
            rootFarm.blockId, hostDistrict.blockId, null, out string mismatchReason) == null
            && mismatchReason.Contains("区划必须")
            && SettlementStructureCapacity.CountFacilities(hostSite) == 0,
            "facility district must match its host building district");

        SettlementData guildSite = Settlement();
        SettlementBlock guildDistrict = District(guildSite);
        var organizations = new List<OrganizationData>();
        Assert(OrganizationCarrierSystem.TryCreate(organizations, guildSite, OrganizationType.Guild,
            "织工行会", guildDistrict.blockId, null, out OrganizationData guild, out _), "guild created");
        Assert(guild.HasCarrier && guild.isActive, "organization always has a spatial carrier");
        Assert(guildSite.FindBlock(guild.hostBlockId)?.kind == SettlementBlockKind.GuildHall,
            "guild host is a real block");
        Assert(guildSite.facilities.Exists(f => f.facilityId == guild.hostFacilityId
            && f.hostBlockId == guild.hostBlockId && f.districtBlockId == guildDistrict.blockId),
            "guild facility links block and district");
        Assert(ReferenceEquals(guild, OrganizationCarrierSystem.FindByFacility(
            organizations, guild.hostFacilityId)), "organization query resolves by facility");
        OrganizationCarrierSystem.Reconcile(organizations, new[] { guildSite });
        Assert(guild.isActive, "complete carrier reconciles active");
        FacilityData guildFacility = guildSite.facilities.Find(f => f.facilityId == guild.hostFacilityId);
        string stableId = guild.organizationId;
        guildFacility.damageState = FacilityDamageState.Destroyed;
        OrganizationCarrierSystem.Reconcile(organizations, new[] { guildSite });
        Assert(!guild.isActive && guild.organizationId == stableId && guild.HasCarrier,
            "destroyed carrier deactivates without erasing identity");
        guildFacility.damageState = FacilityDamageState.Intact;
        OrganizationCarrierSystem.Reconcile(organizations, new[] { guildSite });
        Assert(guild.isActive, "repaired carrier reactivates");
        OrganizationCarrierSystem.Reconcile(organizations, Array.Empty<SettlementData>());
        Assert(!guild.isActive, "missing settlement cannot leave an active organization");

        SettlementData noOrphans = Settlement();
        var noOrgs = new List<OrganizationData>();
        Assert(!OrganizationCarrierSystem.TryCreate(noOrgs, noOrphans, OrganizationType.Guild,
            "空行会", string.Empty, new WorldRuleSettings { settlementBuildingLimit = 0 },
            out _, out _), "zero capacity rejects organization");
        Assert(noOrgs.Count == 0 && SettlementStructureCapacity.CountBuildings(noOrphans) == 0
            && SettlementStructureCapacity.CountFacilities(noOrphans) == 0,
            "failed organization creation leaves no orphan data or carrier");
        Assert(!OrganizationCarrierSystem.TryCreate(noOrgs, noOrphans, OrganizationType.Association,
            " ", string.Empty, null, out _, out _), "blank organization name rejected");
        Assert(noOrgs.Count == 0, "invalid name has no organization side effect");

        SettlementData production = Settlement();
        SettlementBlock productionDistrict = District(production);
        Assert(ProductionEstateFactory.TryAddToSettlement(production, ProductionEstateKind.Farm,
            productionDistrict.blockId, "河东农场", null, out SettlementBlock farmBlock,
            out FacilityData farmFacility, out _), "embedded farm created");
        Assert(farmBlock.kind == SettlementBlockKind.Farm && farmFacility.facilityType == FacilityType.Farm
            && farmFacility.hostBlockId == farmBlock.blockId
            && farmFacility.districtBlockId == productionDistrict.blockId,
            "embedded farm shares block/facility/district chain");
        Assert(ProductionEstateFactory.TryCreateIndependent(ProductionEstateKind.Manor, 77,
            "北岭庄园", null, out SettlementData manor, out _), "independent manor created");
        Assert(manor.anchorId == 77 && manor.siteClass == "manor"
            && manor.primaryFunction == SettlementFunction.Agricultural
            && manor.GetBlock(SettlementBlockKind.Manor) != null
            && manor.facilities.Count == 1 && manor.facilities[0].facilityType == FacilityType.Manor,
            "independent manor is a real settlement with the same entity chain");
        Assert(!ProductionEstateFactory.TryCreateIndependent(ProductionEstateKind.Farm, -1,
            "无效农场", null, out _, out _), "independent estate requires a valid anchor");

        const int generatedWidth = 12;
        const int generatedHeight = 10;
        var generatedTiles = new TileData[generatedWidth * generatedHeight];
        var generatedProvince = new Province { provinceId = 0, centerTileIndex = 0 };
        for (int i = 0; i < generatedTiles.Length; i++)
        {
            generatedTiles[i] = new TileData
            {
                tileIndex = i, provinceId = 0, exists = true, isLand = true,
                fertility = 0.8f, npp = 0.8f, annualPrecipMm = 700f, annualTemp = 16f
            };
            generatedProvince.memberTiles.Add(i);
        }
        var generated = new AnchorGenerator(generatedTiles, generatedWidth, generatedHeight,
            new Dictionary<int, Province> { [0] = generatedProvince }, 17).Generate();
        int farmCount = 0;
        int manorCount = 0;
        int ordinaryCount = 0;
        var occupiedTiles = new HashSet<int>();
        bool generatedCarriersValid = true;
        bool generatedPopulationValid = true;
        foreach (SettlementData settlement in generated.settlements.Values)
        {
            generatedCarriersValid &= occupiedTiles.Add(settlement.tileIndex)
                && ReferenceEquals(generated.anchors[settlement.anchorId], settlement.anchor);
            if (settlement.siteClass == "farm") farmCount++;
            else if (settlement.siteClass == "manor") manorCount++;
            else ordinaryCount++;
            if (settlement.siteClass != "farm" && settlement.siteClass != "manor") continue;
            generatedCarriersValid &= settlement.facilities.Count == 1
                && settlement.FindBlock(settlement.facilities[0].hostBlockId) != null
                && settlement.economicInitialized;
            generatedPopulationValid &= generatedTiles[settlement.tileIndex].populationBlocks != null
                && generatedTiles[settlement.tileIndex].populationBlocks.Count > 0;
        }
        Assert(generated.settlements.Count == 4 && farmCount == 1 && manorCount == 1 && ordinaryCount == 2,
            "world generation mixes farm, manor and ordinary settlements without adding anchors");
        Assert(generatedCarriersValid, "generated estates keep unique real anchors and complete spatial carriers");
        Assert(generatedPopulationValid, "generated estates use the same tile population seed pipeline");

        FacilityType[] newFacilityTypes =
        {
            FacilityType.AssociationHall, FacilityType.GuildHall, FacilityType.Farm, FacilityType.Manor
        };
        foreach (FacilityType type in newFacilityTypes)
        {
            string key = FacilityKeys.ToFacilityTypeKey(type);
            Assert(FacilityKeys.TryParseFacilityType(key, out FacilityType parsed) && parsed == type,
                "new facility type has a stable save key: " + type);
        }

        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string save = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/SaveSystem.cs");
        Assert(save.Contains("worldRules = WorldRuleSettings.NormalizeOrDefault(world.WorldRules)")
            && save.Contains("world.WorldRules = WorldRuleSettings.NormalizeOrDefault(data.worldRules)"),
            "SaveSystem captures and restores world rules"); _wiring++;
        Assert(save.Contains("organizations = world.Organizations")
            && save.Contains("world.ReconcileOrganizations();"),
            "SaveSystem persists and reconciles organizations"); _wiring++;
        string settings = Read(root, "MyriadCreation/Assets/Scripts/Settings/SettingsModel.cs");
        Assert(!settings.Contains("settlementBuildingLimit") && !settings.Contains("districtFacilityLimit"),
            "application PlayerPrefs model contains no world capacity rules"); _wiring++;
        string panel = Read(root, "MyriadCreation/Assets/UI/Panels/WorldSettingsPanel.cs");
        Assert(panel.Contains("AppServices.GameSession") && panel.Contains("TryUpdateWorldRuleSettings")
            && !panel.Contains("PlayerPrefs.Set") && !panel.Contains("PlayerPrefs.Get"),
            "world settings panel uses session contract and never reads or writes PlayerPrefs"); _wiring++;
        string mapping = Read(root, "MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Settlement/HabitationSiteSaveMapping.cs");
        Assert(mapping.Contains("host_block_id = facility.hostBlockId")
            && mapping.Contains("districtBlockId = savedFacility.district_block_id"),
            "facility carrier IDs round-trip through existing site mapping"); _wiring++;
        string constants = Read(root, "MyriadCreation/Assets/Scripts/Core/MyriadCreation.Core.Constants/GameConstants.cs");
        Assert(constants.Contains("SaveVersion = 19"), "save schema version incremented"); _wiring++;
        string adapter = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/SettlementQueryAdapter.cs");
        Assert(adapter.Contains("FindOrganizationForBlock") && adapter.Contains("organizationName")
            && adapter.Contains("facility.hostBlockId") && adapter.Contains("facility.districtBlockId"),
            "existing settlement drill-down exposes organizations and de-duplicates hosted facilities"); _wiring++;
        string worldEntities = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.SettlementEntities.cs");
        Assert(worldEntities.Contains("anchors.TryGetValue(anchorId, out var anchor)")
            && worldEntities.Contains("settlement.anchor = anchor")
            && worldEntities.Contains("settlements[anchorId] = settlement"),
            "independent estates require a real world anchor and join the existing settlement table"); _wiring++;
        string applicationPanel = Read(root, "MyriadCreation/Assets/UI/Panels/SettingsPanel.cs");
        Assert(applicationPanel.Contains("画面与场景表现") && applicationPanel.Contains("界面与世界信息")
            && applicationPanel.Contains("新游戏与存档") && !applicationPanel.Contains("CreateSection(panel, \"其它\""),
            "application settings use game-specific categories instead of a generic misc bucket"); _wiring++;
        string simulation = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Simulation.cs");
        Assert(simulation.Contains("organizations.reconcile.daily")
            && simulation.Contains("ReconcileOrganizations();"),
            "runtime organization activity follows real carrier state on the daily simulation schedule"); _wiring++;

        Console.WriteLine($"WORLD_RULES_CARRIERS_CORE_CHECK_OK assertions={_assertions} wiring={_wiring}");
        return 0;
    }

    private static string Read(string root, string relative)
    {
        string path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
        Assert(File.Exists(path), "required source exists: " + relative);
        return File.ReadAllText(path);
    }
}
