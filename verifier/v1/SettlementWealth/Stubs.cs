using System;

namespace UnityEngine
{
    public static class Mathf
    {
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
        public static int FloorToInt(float value) => (int)Math.Floor(value);
    }
    public static class Debug
    {
        public static void Log(object message) { }
    }
}

namespace MyriadCreation.Core.Enums
{
    public enum SettlementLevel { LevelI, LevelII, LevelIII, LevelIV, LevelV }
    public enum SiteMode { SedentarySettlement, FortifiedOutpost, TemporaryEncampment }
    public enum SettlementForm { Village, City }
    public enum CityForm { WalledTown, CitadelCity, Irregular, MountainCity, Square, Circular, StarCity }
    public enum EvolutionStage { Stable, Transformed }
    public enum CityFocus { Balanced, Defense, Hub, Trade, Administrative, Religious, Cultural, Mining }
    public enum BottleneckType { None, StraitCrossing, MountainPass, CanyonPass, RiverFording, DesertCorridor }
    public enum PortTier { None, Anchorage, RiverPort, IntermediatePort, DeepWaterPort }
    [Flags]
    public enum SettlementFunction { None = 0, Agricultural = 1, Military = 2, Crossing = 4, Commercial = 8, Administrative = 16, Mining = 32 }
    public static class GameEnums { public enum OceanTier { Inland, Coast, Ocean } }
}

namespace MyriadCreation.Core.Data
{
    using MyriadCreation.Core.Enums;
    public struct TileData
    {
        public int tileIndex;
        public bool isCoast;
        public GameEnums.OceanTier oceanTier;
        public float elevation01;
        public bool isLand;
        public float slopeDegree;
        public bool isRiver;
        public float annualPrecipMm;
        public float soilHumidityPct;
    }
}

namespace MyriadCreation.World.Hydrology
{
    using MyriadCreation.Core.Data;
    public static class RiverNavigability { public static bool IsNavigable(TileData tile) => true; }
}

namespace MyriadCreation.World.Settlement
{
    using MyriadCreation.Core.Data;
    using MyriadCreation.Core.Enums;

    public enum UpgradePath { NaturalGrowth, PlannedCity, FortressGrowth, CastleGrowth, PortDevelopment }
    public static class FortificationLevels { public const int None = 0; public const int Palisade = 1; public const int EarthenRampart = 2; }
    public static class SiteModeKeys { public static string ToKey(SiteMode mode) => mode.ToString(); }

    public sealed class SettlementData
    {
        public BottleneckType bottleneckType;
        public PortTier portTier;
        public SettlementFunction primaryFunction;
        public SettlementForm settlementForm;
        public CityForm cityForm;
        public SiteMode siteMode;
        public UpgradePath upgradePath;
        public SettlementLevel settlementLevel;
        public EvolutionStage evolutionStage;
        public int fortificationLevel;
        public float constructionProgress;
        public int constructionTier;
        public CityFocus cityFocus;
        public float population;
        public float wealth;
        public bool isCapital;
        public bool hasTemple;
        public bool hasUniversity;
        public string settlementName = "Test";
        public void SetLegacyCategoryFromSiteMode() { }
        public void InitializeModeData(SiteMode mode) { }
        public int GetEffectiveFortificationLevel() => fortificationLevel;
        public void RecalculateFortificationLevelFromBlocks() { }
    }

    public static class SettlementEvolutionTree
    {
        public static SettlementLevel GetMaxLevel(UpgradePath path) => SettlementLevel.LevelV;
        public static UpgradePath DeriveEvolutionPath(TileData tile, SettlementData settlement) => UpgradePath.NaturalGrowth;
        public static string GetStageName(SettlementData settlement) => settlement.settlementLevel.ToString();
    }
}
