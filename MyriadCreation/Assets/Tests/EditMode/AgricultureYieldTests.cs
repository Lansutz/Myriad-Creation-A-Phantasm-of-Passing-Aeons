using System.Collections.Generic;
using NUnit.Framework;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.ContentHost;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.World.Anchor;
using MyriadCreation.World.Settlement;
using UnityEngine;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>
    /// P3.0 农业—食物链：耕作者 × 肥力 × NPP × 开发度 → 地区库存 → 口粮消费 → 饥荒。
    /// 只验证机制方向与守恒，不锁定会被平衡调整的具体系数。
    /// </summary>
    public class AgricultureYieldTests
    {
        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            ContentRegistry.Initialize();
        }

        private static TileData NewTile(float fertility, float npp, float development, int peasants, int nobles = 0)
        {
            var blocks = new List<PopulationBlock>();
            if (peasants > 0)
            {
                blocks.Add(new PopulationBlock { count = peasants, socialClass = GameEnums.SocialClass.Peasant });
            }
            if (nobles > 0)
            {
                blocks.Add(new PopulationBlock { count = nobles, socialClass = GameEnums.SocialClass.NobilityClergy });
            }
            return new TileData
            {
                exists = true,
                isLand = true,
                passable = true,
                regionId = 0,
                tileIndex = 0,
                stability = 50f,
                order = 40f,
                fertility = fertility,
                npp = npp,
                development = development,
                buildingLevels = new int[6],
                populationBlocks = blocks
            };
        }

        private static EconomyManager NewEconomy(TileData[] tiles, Dictionary<int, TradeCenter> centers,
            Dictionary<int, SettlementData> settlements = null, BuildingSystem buildings = null, int mapWidth = 128)
        {
            var goods = new Dictionary<int, GoodsDef>
            {
                {
                    0, new GoodsDef
                    {
                        goodsId = 0,
                        goodsName = "粮食",
                        category = GameEnums.GoodsCategory.Food,
                        baseValue = 1f,
                        weight = 0.1f,
                        edible = true
                    }
                }
            };
            var economy = new EconomyManager(tiles, centers, goods, new CurrencySystem(), new TaxSystem(),
                settlements: settlements, mapWidth: mapWidth);
            economy.Buildings = buildings;
            return economy;
        }

        // ---------- 1. 纯函数：输入方向 ----------

        [Test]
        public void Yield_IsZeroWithoutFarmers()
        {
            Assert.AreEqual(0f, AgricultureYield.Compute(NewTile(0.8f, 0.8f, 0.5f, 0, nobles: 100)), 0.0001f,
                "只有贵族没有耕作者时不得凭空产出食物");
        }

        [Test]
        public void Yield_IsZeroOnBarrenOrNonLandTile()
        {
            Assert.AreEqual(0f, AgricultureYield.Compute(NewTile(0f, 0.8f, 0.5f, 100)), 0.0001f,
                "贫瘠土地（肥力 0）不得产生作物");
            Assert.AreEqual(0f, AgricultureYield.Compute(NewTile(0.02f, 0.8f, 0.5f, 100)), 0.0001f,
                "肥力阈值以下视为不可耕作");

            TileData sea = NewTile(0.8f, 0.8f, 0.5f, 100);
            sea.isLand = false;
            Assert.AreEqual(0f, AgricultureYield.Compute(sea), 0.0001f, "非陆地不得产出作物");

            TileData voidTile = NewTile(0.8f, 0.8f, 0.5f, 100);
            voidTile.exists = false;
            Assert.AreEqual(0f, AgricultureYield.Compute(voidTile), 0.0001f, "未存在地块不得产出作物");
        }

        [Test]
        public void Yield_IncreasesWithFarmersFertilityAndDevelopment()
        {
            float baseline = AgricultureYield.Compute(NewTile(0.4f, 0.5f, 0.2f, 100));
            Assert.Greater(AgricultureYield.Compute(NewTile(0.4f, 0.5f, 0.2f, 200)), baseline,
                "更多耕作者应产出更多");
            Assert.Greater(AgricultureYield.Compute(NewTile(0.8f, 0.5f, 0.2f, 100)), baseline,
                "更高肥力应产出更多");
            Assert.Greater(AgricultureYield.Compute(NewTile(0.4f, 0.5f, 0.8f, 100)), baseline,
                "更高开发度应产出更多");
        }

        [Test]
        public void Yield_ScalesWithNpp()
        {
            float poor = AgricultureYield.Compute(NewTile(0.5f, 0.1f, 0.3f, 100));
            float rich = AgricultureYield.Compute(NewTile(0.5f, 0.9f, 0.3f, 100));
            Assert.Greater(rich, poor, "NPP 高（潜在植被生产力高）的地块应产出更多");

            float legacy = AgricultureYield.Compute(NewTile(0.5f, 0f, 0.3f, 100));
            Assert.Greater(legacy, 0f, "旧档 npp=0 应回退中性值，而不是归零");
        }

        [Test]
        public void NppInitializationFlag_LegacyJsonDefaultsFalse_AndRoundTripsTrue()
        {
            const string legacyJson = "{\"exists\":true,\"isLand\":true,\"fertility\":0.5,\"npp\":0}";
            TileData legacy = JsonUtility.FromJson<TileData>(legacyJson);
            Assert.IsFalse(legacy.nppInitialized, "缺少新字段的旧 JSON 必须按未初始化处理");
            Assert.AreEqual(0.5f, AgricultureYield.EffectiveNpp(legacy), 0.0001f);

            legacy.nppInitialized = true;
            string json = JsonUtility.ToJson(legacy);
            TileData restored = JsonUtility.FromJson<TileData>(json);
            Assert.IsTrue(restored.nppInitialized, "新 JSON 往返必须保留已初始化标志");
            Assert.AreEqual(0f, AgricultureYield.EffectiveNpp(restored), 0f);
        }

        [Test]
        public void ComputedZeroNpp_IsNotTreatedAsLegacyMissingValue()
        {
            TileData barren = NewTile(0.5f, 0f, 0.3f, 100);
            barren.nppInitialized = true;
            Assert.AreEqual(0f, AgricultureYield.Compute(barren), 0f,
                "气候模型已计算的真实零 NPP 普通陆地不得回退成旧档中性值继续产粮");

            barren.npp = 0.2f;
            Assert.Greater(AgricultureYield.Compute(barren), 0f, "同一地块恢复正 NPP 后应重新产粮");

            TileData river = NewTile(0.5f, 0f, 0.3f, 100);
            river.nppInitialized = true;
            river.isRiver = true;
            Assert.Greater(AgricultureYield.Compute(river), 0f, "河流灌溉下限是独立水土条件");

            TileData coast = NewTile(0.5f, 0f, 0.3f, 100);
            coast.nppInitialized = true;
            coast.isCoast = true;
            Assert.Greater(AgricultureYield.Compute(coast), 0f, "海岸水土下限是独立条件");
        }

        [Test]
        public void InvalidAgricultureInputs_ReturnZeroInsteadOfNonFiniteYield()
        {
            TileData tile = NewTile(0.5f, 0.5f, 0.3f, 100);
            tile.nppInitialized = true;

            TileData invalidFarmers = NewTile(0.5f, 0.5f, 0.3f, 100);
            invalidFarmers.populationBlocks[0].count = float.PositiveInfinity;
            Assert.AreEqual(0f, AgricultureYield.Compute(invalidFarmers), 0f);
            Assert.AreEqual(0f, AgricultureYield.ComputeForLabor(tile, float.NaN), 0f);

            tile.fertility = float.NaN;
            Assert.AreEqual(0f, AgricultureYield.Compute(tile), 0f);
            tile = NewTile(0.5f, 0.5f, 0.3f, 100);
            tile.development = float.PositiveInfinity;
            Assert.AreEqual(0f, AgricultureYield.Compute(tile), 0f);

            tile = NewTile(0.5f, float.NaN, 0.3f, 100);
            tile.nppInitialized = true;
            tile.isRiver = true;
            Assert.AreEqual(0f, AgricultureYield.Compute(tile), 0f,
                "非法 NPP 不得被河流下限重新救活");
            tile.npp = float.NegativeInfinity;
            Assert.AreEqual(0f, AgricultureYield.Compute(tile), 0f);
        }

        [Test]
        public void AgricultureAssets_RequireRealFacilitiesAndCompletedBuildings()
        {
            TileData[] tiles = { NewTile(0.6f, 0.6f, 0.2f, 100) };
            tiles[0].nppInitialized = true;
            tiles[0].isRiver = true;
            var embedded = new SettlementData
            {
                anchorId = 0,
                anchor = new AnchorData { anchorId = 0, tileIndex = 0 }
            };
            WorldRuleSettings rules = WorldRuleSettings.CreateDefault();
            Assert.IsTrue(ProductionEstateFactory.TryAddToSettlement(
                embedded, ProductionEstateKind.Farm, string.Empty, "家庭农场", rules,
                out _, out FacilityData farmFacility, out string reason), reason);

            Assert.IsTrue(ProductionEstateFactory.TryCreateIndependent(
                ProductionEstateKind.Manor, 7, "河畔庄园", rules,
                out SettlementData independentManor, out reason), reason);
            independentManor.anchor = new AnchorData { anchorId = 7, tileIndex = 0 };
            // 无有效宿主的同名设施不得计为生产资产。
            embedded.facilities.Add(new FacilityData
            {
                facilityType = FacilityType.Farm,
                constructionState = ConstructionState.Complete,
                damageState = FacilityDamageState.Intact,
                hostBlockId = "missing-host"
            });

            var buildings = new BuildingSystem(tiles);
            buildings.RestoreBuildings(new[]
            {
                new ActiveBuilding { buildingId = 100, tileIndex = 0, isComplete = true },
                new ActiveBuilding { buildingId = 101, tileIndex = 0, isComplete = true },
                new ActiveBuilding { buildingId = 100, tileIndex = 0, isComplete = false },
                new ActiveBuilding { buildingId = 102, tileIndex = 0, isComplete = true }
            });
            EconomyManager economy = NewEconomy(tiles, new Dictionary<int, TradeCenter>(),
                new Dictionary<int, SettlementData> { { 0, embedded }, { 7, independentManor } }, buildings);

            float expected = AgricultureYield.AssetMultiplier(1, 1, 1, 1);
            Assert.AreEqual(expected, economy.GetAgricultureAssetMultiplier(0), 0.0001f,
                "聚落内农场与独立庄园使用同一设施口径；只计完工农田／灌溉，未完工农田和粮仓不计");
            Assert.AreEqual(AgricultureYield.Compute(tiles[0]) * expected,
                AgricultureYield.Compute(tiles[0], expected), 0.0001f);

            farmFacility.damageState = FacilityDamageState.Disabled;
            Assert.AreEqual(AgricultureYield.AssetMultiplier(0, 1, 1, 1),
                economy.GetAgricultureAssetMultiplier(0), 0.0001f, "禁用农场立即失去资产加成");
            Assert.AreEqual(AgricultureYield.MaxAssetMultiplier,
                AgricultureYield.AssetMultiplier(100, 100, 100, 100), 0f, "资产总倍率必须有界");

            tiles[0].isRiver = false;
            tiles[0].npp = 0f;
            Assert.AreEqual(0f, AgricultureYield.Compute(tiles[0], AgricultureYield.MaxAssetMultiplier), 0f,
                "任何农业资产都不能让真实零 NPP 普通陆地凭空产粮");
        }

        [Test]
        public void Irrigation_RequiresRealWaterSuitableSlopeAndCompletedCanal()
        {
            TileData tile = NewTile(0.6f, 0.6f, 0.2f, 100);
            tile.nppInitialized = true;
            Assert.IsFalse(AgricultureProductionFactors.CanSupportIrrigation(tile),
                "无河流、降水不足且土壤干燥时不能支持渠系");
            tile.isCoast = true;
            Assert.IsFalse(AgricultureProductionFactors.CanSupportIrrigation(tile), "海岸本身不等于可用淡水");
            tile.annualPrecipMm = AgricultureProductionFactors.MinIrrigationPrecipitationMm;
            Assert.IsTrue(AgricultureProductionFactors.CanSupportIrrigation(tile), "足够降水是真实水源条件之一");
            tile.slopeDegree = AgricultureProductionFactors.MaxIrrigationSlopeDegree + 0.1f;
            Assert.IsFalse(AgricultureProductionFactors.CanSupportIrrigation(tile), "超过坡度上限时渠系不能生效");
            tile.slopeDegree = float.NaN;
            Assert.IsFalse(AgricultureProductionFactors.CanSupportIrrigation(tile), "非法坡度不能产生灌溉条件");
            tile.slopeDegree = 0f;
            tile.annualPrecipMm = 0f;
            tile.soilHumidityPct = AgricultureProductionFactors.MinIrrigationSoilHumidityPct;
            Assert.IsTrue(AgricultureProductionFactors.CanSupportIrrigation(tile), "真实土壤墒情也可支持渠系");
            tile.soilHumidityPct = 0f;
            tile.isRiver = true;
            Assert.IsTrue(AgricultureProductionFactors.CanSupportIrrigation(tile), "河流是明确水源");

            TileData[] tiles = { tile };
            tiles[0].ownerRealmId = 1;
            var realm = new RealmData { realmId = 1, treasury = 10000f };
            var buildings = new BuildingSystem(tiles);
            EconomyManager economy = NewEconomy(tiles, new Dictionary<int, TradeCenter>(), buildings: buildings);
            buildings.RestoreBuildings(new[]
            {
                new ActiveBuilding { buildingId = 101, tileIndex = 0, isComplete = false },
                new ActiveBuilding { buildingId = 101, tileIndex = 0, isComplete = true }
            });
            Assert.AreEqual(AgricultureYield.AssetMultiplier(0, 0, 0, 1),
                economy.GetAgricultureAssetMultiplier(0), 0.0001f,
                "只有具备水土条件的完工渠系计入资产倍率");

            tiles[0].isRiver = false;
            Assert.AreEqual(1f, economy.GetAgricultureAssetMultiplier(0), 0f,
                "旧档恢复的无水完工渠系也不能继续提供灌溉加成");
            Assert.IsFalse(buildings.CanBuildBuilding(0, 101, 1, realm),
                "无水地块不能新建灌溉渠");
            tiles[0].annualPrecipMm = AgricultureProductionFactors.MinIrrigationPrecipitationMm;
            Assert.IsTrue(buildings.CanBuildBuilding(0, 101, 1, realm),
                "满足水土、所有权、革新门禁和支付条件时可走既有建筑入口");
        }

        [Test]
        public void Terracing_RequiresRealmInnovationCompletedFarmSlopeAndWater()
        {
            TileData tile = NewTile(0.6f, 0.6f, 0.2f, 100);
            tile.nppInitialized = true;
            tile.slopeDegree = 10f;
            Assert.IsFalse(AgricultureProductionFactors.CanSupportTerracing(tile),
                "没有河流、足够降水或土壤墒情时不能修成生效梯田");
            tile.isRiver = true;
            Assert.IsTrue(AgricultureProductionFactors.CanSupportTerracing(tile), "适宜坡带和真实河流可以承载梯田");
            tile.slopeDegree = 0f;
            Assert.IsFalse(AgricultureProductionFactors.CanSupportTerracing(tile), "平地不能把革新标记变成梯田加成");
            tile.slopeDegree = AgricultureProductionFactors.MinTerracingSlopeDegree;
            Assert.IsTrue(AgricultureProductionFactors.CanSupportTerracing(tile), "坡带下限可生效");
            tile.slopeDegree = AgricultureProductionFactors.MaxTerracingSlopeDegree + 0.1f;
            Assert.IsFalse(AgricultureProductionFactors.CanSupportTerracing(tile), "过陡地块不获得梯田资产效果");
            tile.slopeDegree = float.NaN;
            Assert.IsFalse(AgricultureProductionFactors.CanSupportTerracing(tile), "NaN 坡度被拒绝");
            tile.slopeDegree = float.PositiveInfinity;
            Assert.IsFalse(AgricultureProductionFactors.CanSupportTerracing(tile), "无限坡度被拒绝");
            tile.slopeDegree = -1f;
            Assert.IsFalse(AgricultureProductionFactors.CanSupportTerracing(tile), "负坡度被拒绝");
            tile.slopeDegree = 10f;
            tile.isLand = false;
            Assert.IsFalse(AgricultureProductionFactors.CanSupportTerracing(tile), "非陆地不能形成梯田农田");
            tile.isLand = true;
            tile.exists = false;
            Assert.IsFalse(AgricultureProductionFactors.CanSupportTerracing(tile), "不存在地块不能形成梯田农田");
            tile.exists = true;
            tile.isRiver = false;
            tile.isCoast = true;
            Assert.IsFalse(AgricultureProductionFactors.CanSupportTerracing(tile), "海岸本身不构成梯田淡水条件");
            tile.annualPrecipMm = AgricultureProductionFactors.MinIrrigationPrecipitationMm;
            Assert.IsTrue(AgricultureProductionFactors.CanSupportTerracing(tile), "足够降水可以支持梯田");
            tile.annualPrecipMm = 0f;
            tile.soilHumidityPct = AgricultureProductionFactors.MinIrrigationSoilHumidityPct;
            Assert.IsTrue(AgricultureProductionFactors.CanSupportTerracing(tile), "真实土壤墒情可以支持梯田");

            TileData[] tiles = { tile };
            tiles[0].ownerRealmId = 1;
            var center = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 10000f };
            var buildings = new BuildingSystem(tiles);
            buildings.RestoreBuildings(new[]
            {
                new ActiveBuilding { buildingId = 100, tileIndex = 0, isComplete = false },
                new ActiveBuilding { buildingId = 100, tileIndex = 0, isComplete = true }
            });
            EconomyManager economy = NewEconomy(tiles,
                new Dictionary<int, TradeCenter> { { 0, center } }, buildings: buildings, mapWidth: 1);
            var innovations = new InnovationTree();
            economy.Innovations = innovations;
            float ordinaryFarm = AgricultureYield.AssetMultiplier(0, 0, 1, 0);
            Assert.AreEqual(ordinaryFarm, economy.GetAgricultureAssetMultiplier(0), 0.0001f,
                "只有完工农田而没有当前政权梯田革新时，保留普通农田效果");
            Assert.IsTrue(innovations.GrantInnovation(2, AgricultureProductionFactors.TerracingInnovationId));
            Assert.AreEqual(ordinaryFarm, economy.GetAgricultureAssetMultiplier(0), 0.0001f,
                "其他政权的梯田革新不能共享给当前地块");
            Assert.IsTrue(innovations.GrantInnovation(1, AgricultureProductionFactors.TerracingInnovationId));
            float terracedFarm = AgricultureYield.AssetMultiplier(0, 0, 1, 0, 1);
            Assert.AreEqual(ordinaryFarm + AgricultureYield.TerracedFarmBuildingBonus,
                terracedFarm, 0.0001f, "梯田只在普通农田资产上增加一次增量");
            Assert.AreEqual(terracedFarm, economy.GetAgricultureAssetMultiplier(0), 0.0001f,
                "一座完工农田只计一次梯田，未完工农田不计");
            float baseYield = AgricultureYield.Compute(tiles[0]);
            economy.ProduceResources();
            Assert.AreEqual(baseYield * terracedFarm, center.inventory.GetValueOrDefault(0), 0.001f,
                "梯田效果必须进入实际区域食物入库，而不是只改显示");

            tiles[0].slopeDegree = 0f;
            economy.InvalidateCropYieldCache();
            economy.ProduceResources();
            Assert.AreEqual(baseYield * (terracedFarm + ordinaryFarm),
                center.inventory.GetValueOrDefault(0), 0.001f, "平地只保留普通农田，不保留梯田增量");
            Assert.AreEqual(ordinaryFarm, economy.GetAgricultureAssetMultiplier(0), 0.0001f);
            tiles[0].slopeDegree = 10f;
            tiles[0].isCoast = false;
            tiles[0].soilHumidityPct = 0f;
            economy.InvalidateCropYieldCache();
            Assert.AreEqual(ordinaryFarm, economy.GetAgricultureAssetMultiplier(0), 0.0001f,
                "旧档恢复的完工农田在无水坡地上也不能继续获得梯田效果");
            Assert.AreEqual(1f, AgricultureYield.AssetMultiplier(0, 0, 0, 0, -10), 0f,
                "非法负梯田计数不能降低产量");
            Assert.AreEqual(AgricultureYield.MaxAssetMultiplier,
                AgricultureYield.AssetMultiplier(0, 0, 0, 0, 100), 0f, "梯田仍受既有资产倍率上限约束");
        }

        [Test]
        public void ChemicalFertilizer_SharesRealStockAndConsumesOnlyAcceptedFood()
        {
            Assert.AreEqual(1f, AgricultureProductionFactors.FertilizerCoverage(100f, 0.05f, 1f), 0.0001f,
                "100 名农民每日满剂量需要 0.05 化肥");
            Assert.AreEqual(0.5f, AgricultureProductionFactors.FertilizerCoverage(200f, 0.05f, 1f), 0.0001f,
                "两个地块只能共享同一区域化肥库存");
            Assert.AreEqual(1.25f, AgricultureProductionFactors.FertilizerMultiplier(0.5f), 0.0001f);
            Assert.AreEqual(0.0125f, AgricultureProductionFactors.FertilizerConsumption(
                100f, 1f, 0.5f, 0.5f), 0.0001f, "只有实际接收的一半产量消耗对应化肥");
            Assert.AreEqual(0f, AgricultureProductionFactors.FertilizerCoverage(100f, 0.05f, 0f), 0f);
            Assert.AreEqual(0f, AgricultureProductionFactors.FertilizerConsumption(100f, 1f, 0.5f, 0f), 0f);
            Assert.AreEqual(0f, AgricultureProductionFactors.FertilizerCoverage(100f, float.NaN, 1f), 0f);
            Assert.AreEqual(1f, AgricultureProductionFactors.FertilizerMultiplier(float.PositiveInfinity), 0f);

            TileData[] tiles =
            {
                NewTile(0.6f, 0.6f, 0.2f, 100),
                NewTile(0.6f, 0.6f, 0.2f, 100)
            };
            tiles[0].nppInitialized = tiles[1].nppInitialized = true;
            tiles[0].ownerRealmId = tiles[1].ownerRealmId = 1;
            var center = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 10000f };
            center.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId] = 0.05f;
            EconomyManager economy = NewEconomy(tiles,
                new Dictionary<int, TradeCenter> { { 0, center } }, mapWidth: 2);
            var innovations = new InnovationTree();
            economy.Innovations = innovations;
            float baseYield = AgricultureYield.Compute(tiles[0]);
            economy.ProduceResources();
            Assert.AreEqual(baseYield * 2f, center.inventory.GetValueOrDefault(0), 0.001f,
                "未完成革新时化肥不增产");
            Assert.AreEqual(0.05f, center.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId], 0.0001f,
                "未完成革新时不消耗化肥");
            Assert.IsTrue(innovations.GrantInnovation(2, AgricultureProductionFactors.ChemicalFertilizerInnovationId));
            economy.ProduceResources();
            Assert.AreEqual(baseYield * 4f, center.inventory.GetValueOrDefault(0), 0.001f,
                "其他政权的化肥革新不能共享");
            Assert.AreEqual(0.05f, center.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId], 0.0001f);
            Assert.IsTrue(innovations.GrantInnovation(1, AgricultureProductionFactors.ChemicalFertilizerInnovationId));
            economy.ProduceResources(0f);
            Assert.AreEqual(baseYield * 4f, center.inventory.GetValueOrDefault(0), 0f, "零天数不产粮");
            Assert.AreEqual(0.05f, center.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId], 0.0001f,
                "零天数不消耗化肥");
            economy.ProduceResources();
            Assert.AreEqual(baseYield * 6.5f, center.inventory.GetValueOrDefault(0), 0.001f,
                "两块地共享半覆盖化肥，各获得 1.25 倍而不是各自满额");
            Assert.AreEqual(0f, center.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId], 0.0001f,
                "半覆盖当日恰好消耗全部区域库存");
            economy.ProduceResources();
            Assert.AreEqual(baseYield * 8.5f, center.inventory.GetValueOrDefault(0), 0.001f,
                "库存耗尽后回到无化肥产量");

            TileData[] partialTiles = { NewTile(0.6f, 0.6f, 0.2f, 100) };
            partialTiles[0].nppInitialized = true;
            partialTiles[0].ownerRealmId = 1;
            float partialBase = AgricultureYield.Compute(partialTiles[0]);
            var partialCenter = new TradeCenter
            {
                regionId = 0, centerTileIndex = 0, inventoryCapacity = partialBase * 0.75f
            };
            partialCenter.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId] = 0.05f;
            EconomyManager partial = NewEconomy(partialTiles,
                new Dictionary<int, TradeCenter> { { 0, partialCenter } }, mapWidth: 1);
            partial.Innovations = new InnovationTree();
            Assert.IsTrue(partial.Innovations.GrantInnovation(1,
                AgricultureProductionFactors.ChemicalFertilizerInnovationId));
            partial.ProduceResources();
            Assert.AreEqual(partialBase * 0.75f, partialCenter.inventory.GetValueOrDefault(0), 0.001f,
                "仓库只接收尝试化肥产量的一半");
            Assert.AreEqual(0.025f,
                partialCenter.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId], 0.0001f,
                "部分接收只消耗对应比例化肥");
            partial.ProduceResources();
            Assert.AreEqual(0.025f,
                partialCenter.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId], 0.0001f,
                "完全满仓且没有食物接收时不再消耗化肥");

            TileData[] unreachableTiles = new TileData[16];
            for (int i = 0; i < unreachableTiles.Length; i++)
            {
                unreachableTiles[i] = NewTile(0.6f, 0.6f, 0.2f, i == 0 ? 100 : 0);
                unreachableTiles[i].exists = i == 0;
                unreachableTiles[i].tileIndex = i;
            }
            unreachableTiles[0].nppInitialized = true;
            unreachableTiles[0].ownerRealmId = 1;
            unreachableTiles[0].passable = false;
            var unreachableCenter = new TradeCenter
            {
                regionId = 0, centerTileIndex = 1, inventoryCapacity = 10000f
            };
            unreachableCenter.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId] = 1f;
            EconomyManager unreachable = NewEconomy(unreachableTiles,
                new Dictionary<int, TradeCenter> { { 0, unreachableCenter } }, mapWidth: 4);
            unreachable.Innovations = new InnovationTree();
            Assert.IsTrue(unreachable.Innovations.GrantInnovation(1,
                AgricultureProductionFactors.ChemicalFertilizerInnovationId));
            unreachable.ProduceResources();
            Assert.AreEqual(0f, unreachableCenter.inventory.GetValueOrDefault(0), 0f,
                "不可达地块不能交付化肥农业产量");
            Assert.AreEqual(1f,
                unreachableCenter.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId], 0f,
                "不可达地块不消耗区域化肥");
        }

        // ---------- 2. 集成：产出进入库存并被口粮消费 ----------

        [Test]
        public void FertileCity_ProducesFoodIntoRegionalInventory()
        {
            TileData[] tiles = { NewTile(0.6f, 0.5f, 0.1f, 100) };
            var center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            EconomyManager economy = NewEconomy(tiles, new Dictionary<int, TradeCenter> { { 0, center } });

            float yield = AgricultureYield.Compute(tiles[0]);
            economy.DailyTick();

            Assert.Greater(yield, 1f, "100 农民在中等肥力下应能覆盖 100 人的日粮（1.0）");
            Assert.AreEqual(yield - 1f, center.inventory.GetValueOrDefault(0), 0.001f,
                "入账应为产出减口粮（100 人 × 0.01），不得重复计账");
            Assert.AreEqual(50f, tiles[0].stability, 0.001f, "有粮时不应触发饥荒惩罚");
        }

        [Test]
        public void Drought_ReducesYieldBelowNeed_AndTriggersFamine()
        {
            // 旱年：肥力跌到 0.1，产出低于 100 人的日粮（0.05 单产 × 100 农夫 × 0.15 ≈ 0.77）
            TileData[] tiles = { NewTile(0.1f, 0.5f, 0.1f, 100) };
            var center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            EconomyManager economy = NewEconomy(tiles, new Dictionary<int, TradeCenter> { { 0, center } });

            float yield = AgricultureYield.Compute(tiles[0]);
            Assert.Less(yield, 1f, "肥力 0.1 的旱年应产不足 100 人的日粮");

            economy.DailyTick();

            Assert.AreEqual(0f, center.inventory.GetValueOrDefault(0), 0.001f, "产出不足日需时库存不得卡住剩余");
            Assert.Less(tiles[0].stability, 50f, "旱灾减产应通过库存缺口触发饥荒惩罚");
        }

        [Test]
        public void TwoYearDroughtChain_InventoryDrainsAndFamineFollows()
        {
            TileData[] tiles = { NewTile(0.6f, 0.5f, 0.1f, 100) };
            var center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            EconomyManager economy = NewEconomy(tiles, new Dictionary<int, TradeCenter> { { 0, center } });

            for (int day = 0; day < 365; day++) economy.DailyTick();
            float stockAfterGoodYear = center.inventory.GetValueOrDefault(0);
            Assert.Greater(stockAfterGoodYear, 1f, "正常年份应积累余粮");

            tiles[0].fertility = 0.02f; // 颗粒无收的旱年：低于可耕作阈值，产出归零
            float stabilityBeforeDrought = tiles[0].stability;
            bool famineObserved = false;
            // 颗粒无收持续两年，才足以吃穿好年景的余粮（好年景单产 0.06 会留下约 1.2 年口粮）。
            for (int day = 0; day < 730; day++)
            {
                economy.DailyTick();
                if (tiles[0].stability < stabilityBeforeDrought) famineObserved = true;
            }

            Assert.IsTrue(famineObserved, "旱年减产应最终吃穿库存并触发饥荒（稳定度下降）");
            Assert.AreEqual(0f, center.inventory.GetValueOrDefault(0), 0.001f, "旱年结束时库存应被吃空");
            Assert.Less(tiles[0].stability, stabilityBeforeDrought, "饥荒必须留下稳定度后果");
        }

        [Test]
        public void ClimateInvalidation_RecomputesRollingCropCacheBeforeNextProduction()
        {
            TileData[] tiles =
            {
                NewTile(0.6f, 0.6f, 0.2f, 100),
                NewTile(0.6f, 0.6f, 0.2f, 100)
            };
            tiles[0].nppInitialized = true;
            tiles[1].nppInitialized = true;
            var center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            EconomyManager economy = NewEconomy(tiles, new Dictionary<int, TradeCenter> { { 0, center } });
            float yieldPerTile = AgricultureYield.Compute(tiles[0]);

            economy.ProduceResources(0f); // 只填充缓存，不入库。
            tiles[1].npp = 0f; // 年度气候已把第二块地变为真正不毛。
            economy.ProduceResources();
            Assert.AreEqual(yieldPerTile * 2f, center.inventory.GetValueOrDefault(0), 0.001f,
                "两块地夹具中，下一次滚动刷新只更新第一块，第二块仍短暂使用旧缓存");

            float beforeInvalidation = center.inventory.GetValueOrDefault(0);
            economy.InvalidateCropYieldCache();
            economy.ProduceResources();
            Assert.AreEqual(beforeInvalidation + yieldPerTile, center.inventory.GetValueOrDefault(0), 0.001f,
                "显式气候失效后必须全量重算，真实零 NPP 地块不得继续按旧缓存产粮");
        }

        [Test]
        public void AgricultureToolFactors_ShareRegionalStockAndWearOnlyInUse()
        {
            Assert.AreEqual(0.25f, AgricultureProductionFactors.ToolCoverage(200f, 1f), 0.0001f,
                "一套工具服务 50 名农民，200 名农民共享一套时覆盖率只能是 0.25");
            Assert.AreEqual(1.125f, AgricultureProductionFactors.ToolMultiplier(0.25f), 0.0001f);
            Assert.AreEqual(0f, AgricultureProductionFactors.ToolCoverage(0f, 10f), 0f);
            Assert.AreEqual(0f, AgricultureProductionFactors.ToolCoverage(100f, float.NaN), 0f);
            Assert.AreEqual(0f, AgricultureProductionFactors.ToolWear(100f, 1f, 0f), 0f,
                "缓存预热的零天数调用不得磨损工具");
            Assert.AreEqual(0.2f, AgricultureProductionFactors.ToolWear(50f, 1f, 360f), 0.0001f,
                "实际投入使用的一套工具按年磨损");
            Assert.AreEqual(0f, AgricultureProductionFactors.InnovationMultiplier(
                false, false, true, 0f) - 1f, 0f, "没有农具时重犁不能单独产生实物效果");
            Assert.AreEqual(1.35f, AgricultureProductionFactors.InnovationMultiplier(
                true, true, true, 0.5f), 0.0001f, "轮作、犁耕与半覆盖重犁使用同一有界覆盖率");
        }

        [Test]
        public void ThreeFieldSystem_AddsOneIncrementAfterCropRotation()
        {
            Assert.AreEqual(1.10f, AgricultureProductionFactors.InnovationMultiplier(
                true, false, false, 0f), 0.0001f, "轮作保持既有知识加成");
            Assert.AreEqual(1.25f, AgricultureProductionFactors.InnovationMultiplier(
                true, false, false, 0f, true), 0.0001f,
                "三圃只在轮作基础上增加一次土地管理增量，不重复计算休耕与轮作前置");
            Assert.AreEqual(1f, AgricultureProductionFactors.InnovationMultiplier(
                false, false, false, 0f, true), 0f,
                "孤立三圃标记不能绕过真实轮作前置");
            Assert.AreEqual(1.50f, AgricultureProductionFactors.InnovationMultiplier(
                true, true, true, 0.5f, true), 0.0001f,
                "三圃与既有工具及革新在同一倍率中只结算一次");
        }

        [Test]
        public void HorseCollar_RequiresHeavyPlowToolsAndSharedRealDraftAnimals()
        {
            var stock = new Dictionary<int, float> { { 20, 0.5f }, { 21, 0.25f }, { 24, 0.25f } };
            Assert.AreEqual(1f, AgricultureProductionFactors.DraftAnimalStock(stock), 0.0001f,
                "役畜只能汇总同一区域实货库存");
            Assert.AreEqual(0.5f, AgricultureProductionFactors.DraftAnimalCoverage(100f, 1f), 0.0001f,
                "100 名农民需要两支役畜队，一支只能覆盖一半");
            Assert.AreEqual(0f, AgricultureProductionFactors.DraftAnimalCoverage(100f, 0f), 0f);
            Assert.AreEqual(0f, AgricultureProductionFactors.DraftAnimalStock(
                new Dictionary<int, float> { { 20, float.NaN } }), 0f, "非法牲畜库存不能产生覆盖");

            Assert.AreEqual(1.35f, AgricultureProductionFactors.InnovationMultiplier(
                true, true, true, 0.5f, false, false, 1f), 0.0001f,
                "没有马轭时保持 D190 结果");
            Assert.AreEqual(1.25f, AgricultureProductionFactors.InnovationMultiplier(
                true, true, false, 0.5f, false, true, 1f), 0.0001f,
                "孤立马轭不能绕过重犁前置，也不能激活重犁覆盖加成");
            Assert.AreEqual(1.35f, AgricultureProductionFactors.InnovationMultiplier(
                true, true, true, 0.5f, false, true, 0f), 0.0001f,
                "没有实货役畜时马轭标记不能增产");
            Assert.AreEqual(1.35f, AgricultureProductionFactors.InnovationMultiplier(
                true, true, true, 0f, false, true, 1f), 0.0001f,
                "没有农具时马轭不能单独生效");
            Assert.AreEqual(1.475f, AgricultureProductionFactors.InnovationMultiplier(
                true, true, true, 0.5f, false, true, 1f), 0.0001f,
                "马轭按农具与役畜较低覆盖只结算一次");
        }

        [Test]
        public void FarmTools_RegionalStockLimitsActualYieldAndWears()
        {
            TileData[] tiles =
            {
                NewTile(0.6f, 0.6f, 0.2f, 100),
                NewTile(0.6f, 0.6f, 0.2f, 100)
            };
            tiles[0].nppInitialized = tiles[1].nppInitialized = true;
            var center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            center.inventory[AgricultureProductionFactors.FarmToolsGoodsId] = 1f;
            EconomyManager economy = NewEconomy(tiles, new Dictionary<int, TradeCenter> { { 0, center } });
            float baseYield = AgricultureYield.Compute(tiles[0]);

            economy.ProduceResources(0f);
            Assert.AreEqual(0f, center.inventory.GetValueOrDefault(0), 0f);
            Assert.AreEqual(1f, center.inventory[AgricultureProductionFactors.FarmToolsGoodsId], 0f,
                "只预热缓存不生产时不磨损农具");
            economy.ProduceResources();
            Assert.AreEqual(baseYield * 2f * 1.125f, center.inventory.GetValueOrDefault(0), 0.001f,
                "两个地块只能共享同一套工具的区域覆盖率，不能各自获得满额工具奖励");
            Assert.AreEqual(1f - 0.2f / 360f,
                center.inventory[AgricultureProductionFactors.FarmToolsGoodsId], 0.0001f,
                "实际农具库存按使用量产生磨损");

            tiles[0].npp = tiles[1].npp = 0f;
            economy.InvalidateCropYieldCache();
            float foodBefore = center.inventory.GetValueOrDefault(0);
            float toolsBefore = center.inventory[AgricultureProductionFactors.FarmToolsGoodsId];
            economy.ProduceResources();
            Assert.AreEqual(foodBefore, center.inventory.GetValueOrDefault(0), 0f);
            Assert.AreEqual(toolsBefore, center.inventory[AgricultureProductionFactors.FarmToolsGoodsId], 0f,
                "真实不毛地块没有农业生产，不得继续磨损农具");
        }

        [Test]
        public void AgricultureTransport_UsesRealPathCostAndRoads()
        {
            TileData[] tiles = new TileData[5];
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i] = NewTile(0.6f, 0.6f, 0.2f, 100);
                tiles[i].tileIndex = i;
            }
            var center = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 10000f };
            EconomyManager economy = NewEconomy(tiles,
                new Dictionary<int, TradeCenter> { { 0, center } }, mapWidth: 5);

            Assert.AreEqual(1f, economy.GetAgricultureTransportMultiplier(0), 0f,
                "区域中心本地生产不获得额外奖励或运输惩罚");
            Assert.IsTrue(TradeRoutePathfinding.TryFindPath(tiles, 5, 4, 0,
                out var path, out var mode));
            Assert.IsTrue(TradeRoutePathfinding.TryCalculatePathCost(tiles, 5, path, mode, out float cost));
            float beforeRoad = economy.GetAgricultureTransportMultiplier(4);
            Assert.AreEqual(AgricultureTransportAccessibility.Multiplier(true, cost), beforeRoad, 0.0001f,
                "农业倍率必须来自同一条真实路径的逐段成本");

            tiles[1].roadLevel = GameEnums.RoadLevel.ImperialHighway;
            float afterRoad = economy.GetAgricultureTransportMultiplier(4);
            Assert.Greater(afterRoad, beforeRoad, "道路只能通过降低真实路径成本改善农业可达性");
            Assert.LessOrEqual(afterRoad, 1f, "运输不能额外增产");
        }

        [Test]
        public void AgricultureTransport_UnreachableTileDoesNotDeliverOrWearTools()
        {
            TileData[] tiles =
            {
                NewTile(0.6f, 0.6f, 0.2f, 100),
                NewTile(0.6f, 0.6f, 0.2f, 100)
            };
            tiles[0].nppInitialized = tiles[1].nppInitialized = true;
            tiles[1].passable = false;
            var center = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 100000f };
            center.inventory[AgricultureProductionFactors.FarmToolsGoodsId] = 10f;
            EconomyManager economy = NewEconomy(tiles,
                new Dictionary<int, TradeCenter> { { 0, center } }, mapWidth: 2);
            float baseYield = AgricultureYield.Compute(tiles[0]);

            economy.ProduceResources(360f);
            Assert.AreEqual(baseYield * 1.5f * 360f, center.inventory.GetValueOrDefault(0), 0.01f,
                "不可达地块不能向区域库存交付，中心本地生产仍继续");
            Assert.AreEqual(9.6f, center.inventory[AgricultureProductionFactors.FarmToolsGoodsId], 0.0001f,
                "不可达地块的劳动不得计入工具需求或磨损");

            tiles[1].passable = true;
            economy.InvalidateCropYieldCache();
            economy.ProduceResources();
            Assert.AreEqual(baseYield * 1.5f * 360f + baseYield * 3f,
                center.inventory.GetValueOrDefault(0), 0.01f,
                "路径恢复并失效缓存后，两个地块重新进入同一生产与工具体系");
        }

        [Test]
        public void Production_DoesNotBypassInventoryCapacity()
        {
            TileData[] tiles = { NewTile(1f, 1f, 1f, 1000) };
            var center = new TradeCenter { regionId = 0, inventoryCapacity = 1f };
            center.inventory[0] = 1f; // 已满仓
            EconomyManager economy = NewEconomy(tiles, new Dictionary<int, TradeCenter> { { 0, center } });

            // 直接走生产入口：DailyTick 会先按地区建筑重算容量，掩盖这里的容量约束。
            economy.ProduceResources();

            Assert.AreEqual(1f, center.GetTotalInventory(), 0.001f, "农业产出同样受仓储容量约束，不得超容");
        }
    }
}
