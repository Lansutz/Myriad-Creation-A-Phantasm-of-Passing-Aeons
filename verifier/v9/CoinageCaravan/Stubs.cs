using System;
using System.Collections.Generic;
using UnityEngine;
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
    }
    public static class Debug
    {
        public static void Log(object message) { }
        public static void LogWarning(object message) { }
    }
}

namespace MyriadCreation.Core.Enums
{
    public static class GameEnums
    {
        public enum RoadLevel { None = 0, Dirt = 1, Stone = 2, Imperial = 3 }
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
    public sealed class PopulationBlock { public float count; }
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
        public float slopeDegree;
        public float annualPrecipMm;
        public float soilHumidityPct;
        public float fertility;
        public float development;
        public float stability;
        public float order;
        public int[] buildingLevels;
        public GameEnums.RoadLevel roadLevel;
        public List<PopulationBlock> populationBlocks;
        public List<TileResource> resources;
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
    public enum InnovationUnlockKind { Building }
    public sealed class InnovationDef { public InnovationField field; }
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
        public float capacity;
        public SettlementMarket(float capacity) { this.capacity = capacity; }
    }
    public sealed class SettlementData : HabitationSite
    {
        public int tileIndex;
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
        public bool HasInnovation(int realmId, int innovationId) => true;
        public bool IsUnlockGranted(int realmId, InnovationUnlockKind kind, int id) => true;
        public bool IsUnlockReferenced(InnovationUnlockKind kind, int id) => false;
        public void AddPractice(int realmId, InnovationField field, float amount) { }
        public InnovationDef GetInnovation(int id) => null;
    }
    public class CurrencySystemState { }
    public sealed class CharacterData { public bool isAlive = true; public int currentTile; }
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
        public List<AdminDivision> adminDivisions = new List<AdminDivision>();
        public HashSet<int> coreTiles = new HashSet<int>();
        public int GetSupremeRulerId() => -1;
    }
}

namespace MyriadCreation.Simulation.Units
{
    public static class TreasuryLedger
    {
        public static TreasuryVault NationalVault(MyriadCreation.Simulation.State.RealmData realm)
        {
            if (realm == null) return null;
            realm.currencySystem ??= new CurrencySystem();
            realm.currencySystem.vault ??= new TreasuryVault();
            return realm.currencySystem.vault;
        }
        public static void Record(int realmId, int absoluteDay, float amount, string reason) { }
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
    public sealed class TaxReceipt
    {
        public int realmId; public int day; public int regionId; public int goodsId; public float amount;
    }
    public static class TaxReceiptLedger
    {
        public static readonly List<TaxReceipt> Records = new List<TaxReceipt>();
        public static void Reset() => Records.Clear();
        public static void Record(int realmId, int day, int regionId, int goodsId, float amount)
            => Records.Add(new TaxReceipt { realmId = realmId, day = day, regionId = regionId, goodsId = goodsId, amount = amount });
    }
    public static class AgricultureYield
    {
        public const int FoodGoodsId = 0;
        public const int FarmBuildingId = 100;
        public const int IrrigationBuildingId = 101;
        public static float AssetMultiplier(int farmFacilities, int manorFacilities, int farmBuildings, int irrigationBuildings, int terracedFarmBuildings = 0) => 1f;
        public static float Compute(TileData tile, float assetMultiplier = 1f) => 0f;
        public static float AgriculturalLabor(TileData tile) => 0f;
    }
    public static class EcosystemSystem
    {
        public static float Harvest(ref TileData tile, float days) => 0f;
        public static float HarvestFish(ref TileData tile, float days) => 0f;
    }
}

namespace MyriadCreation.Simulation.LawHost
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

namespace MyriadCreation.World.Hydrology
{
    public enum TransportMode { Land, River, Sea }
    public static class RiverNavigability
    {
        public static TransportMode ClassifyRoute(TileData[] tiles, int width, int height, int from, int to)
            => TransportMode.Land;
    }
}

namespace MyriadCreation.Simulation.WorldState
{
    public sealed class GameWorld
    {
        public Dictionary<int, MyriadCreation.Simulation.State.TradeCenter> tradeCenters;
        public Dictionary<int, SettlementData> settlements;
        public WorldRuleSettings WorldRules = WorldRuleSettings.CreateDefault();
        private EconomyManager _economy;
        public void SetEconomyManager(EconomyManager economy) => _economy = economy;
        public EconomyManager GetEconomyManager() => _economy;
    }
}


// 历史验收兼容桩：保留本版本施工前的二节点路线语义；真实寻路由 v19 独立验收。
namespace MyriadCreation.Simulation.Systems
{
    public static class TradeRoutePathfinding
    {
        public static bool TryFindPath(TileData[] tiles, int mapWidth, int fromTile, int toTile,
            out List<int> path, out MyriadCreation.World.Hydrology.TransportMode mode)
        {
            path = new List<int> { fromTile, toTile };
            mode = MyriadCreation.World.Hydrology.RiverNavigability.ClassifyRoute(
                tiles, mapWidth, Mathf.Max(1, tiles.Length / Mathf.Max(1, mapWidth)), fromTile, toTile);
            return true;
        }
        // 历史验收兼容：本版本施工前没有运输成本扣减，真实成本核算由 v20 独立验收。
        public static bool TryCalculatePathCost(TileData[] tiles, int mapWidth, IReadOnlyList<int> path,
            MyriadCreation.World.Hydrology.TransportMode mode, out float cost)
        {
            cost = 0f;
            return true;
        }

        public static bool IsUsablePath(TileData[] tiles, int mapWidth,
            MyriadCreation.Simulation.State.TradeRoute route, int fromTile, int toTile) => true;
    }
}
