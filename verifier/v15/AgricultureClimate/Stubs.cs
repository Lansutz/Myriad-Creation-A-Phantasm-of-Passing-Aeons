using System;
using System.Collections.Generic;
using MyriadCreation.Core.Enums;

namespace UnityEngine
{
    public static class Mathf
    {
        public static float Abs(float value) => Math.Abs(value);
        public static int Abs(int value) => Math.Abs(value);
        public static float Acos(float value) => (float)Math.Acos(value);
        public static float Clamp(float value, float min, float max) => Math.Min(max, Math.Max(min, value));
        public static int Clamp(int value, int min, int max) => Math.Min(max, Math.Max(min, value));
        public static float Clamp01(float value) => Clamp(value, 0f, 1f);
        public static float Cos(float value) => (float)Math.Cos(value);
        public static float Exp(float value) => (float)Math.Exp(value);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static float Pow(float value, float power) => (float)Math.Pow(value, power);
        public static float Repeat(float t, float length) => t - (float)Math.Floor(t / length) * length;
        public static float Sign(float value) => Math.Sign(value);
        public static float Sin(float value) => (float)Math.Sin(value);
        public static float Sqrt(float value) => (float)Math.Sqrt(value);
        public static float Tan(float value) => (float)Math.Tan(value);
    }

    public static class Debug
    {
        public static void Log(object message) { }
    }

    public struct Color
    {
        public float r, g, b, a;
        public static Color gray => new Color { r = 0.5f, g = 0.5f, b = 0.5f, a = 1f };
    }

    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string value, out Color color)
        {
            color = Color.gray;
            return false;
        }
    }
}

namespace MyriadCreation.Core.Data
{
    public sealed class WorldConfig
    {
        public float planetMaxLat = 90f;
    }

    public sealed class PopulationBlock
    {
        public float count;
        public GameEnums.SocialClass socialClass;
    }

    public struct TileData
    {
        public int tileIndex;
        public int provinceId;
        public int ownerRealmId;
        public int occupyingRealmId;
        public bool exists;
        public bool isRiver;
        public float elevation01;
        public float slopeDegree;
        public float movementCost;
        public bool passable;
        public bool isLand;
        public bool isCoast;
        public float waterAdjacentWeight;
        public float annualTemp;
        public float diurnalTempRange;
        public float annualPrecipMm;
        public float airHumidityPct;
        public float soilHumidityPct;
        public float accumulatedTemp;
        public float frostFreeDays;
        public GameEnums.ClimateZone climateZone;
        public GameEnums.BiomeType biome;
        public float fertility;
        public float npp;
        public bool nppInitialized;
        public float development;
        public List<PopulationBlock> populationBlocks;
        public float vegetation;
        public float wildlife;
    }
}

namespace MyriadCreation.World.Terrain
{
    public sealed class SeaLandGenerator
    {
        public int FullCalls { get; private set; }
        public int DirtyCalls { get; private set; }
        public void RecalculateAll() => FullCalls++;
        public void RecalculateDirty(HashSet<int> dirty) => DirtyCalls++;
        public IEnumerable<int> GetNeighbourIndices(int tileIndex) => Array.Empty<int>();
    }
}
