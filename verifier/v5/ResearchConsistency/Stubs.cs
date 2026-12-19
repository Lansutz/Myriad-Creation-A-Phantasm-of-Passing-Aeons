using System;
using System.Collections.Generic;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Data;
using MyriadCreation.Simulation.State;

namespace UnityEngine
{
    public class Object { }
    public static class Mathf
    {
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
    }
    public static class Debug
    {
        public static void Log(object message) { }
        public static void LogWarning(object message) { }
    }
}

namespace MyriadCreation.Core
{
    public static class Localization
    {
        public static bool Has(string key) => false;
        public static string Get(string key) => key;
    }
}

namespace MyriadCreation.Core.Data
{
    public struct TileData
    {
        public bool exists;
        public int ownerRealmId;
        public float development;
        public List<TileResource> resources;
    }
    public sealed class TileResource
    {
        public int goodsId;
        public bool discovered;
        public bool developed;
        public float EffectiveOutput;
    }
}

namespace MyriadCreation.Content.Definitions
{
    public sealed class EquipmentDef
    {
        public int equipmentId;
        public int requiredInnovation;
        public InnovationPrerequisiteNode requiredInnovationTree;
    }
    public struct GoodsDef
    {
        public string goodsName;
    }
}

namespace MyriadCreation.Content.Modding
{
    public static class GoodsPropertyCatalog
    {
        public static bool TryGetValue(int goodsId, string propertyId, out float value)
        {
            value = 0f;
            return false;
        }
    }
    public sealed class InnovationResolver
    {
        public List<InnovationDef> All { get; } = new List<InnovationDef>();
    }
    public static class ContentResolvers
    {
        public static readonly InnovationResolver Innovations = new InnovationResolver();
    }
}

namespace MyriadCreation.Simulation.ContentHost
{
    public static class ContentRegistry
    {
        public static bool IsInitialized => true;
    }
}

namespace MyriadCreation.Simulation.Culture
{
    public sealed class CultureData
    {
        public int cultureId;
        public List<string> innovationAffinities = new List<string>();
        public bool HasInnovationAffinity(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            foreach (string affinity in innovationAffinities)
                if (string.Equals(affinity, value, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}

namespace MyriadCreation.Simulation.WorldState
{
    public sealed class GameWorld : UnityEngine.Object
    {
        public TileData[] tiles;
        public Dictionary<int, GoodsDef> goodsDefs = new Dictionary<int, GoodsDef>();
    }
}

namespace MyriadCreation.Simulation.State
{
    public sealed class RealmData
    {
        public int realmId;
        public int primaryCultureId = -1;
    }
}

namespace MyriadCreation.Simulation.AI
{
    public sealed class AIManager
    {
        public float GetResearchRate(int realmId, RealmData realm, TileData[] tiles) => 0.5f;
    }
}
