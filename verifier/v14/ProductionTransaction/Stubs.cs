using System;
using System.Collections.Generic;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Content.Modding;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.State;
using MyriadCreation.World.Settlement;

namespace UnityEngine
{
    public static class Mathf
    {
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));
        public static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));
    }
}

namespace MyriadCreation.Core.Enums
{
    public static class GameEnums
    {
        public enum SocialClass { Royalty, NobilityClergy, MerchantFreeman, Peasant, Slave }
        public enum OceanTier { Land, Coast, Ocean }
    }
}

namespace MyriadCreation.Core.Data
{
    public struct TileData
    {
        public int tileIndex;
        public int regionId;
        public int ownerRealmId;
        public bool exists;
        public bool isLand;
        public bool isRiver;
        public float slopeDegree;
        public float annualPrecipMm;
        public float soilHumidityPct;
        public float fertility;
        public float development;
        public int[] buildingLevels;
        public List<PopulationBlock> populationBlocks;
    }
}

namespace MyriadCreation.Content.Definitions
{
    public struct GoodsDef
    {
        public int goodsId;
        public string goodsName;
        public float baseValue;
        public float weight;
    }
    public enum InnovationField { Craft }
    public enum InnovationUnlockKind { Recipe }
    public sealed class InnovationDef { public InnovationField field; }
}

namespace MyriadCreation.Content.Modding
{
    public sealed class RecipeIngredient
    {
        public int goodsId;
        public float amount;
    }
    public enum RecipeOutputKind { Good }
    public sealed class GoodsRecipe
    {
        public string recipeId = string.Empty;
        public int outputGoodsId;
        public RecipeOutputKind outputKind = RecipeOutputKind.Good;
        public float outputAmount;
        public int requiredInnovation;
        public int requiredBuilding;
        public int priority;
        public bool requiresRiver;
        public List<RecipeIngredient> inputs = new List<RecipeIngredient>();
    }
    public static class RecipeCatalog
    {
        private static readonly Dictionary<int, GoodsRecipe> Recipes = new Dictionary<int, GoodsRecipe>();
        public static void Reset() => Recipes.Clear();
        public static void Register(GoodsRecipe recipe)
        {
            if (string.IsNullOrEmpty(recipe.recipeId)) recipe.recipeId = "good_" + recipe.outputGoodsId;
            Recipes[recipe.outputGoodsId] = recipe;
        }
        public static bool TryGet(int outputGoodsId, out GoodsRecipe recipe) => Recipes.TryGetValue(outputGoodsId, out recipe);
        public static bool TryGet(string recipeId, out GoodsRecipe recipe)
        {
            foreach (GoodsRecipe candidate in Recipes.Values)
                if (candidate.recipeId == recipeId) { recipe = candidate; return true; }
            recipe = null;
            return false;
        }
        public static IReadOnlyList<GoodsRecipe> GetAll() => new List<GoodsRecipe>(Recipes.Values);
        public static bool CanCraft(GoodsRecipe recipe, IReadOnlyDictionary<int, float> inventory)
        {
            if (recipe?.inputs == null || recipe.inputs.Count == 0 || inventory == null) return false;
            foreach (RecipeIngredient input in recipe.inputs)
                if (inventory.GetValueOrDefault(input.goodsId, 0f) + 0.0001f < input.amount) return false;
            return true;
        }
    }
    public static class DynamicGoodsRegistry
    {
        public static bool TryGetRecipe(int outputGoodsId, out GoodsRecipe recipe) { recipe = null; return false; }
    }
}

namespace MyriadCreation.Simulation.Economy { internal static class NamespaceAnchor { } }

namespace MyriadCreation.Simulation.State
{
    public sealed class TradeRoute { }
    public sealed class InnovationTree
    {
        private readonly HashSet<int> _owned = new HashSet<int>();
        public void Grant(int innovationId) => _owned.Add(innovationId);
        public bool HasInnovation(int realmId, int innovationId) => _owned.Contains(innovationId);
        public bool IsUnlockGranted(int realmId, InnovationUnlockKind kind, int id) => true;
        public bool IsUnlockGranted(int realmId, InnovationUnlockKind kind, string key) => true;
        public InnovationDef GetInnovation(int id) => new InnovationDef();
        public void AddPractice(int realmId, InnovationField field, float amount) { }
    }
}

namespace MyriadCreation.World.Settlement
{
    public sealed class SettlementBlock { }
    public static class DerivedEconomicProperties
    {
        public static float Scarcity(float supply, float demand, float otherSupply) => 0f;
    }
    public sealed class SettlementData
    {
        public int tileIndex;
        public float population;
        public bool IsRuined;
        public bool hasMarket;
        public SettlementMarket market;
        public float tradePower;
        public bool isCapital;
        public bool isPort;
        public SettlementFunction primaryFunction;
        public SiteMode siteMode = SiteMode.SedentarySettlement;
        public SettlementMarket GetOrCreateMarket(Func<SettlementBlock, float> storageCapacity = null)
        {
            if (market == null) market = new SettlementMarket(100f);
            return market;
        }
    }
}

namespace MyriadCreation.Simulation.WorldState
{
    public sealed class GameWorld
    {
        public TileData[] tiles = Array.Empty<TileData>();
        public Dictionary<int, TradeCenter> tradeCenters = new Dictionary<int, TradeCenter>();
        public Dictionary<int, GoodsDef> goodsDefs = new Dictionary<int, GoodsDef>();
        public InnovationTree Innovations = new InnovationTree();
        public MyriadCreation.Simulation.Systems.BuildingSystem Buildings = new MyriadCreation.Simulation.Systems.BuildingSystem();
        private readonly MyriadCreation.Simulation.Systems.EconomyManager _economy = new MyriadCreation.Simulation.Systems.EconomyManager();
        public MyriadCreation.Simulation.Systems.EconomyManager GetEconomyManager() => _economy;
    }
}

namespace MyriadCreation.Simulation.Systems
{
    public sealed class ActiveBuilding
    {
        public int buildingId;
        public bool isComplete;
    }
    public sealed class BuildingSystem
    {
        public readonly Dictionary<int, List<ActiveBuilding>> ByTile = new Dictionary<int, List<ActiveBuilding>>();
        public static bool CanSupportWaterMill(TileData tile) => tile.exists && tile.isLand && tile.isRiver;
        public List<ActiveBuilding> GetBuildingsAtTile(int tileIndex)
            => ByTile.TryGetValue(tileIndex, out List<ActiveBuilding> buildings)
                ? buildings : new List<ActiveBuilding>();
    }
    public sealed class EconomyManager
    {
        public float ResolveSettlementStorageCapacity(SettlementBlock host) => 0f;
    }
    public static class StateFormationSystem
    {
        public static float AvailableFood;
        public static float EdibleStock(MyriadCreation.Simulation.WorldState.GameWorld world, int regionId) => AvailableFood;
    }
    public static class SettlementPopulationSystem
    {
        public static void Recompute(MyriadCreation.Simulation.WorldState.GameWorld world, SettlementData settlement)
            => settlement.population = PopulationLedger.Total(world.tiles[settlement.tileIndex]);
    }
    public static class SettlementEvolutionSystem
    {
        public const float NonFarmShareForCity = 0.12f;
        public const float CityTradePowerThreshold = 60f;
        public const float LocalSpecializationPerPersonDay = 0.0005f;
        public const int CITY_SURPLUS_DAYS = 180;
        internal const float PersonFoodPerDay = 0.01f;
    }
}
