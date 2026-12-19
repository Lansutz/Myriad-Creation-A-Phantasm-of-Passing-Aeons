using System;
using System.Collections.Generic;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Content.Modding;
using MyriadCreation.Core.Data;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.WorldState;
using MyriadCreation.World.Settlement;

namespace MyriadCreation.Simulation.Systems
{
    /// <summary>
    /// 聚落配方日结：本地库存与所属区域库存通过真实扣取／入库衔接。
    /// 无政权聚落也能进行无革新门禁的基础生产；固定市场只由实际交付形成。
    /// </summary>
    public sealed class SettlementProductionRuntime
    {
        private readonly Dictionary<int, SettlementData> _settlements;
        private readonly TileData[] _tiles;
        private readonly GameWorld _world;
        private readonly List<GoodsRecipe> _recipes = new List<GoodsRecipe>();

        public SettlementProductionRuntime(Dictionary<int, SettlementData> settlements, TileData[] tiles, GameWorld world)
        {
            _settlements = settlements;
            _tiles = tiles;
            _world = world;
            foreach (GoodsRecipe recipe in RecipeCatalog.GetAll())
            {
                if (recipe == null || recipe.outputKind != RecipeOutputKind.Good) continue;
                // 稳定插入排序：高优先级先执行，同优先级保留 RecipeCatalog 的目录顺序。
                int insertAt = _recipes.Count;
                while (insertAt > 0 && _recipes[insertAt - 1].priority < recipe.priority) insertAt--;
                _recipes.Insert(insertAt, recipe);
            }
        }

        private static bool HasCompletedBuilding(BuildingSystem buildings, int tileIndex, int buildingId)
        {
            if (buildings == null || buildingId <= 0) return false;
            List<ActiveBuilding> candidates = buildings.GetBuildingsAtTile(tileIndex);
            for (int i = 0; i < candidates.Count; i++)
            {
                ActiveBuilding candidate = candidates[i];
                if (candidate != null && candidate.isComplete && candidate.buildingId == buildingId) return true;
            }
            return false;
        }

        public void DailyTick()
        {
            if (_settlements == null || _tiles == null || _world == null || _recipes.Count == 0) return;
            EconomyManager economy = _world.GetEconomyManager();
            Func<SettlementBlock, float> capacityResolver = economy == null
                ? null : economy.ResolveSettlementStorageCapacity;

            foreach (SettlementData settlement in _settlements.Values)
            {
                if (settlement == null || settlement.IsRuined) continue;
                int tileIndex = settlement.tileIndex;
                if (tileIndex < 0 || tileIndex >= _tiles.Length) continue;
                TileData tile = _tiles[tileIndex];
                if (!_world.tradeCenters.TryGetValue(tile.regionId, out TradeCenter region) || region == null) continue;

                int realmId = tile.ownerRealmId;
                SettlementMarket market = settlement.GetOrCreateMarket(capacityResolver);
                if (market == null || market.capacity <= 0f) continue;

                for (int i = 0; i < _recipes.Count; i++)
                {
                    GoodsRecipe recipe = _recipes[i];
                    int outputGoodsId = recipe.outputGoodsId;
                    SettlementProduction.ProcessRegionalRecipe(
                        market, region, recipe.recipeId, out _, out float delivered,
                        _world.Innovations, realmId,
                        buildingId => HasCompletedBuilding(_world.Buildings, tileIndex, buildingId),
                        BuildingSystem.CanSupportWaterMill(tile));
                    if (delivered <= 0f) continue;
                    float baseValue = _world.goodsDefs.TryGetValue(outputGoodsId, out GoodsDef def)
                        ? def.baseValue : 0f;
                    float deliveredValue = delivered * baseValue;
                    SettlementMarketEmergence.RecordExchange(settlement, deliveredValue);
                    SettlementMarketEmergence.TryForm(settlement, deliveredValue, capacityResolver);
                }
            }
        }
    }
}
