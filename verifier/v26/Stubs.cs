using System;
using System.Collections.Generic;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.Units;
using MyriadCreation.World.Settlement;

namespace UnityEngine
{
    public static class Mathf
    {
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
        public static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
        public static float Clamp01(float value) => Clamp(value, 0f, 1f);
        public static float Abs(float value) => Math.Abs(value);
        public static int Abs(int value) => Math.Abs(value);
        public static int RoundToInt(float value) => (int)Math.Round(value);
        public static bool Approximately(float a, float b) => Math.Abs(a - b) < 0.00001f;
        public static float Pow(float value, float power) => (float)Math.Pow(value, power);
        public static float Exp(float value) => (float)Math.Exp(value);
        public static float Sqrt(float value) => (float)Math.Sqrt(value);
    }
    public class Object
    {
        public static bool operator ==(Object left, Object right) => ReferenceEquals(left, right);
        public static bool operator !=(Object left, Object right) => !ReferenceEquals(left, right);
        public override bool Equals(object other) => ReferenceEquals(this, other);
        public override int GetHashCode() => base.GetHashCode();
    }
    public static class Debug
    {
        public static void Log(object message) { }
        public static void LogWarning(object message) { }
    }
    public static class JsonUtility
    {
        public static T FromJson<T>(string json)
            => System.Text.Json.JsonSerializer.Deserialize<T>(json,
                new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
    }
}

namespace MyriadCreation.Core.Enums
{
    public static class GameEnums
    {
        public enum KoppenClimate { Af = 0, EF = 30 }
        public enum RoadLevel { None = 0, DirtRoad = 1, OfficialRoad = 2, ImperialHighway = 3 }
        public enum OceanTier { None = 0, Land = 1, Coast = 2, NearSea = 3, MidSea = 4, FarSea = 5, DeepSea = 6 }
        public enum GoodsCategory
        {
            Other, Food, Crop, Livestock, MetalOre, Metal, Gem, Stone,
            Equipment, Ceramic, Cloth, Leather, Glass, Luxury
        }
        public enum CurrencyStage { Barter, Bullion, MintedCoin, PaperMoney }
        public enum SocialClass { Royalty, NobilityClergy, MerchantFreeman, Peasant, Slave }
    }
}

namespace MyriadCreation.Core.Data
{
    public sealed class PopulationBlock { public float count; public GameEnums.SocialClass socialClass; }
    public static class PopulationLedger
    {
        public static float TotalAt(TileData[] tiles, int tileIndex)
        {
            if (tiles == null || tileIndex < 0 || tileIndex >= tiles.Length) return 0f;
            return MyriadCreation.Simulation.Systems.PopulationLedger.Total(tiles[tileIndex]);
        }
    }
    public sealed class TileResource
    {
        public int goodsId;
        public bool discovered;
        public bool developed;
        public bool IsDepleted;
        public float EffectiveOutput;
    }
    public struct TileData
    {
        public int regionId;
        public int ownerRealmId;
        public bool exists;
        public bool isLand;
        public bool isRiver;
        public bool isCoast;
        public bool passable;
        public float elevation01;
        public float slopeDegree;
        public int riverStreamOrder;
        public float riverWidthMeters;
        public float riverDepthMeters;
        public float annualPrecipMm;
        public float soilHumidityPct;
        public GameEnums.OceanTier oceanTier;
        public float movementCost;
        public bool hasBarrier;
        public int barrierOwnerRealmId;
        public float barrierStrength;
        public bool isGate;
        public int nearbyFortId;
        public int fortInfluenceLevel;
        public float fertility;
        public float npp;
        public bool nppInitialized;
        public float development;
        public float stability;
        public float order;
        public int[] buildingLevels;
        public GameEnums.RoadLevel roadLevel;
        public List<PopulationBlock> populationBlocks;
        public List<TileResource> resources;
        public bool isLake;
        public float currentTemp;
        public float snowCover01;
        public float iceCover01;
        public bool waterFrozen;
        public bool seasonalStateInitialized;
        public int plateId;
        public bool plateBoundary;
        public float seasonalPrecipMm;
        public float seasonalAridityIndex;
        public float aridityIndex;
        public float growingSeasonDays;
        public GameEnums.KoppenClimate koppenClimate;
        public bool seasonalClimateInitialized;

    }
}

namespace MyriadCreation.Content.Definitions
{
    public struct GoodsDef
    {
        public int goodsId;
        public string goodsName;
        public GameEnums.GoodsCategory category;
        public float baseValue;
        public float weight;
        public bool hasShelfLife;
        public float shelfLifeDays;
        public float spoilagePerDay;
        public bool edible;
        public float nutrition;
    }
    public struct UnitDef { public float cargoCapacity; public float speed; }
    public enum InnovationField { Agriculture, Mining, Construction }
    public enum InnovationUnlockKind { Building, Recipe }
    public sealed class InnovationDef { public InnovationField field; }
}

namespace MyriadCreation.Simulation.Economy
{
    public static class DynamicGoodsRegistry
    {
        public static bool TryGetRecipe(int outputGoodsId, out GoodsRecipe recipe) { recipe = null; return false; }
    }
}

namespace MyriadCreation.World.Settlement
{
    public class HabitationSite { public List<FacilityData> facilities = new List<FacilityData>(); }
    public enum CityDistrictType { None, Agricultural, Commercial, Artisanal }
    public sealed class SettlementBlock
    {
        public string blockId = Guid.NewGuid().ToString("D");
        public string displayName = string.Empty;
        public int builderCharacterId = -1;
        public SettlementBlockKind kind;
        public SettlementBlockSubtype subtype;
        public CityDistrictType districtType;
        public bool enabled = true;
        public int level = 1;
        public int buildingDefId = -1;
        public List<SettlementBlock> children = new List<SettlementBlock>();
        public SettlementBlock() { }
        public SettlementBlock(SettlementBlockKind kind, int level = 1,
            SettlementBlockSubtype subtype = SettlementBlockSubtype.None)
        { this.kind = kind; this.level = level; this.subtype = subtype; }
    }
    public sealed class SettlementMarket
    {
        public readonly Dictionary<int, float> inventory = new Dictionary<int, float>();
        public float capacity;
        public SettlementMarket(float capacity) { this.capacity = capacity; }
        public float TotalStock()
        {
            float total = 0f;
            foreach (KeyValuePair<int, float> pair in inventory) total += pair.Value;
            return total;
        }
        public float GetStock(int goodsId) => inventory.GetValueOrDefault(goodsId, 0f);
        public bool AddStock(int goodsId, float amount)
        {
            if (goodsId < 0 || amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount)) return false;
            float resulting = TotalStock() + amount;
            if (float.IsNaN(resulting) || float.IsInfinity(resulting) || resulting > capacity + 0.0001f) return false;
            inventory[goodsId] = GetStock(goodsId) + amount;
            return true;
        }
        public bool TryTake(int goodsId, float amount)
        {
            float stock = GetStock(goodsId);
            if (goodsId < 0 || amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount)
                || float.IsNaN(stock) || float.IsInfinity(stock) || stock < 0f || stock + 0.0001f < amount) return false;
            inventory[goodsId] = stock - amount;
            return true;
        }
    }
    public sealed class SettlementData : HabitationSite
    {
        public int tileIndex;
        public int anchorId;
        public int settlementLevel;
        public SiteMode siteMode;
        public bool IsRuined;
        public float wealth;
        public float population;
        public float development;
        public float tradePower;
        public bool hasMarket;
        public SettlementMarket market;
        public List<SettlementBlock> blocks = new List<SettlementBlock>();
        public SettlementMarket GetOrCreateMarket(Func<SettlementBlock, float> storageCapacity = null)
        {
            if (market == null) market = new SettlementMarket(SettlementEconomy.GetWarehouseCapacity(this, storageCapacity));
            else if (storageCapacity != null) market.capacity = SettlementEconomy.GetWarehouseCapacity(this, storageCapacity);
            return market;
        }
        public SettlementBlock AddBlock(SettlementBlockKind kind, SettlementBlock parent = null,
            int level = 1, SettlementBlockSubtype subtype = SettlementBlockSubtype.None,
            int buildingDefId = -1, string builderName = null, int builderCharacterId = -1)
        {
            var block = new SettlementBlock(kind, level, subtype)
            { buildingDefId = buildingDefId, builderCharacterId = builderCharacterId, displayName = builderName ?? string.Empty };
            if (parent == null) blocks.Add(block); else parent.children.Add(block);
            return block;
        }
        public SettlementBlock FindBlock(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (SettlementBlock block in blocks)
            {
                SettlementBlock found = Find(block, id);
                if (found != null) return found;
            }
            return null;
        }
        public SettlementBlock GetBlock(SettlementBlockKind kind, bool includeDescendants = true)
        {
            foreach (SettlementBlock block in blocks)
            {
                SettlementBlock found = FindKind(block, kind, includeDescendants);
                if (found != null) return found;
            }
            return null;
        }
        public List<SettlementBlock> GetBlocks(SettlementBlockKind kind)
        {
            var result = new List<SettlementBlock>();
            foreach (SettlementBlock block in blocks) Collect(block, kind, result);
            return result;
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
        private static SettlementBlock FindKind(SettlementBlock block, SettlementBlockKind kind, bool descendants)
        {
            if (block == null) return null;
            if (block.kind == kind) return block;
            if (!descendants) return null;
            foreach (SettlementBlock child in block.children)
            {
                SettlementBlock found = FindKind(child, kind, true);
                if (found != null) return found;
            }
            return null;
        }
        private static void Collect(SettlementBlock block, SettlementBlockKind kind, List<SettlementBlock> result)
        {
            if (block == null) return;
            if (block.kind == kind) result.Add(block);
            foreach (SettlementBlock child in block.children) Collect(child, kind, result);
        }
    }
}

namespace MyriadCreation.Core.Events
{
    public sealed class PracticeRecordedEvent
    {
        public PracticeRecordedEvent(int characterId, int innovationId, float amount) { }
    }
    public sealed class SimulationEventBus { public void Publish(PracticeRecordedEvent value) { } }
}

namespace MyriadCreation.Simulation.State
{
    public class InnovationTree
    {
        private readonly Dictionary<int, HashSet<int>> _owned = new Dictionary<int, HashSet<int>>();
        public void GrantForCheck(int innovationId, int realmId = 1)
        {
            if (!_owned.TryGetValue(realmId, out HashSet<int> owned))
                _owned[realmId] = owned = new HashSet<int>();
            owned.Add(innovationId);
        }
        public bool HasInnovation(int realmId, int innovationId)
            => _owned.TryGetValue(realmId, out HashSet<int> owned) && owned.Contains(innovationId);
        public bool IsUnlockGranted(int realmId, InnovationUnlockKind kind, int id) => true;
        public bool IsUnlockGranted(int realmId, InnovationUnlockKind kind, string key) => true;
        public bool IsUnlockReferenced(InnovationUnlockKind kind, int id) => false;
        public void AddPractice(int realmId, InnovationField field, float amount) { }
        public InnovationDef GetInnovation(int id) => null;
    }
    public class CurrencySystemState { }
    public sealed class CharacterData { public bool isAlive = true; public int currentTile; public int characterId; }
    public sealed class CharacterManager
    {
        private readonly Dictionary<int, CharacterData> _characters = new Dictionary<int, CharacterData>();
        public void Add(int id, CharacterData character) => _characters[id] = character;
        public CharacterData GetCharacter(int id) => _characters.GetValueOrDefault(id);
    }
    public sealed class AdminDivision
    {
        public int holderCharacterId = -1;
        public int level = 2;
        public List<int> tiles = new List<int>();
    }
    public class RealmData
    {
        public int realmId;
        public float treasury = 1000f;
        public TaxSystem taxSystem = new TaxSystem();
        public CurrencySystem currencySystem = new CurrencySystem();
        public MyriadCreation.Simulation.Laws.LawComposition laws;
        public List<AdminDivision> adminDivisions = new List<AdminDivision>();
        public HashSet<int> coreTiles = new HashSet<int>();
        public int GetSupremeRulerId() => -1;
    }
}

namespace MyriadCreation.Simulation.Systems
{
    public static class PopulationLedger
    {
        public static float Total(TileData tile)
        {
            float total = 0f;
            if (tile.populationBlocks == null) return total;
            foreach (PopulationBlock block in tile.populationBlocks) total += block.count;
            return total;
        }
    }
    public static class EcosystemSystem
    {
        public static float Harvest(ref TileData tile, float days) => 0f;
        public static float HarvestFish(ref TileData tile, float days) => 0f;
    }
}

namespace MyriadCreation.Simulation.Laws
{
    public sealed class LawSelection { public int primary = -1; }
    public sealed class LawComposition
    {
        public LawSelection localSuccession;
        public LawSelection nationalTax;
        public LawSelection localTax;
        public LawSelection militaryOrganization;
    }
}

namespace MyriadCreation.Simulation.Units
{
    public sealed class TransportUnit
    {
        public readonly List<PackAnimalKind> animals = new List<PackAnimalKind>();
        public readonly List<CartKind> carts = new List<CartKind>();
        public UnitFunding funding;
        private readonly Dictionary<int, float> _cargo = new Dictionary<int, float>();
        public void AddCargo(int goodsId, float amount, float weight)
        {
            if (goodsId < 0 || amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount)) return;
            _cargo[goodsId] = _cargo.TryGetValue(goodsId, out float current) ? current + amount : amount;
        }
        public float GetCargoAmount(int goodsId) => _cargo.TryGetValue(goodsId, out float amount) ? amount : 0f;
    }
}

namespace MyriadCreation.Simulation.LawHost { internal static class NamespaceAnchor { } }

namespace MyriadCreation.World.Settlement
{
    public static class SettlementMarketEmergence
    {
        public static void RecordExchange(SettlementData settlement, float deliveredValue)
        {
            if (settlement == null || settlement.IsRuined || deliveredValue <= 0f
                || float.IsNaN(deliveredValue) || float.IsInfinity(deliveredValue)) return;
            float current = float.IsNaN(settlement.tradePower) || float.IsInfinity(settlement.tradePower)
                ? 0f : Math.Max(0f, settlement.tradePower);
            settlement.tradePower = current + deliveredValue * 0.01f;
        }

        public static void TryForm(SettlementData settlement, float deliveredValue,
            Func<SettlementBlock, float> storageCapacity = null)
            => settlement?.GetOrCreateMarket(storageCapacity);
    }
}

namespace MyriadCreation.Simulation.WorldState
{
    public sealed class GameWorld : UnityEngine.Object
    {
        public Dictionary<int, MyriadCreation.Simulation.State.TradeCenter> tradeCenters;
        public Dictionary<int, GoodsDef> goodsDefs;
        public Dictionary<int, SettlementData> settlements;
        public TileData[] tiles = Array.Empty<TileData>();
        public MyriadCreation.Simulation.State.InnovationTree Innovations = new MyriadCreation.Simulation.State.InnovationTree();
        public BuildingSystem Buildings;
        public WorldRuleSettings WorldRules = WorldRuleSettings.CreateDefault();
        private EconomyManager _economy;
        public void SetEconomyManager(EconomyManager economy) => _economy = economy;
        public EconomyManager GetEconomyManager() => _economy;
    }
}
