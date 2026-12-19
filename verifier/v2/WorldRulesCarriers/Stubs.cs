using System;
using System.Collections.Generic;
using MyriadCreation.Core.Enums;
using MyriadCreation.World.Anchor;

namespace MyriadCreation.World.Settlement
{
    public class HabitationSite
    {
        public string siteId = Guid.NewGuid().ToString("D");
        public List<FacilityData> facilities = new List<FacilityData>();
    }

    public sealed class SettlementBlock
    {
        public string blockId = Guid.NewGuid().ToString("D");
        public string displayName = string.Empty;
        public SettlementBlockKind kind;
        public SettlementBlockSubtype subtype;
        public CityDistrictType districtType;
        public bool enabled = true;
        public bool hasSpatialData;
        public int level = 1;
        public List<SettlementBlock> children = new List<SettlementBlock>();

        public SettlementBlock() { }
        public SettlementBlock(SettlementBlockKind kind, int level = 1,
            SettlementBlockSubtype subtype = SettlementBlockSubtype.None)
        {
            this.kind = kind;
            this.level = level;
            this.subtype = subtype;
        }
    }

    public enum CityDistrictType
    {
        None,
        Agricultural,
        Commercial,
        Artisanal
    }

    public sealed class SettlementData : HabitationSite
    {
        public List<SettlementBlock> blocks = new List<SettlementBlock>();
        public bool IsRuined;
        public SiteMode siteMode;
        public int anchorId = -1;
        public string siteClass = string.Empty;
        public string settlementName = string.Empty;
        public SettlementForm settlementForm;
        public SettlementLevel settlementLevel;
        public SettlementFunction primaryFunction;
        public SettlementFunction secondaryFunctions;
        public EconomicSector primarySector;
        public AnchorData anchor;
        public bool isCoastal;
        public bool isPort;
        public bool hasMarket;
        public bool economicInitialized;
        public float development;
        public float tradePower;
        public float fortification;
        public float constructionProgress;
        public float settlementStability;
        public int constructionTier;
        public int garrison;
        public int tileIndex => anchor?.tileIndex ?? -1;

        public void InitializeModeData(SiteMode mode) { }
        public void EnsureBlocksFromLegacy() { }
        public void SetLegacyCategoryFromSiteMode() { }

        public SettlementBlock AddBlock(SettlementBlockKind kind, SettlementBlock parent = null,
            int level = 1, SettlementBlockSubtype subtype = SettlementBlockSubtype.None,
            int buildingDefId = -1, string builderName = null, int builderCharacterId = -1)
        {
            var block = new SettlementBlock(kind, level, subtype) { displayName = builderName ?? string.Empty };
            if (parent == null) blocks.Add(block);
            else parent.children.Add(block);
            return block;
        }

        public SettlementBlock FindBlock(string id)
        {
            foreach (SettlementBlock block in blocks)
            {
                SettlementBlock found = Find(block, id);
                if (found != null) return found;
            }
            return null;
        }

        public SettlementBlock GetBlock(SettlementBlockKind kind)
        {
            foreach (SettlementBlock block in blocks)
            {
                SettlementBlock found = Find(block, kind);
                if (found != null) return found;
            }
            return null;
        }

        private static SettlementBlock Find(SettlementBlock block, string id)
        {
            if (block == null) return null;
            if (block.blockId == id) return block;
            foreach (SettlementBlock child in block.children)
            {
                SettlementBlock found = Find(child, id);
                if (found != null) return found;
            }
            return null;
        }

        private static SettlementBlock Find(SettlementBlock block, SettlementBlockKind kind)
        {
            if (block == null) return null;
            if (block.kind == kind) return block;
            foreach (SettlementBlock child in block.children)
            {
                SettlementBlock found = Find(child, kind);
                if (found != null) return found;
            }
            return null;
        }
    }
}


namespace MyriadCreation.World.Settlement
{
    public static class SettlementTypologySystem
    {
        public static void DeriveInitialType(SettlementData settlement, Core.Data.TileData tile,
            int width, int height) { }
    }

    public static class EconomicCompositionSystem
    {
        public static void InitializeComposition(SettlementData settlement, Core.Data.TileData tile)
        {
            if (settlement != null) settlement.economicInitialized = true;
        }
    }
}

namespace MyriadCreation.Core.Enums
{
    public static class GameEnums
    {
        public enum SocialClass { Peasant }
    }
}

namespace MyriadCreation.Core.Data
{
    public sealed class PopulationBlock
    {
        public float count;
        public int raceId;
        public int cultureId;
        public int faithId;
        public GameEnums.SocialClass socialClass;
        public float satisfaction;
    }

    public struct TileData
    {
        public int tileIndex;
        public int provinceId;
        public bool exists;
        public bool isLand;
        public float slopeDegree;
        public bool isRiver;
        public bool isCoast;
        public float fertility;
        public float npp;
        public float development;
        public float elevation01;
        public float annualPrecipMm;
        public float soilHumidityPct;
        public float annualTemp;
        public System.Collections.Generic.List<PopulationBlock> populationBlocks;
    }
}

namespace UnityEngine
{
    public static class Mathf
    {
        public static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
        public static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Min(float a, float b) => a < b ? a : b;
    }
}
