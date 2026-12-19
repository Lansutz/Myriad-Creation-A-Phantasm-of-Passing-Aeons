using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public sealed class SerializeField : Attribute { }
    public static class Mathf
    {
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));
        public static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }
        public static bool Approximately(float a, float b) => Math.Abs(a - b) <= 1e-6f;
        public static int RoundToInt(float value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }
    public static class Debug
    {
        public static void Log(object message) { }
    }
}

namespace MyriadCreation.Core.Enums
{
    public static class GameEnums
    {
        public enum SocialClass { Peasant, Slave, Other }
        public enum BiomeType
        {
            BorealForest, DeciduousForest, EvergreenForest, MonsoonForest, TropicalRainforest,
            TropicalMonsoon, TropicalSeasonalForest, TemperateMixedForest, CloudForest, Mangrove,
            TemperateGrassland, Savanna, Parkland, HotDesert, InlandDesert, ColdDesert,
            CoastalDesert, SemiAridShrubland, SaltDesert, WetMarshPlain, Swamp, PlateauMarsh,
            TundraWetland, Tundra, IceSheet, MountainGlacier, PermafrostPlateau, Generic
        }
    }
    public enum SiteMode { TemporaryEncampment, FortifiedOutpost, SedentarySettlement }
    public enum CampType { Temporary = 0, Military = 1, Bandit = 2, Nomad = 3, Refugee = 4, Forager = 5, Custom = 99 }
    public enum CampMobility { Pitched, Packed, Moving }
}

namespace MyriadCreation.Core.Data
{
    using MyriadCreation.Core.Enums;
    public sealed class PopulationBlock
    {
        public float count;
        public GameEnums.SocialClass socialClass;
    }
    public struct TileData
    {
        public bool exists;
        public bool isLand;
        public int tileIndex;
        public List<PopulationBlock> populationBlocks;
        public float fertility;
        public float npp;
        public bool nppInitialized;
        public float development;
        public bool isRiver;
        public bool isCoast;
        public float vegetation;
        public float wildlife;
        public float fishStock;
        public float livestock;
        public float annualTemp;
        public float annualPrecipMm;
        public float soilHumidityPct;
        public float elevation01;
        public float slopeDegree;
        public float stability;
        public float order;
        public GameEnums.BiomeType biome;
    }
}

namespace MyriadCreation.Content.Definitions
{
    public static class EcologySpeciesCatalog
    {
        public static float HuntYieldFactor(string habitat) => 1f;
        public static float CarryingFactor(string habitat, string species) => 1f;
    }
}

namespace MyriadCreation.World.Biome
{
    using MyriadCreation.Core.Enums;
    public static class HoldridgeBiomeClassifier
    {
        public static float CalculateFertility(float temp, float rain, float elevation, float slope, GameEnums.BiomeType biome) => 1f;
    }
}

namespace MyriadCreation.World.Anchor
{
    public sealed class AnchorData { }
}

namespace MyriadCreation.World.Settlement
{
    using MyriadCreation.Core.Enums;
    public sealed class TemporaryEncampmentData { public string encampmentKind; }
    public sealed class FortifiedOutpostData { public string purpose; }
    public class HabitationSite
    {
        public string siteName = string.Empty;
        public float population;
        public SiteMode siteMode;
        public TemporaryEncampmentData temporaryEncampmentData;
        public FortifiedOutpostData fortifiedOutpostData;
        public void InitializeModeData(SiteMode mode)
        {
            if (mode == SiteMode.TemporaryEncampment) temporaryEncampmentData ??= new TemporaryEncampmentData();
            if (mode == SiteMode.FortifiedOutpost) fortifiedOutpostData ??= new FortifiedOutpostData();
        }
    }
}

namespace MyriadCreation.Simulation.WorldState
{
    using MyriadCreation.Core.Data;
    public sealed class GameWorld { public TileData[] tiles; }
}
