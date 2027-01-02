using MyriadCreation.Core.Enums;

namespace MyriadCreation.Core.Data
{
    /// <summary>
    /// D263：从 92 个生物群系（BiomeType）与水陆/水文状态确定性归类为 9 个地形类别（TerrainCategory）。
    /// 地形类别是“类别映射”而不是群系本身；运行时优先读取 Biomes.json 的 terrainCategory 覆盖值（Mod 可改），
    /// 本处的 switch 表是未加载内容/纯核心测试时的同值兜底（v91 逐条核对 92 个群系）。
    /// 设防/攻城不是地形类别，见 ArmyModifierContext.Fortified 与 IsFortified。
    /// </summary>
    public static class TerrainCategoryRules
    {
        /// <summary>群系兜底映射；全部 92 个 BiomeType 都有唯一类别。</summary>
        public static GameEnums.TerrainCategory ClassifyBiome(GameEnums.BiomeType biome)
        {
            switch (biome)
            {
                // —— 平原/开阔地：盆地、草原、绿洲、地峡、低地 ——
                case GameEnums.BiomeType.AlluvialPlain:
                case GameEnums.BiomeType.GreatRiverPlain:
                case GameEnums.BiomeType.Delta:
                case GameEnums.BiomeType.Interfluvial:
                case GameEnums.BiomeType.SedimentaryBasin:
                case GameEnums.BiomeType.PiedmontBasin:
                case GameEnums.BiomeType.EnclosedBasin:
                case GameEnums.BiomeType.VolcanicAshPlain:
                case GameEnums.BiomeType.PluvialFan:
                case GameEnums.BiomeType.CoastalLowland:
                case GameEnums.BiomeType.Savanna:
                case GameEnums.BiomeType.DesertOasis:
                case GameEnums.BiomeType.TemperateGrassland:
                case GameEnums.BiomeType.LandBridgeIsthmus:
                case GameEnums.BiomeType.Parkland:
                case GameEnums.BiomeType.HotSpringOasis:
                    return GameEnums.TerrainCategory.Plain;

                // —— 森林/林地（含灌丛与林缘） ——
                case GameEnums.BiomeType.BorealForest:
                case GameEnums.BiomeType.DeciduousForest:
                case GameEnums.BiomeType.EvergreenForest:
                case GameEnums.BiomeType.MonsoonForest:
                case GameEnums.BiomeType.TropicalRainforest:
                case GameEnums.BiomeType.TropicalMonsoon:
                case GameEnums.BiomeType.CloudForest:
                case GameEnums.BiomeType.TropicalSeasonalForest:
                case GameEnums.BiomeType.TemperateMixedForest:
                case GameEnums.BiomeType.MediterraneanScrub:
                    return GameEnums.TerrainCategory.Forest;

                // —— 山地：褶皱/高山/岩溶/峰林/峡湾（陡峭、起伏大、通道受限） ——
                case GameEnums.BiomeType.FoldMountains:
                case GameEnums.BiomeType.HighMountains:
                case GameEnums.BiomeType.KarstMountains:
                case GameEnums.BiomeType.Fjord:
                case GameEnums.BiomeType.TowerKarst:
                    return GameEnums.TerrainCategory.Mountain;

                // —— 湿地：沼泽、盐沼、潮滩、苔原湿地、热喀斯特 ——
                case GameEnums.BiomeType.WetMarshPlain:
                case GameEnums.BiomeType.Swamp:
                case GameEnums.BiomeType.PlateauMarsh:
                case GameEnums.BiomeType.CoastalSaltMarsh:
                case GameEnums.BiomeType.Mangrove:
                case GameEnums.BiomeType.RiverSourceMarsh:
                case GameEnums.BiomeType.TidalFlat:
                case GameEnums.BiomeType.TundraWetland:
                case GameEnums.BiomeType.Thermokarst:
                    return GameEnums.TerrainCategory.Wetland;

                // —— 荒漠/干旱地：沙漠、戈壁、盐漠、恶地、沙海、半干旱灌丛 ——
                case GameEnums.BiomeType.InlandAridBasin:
                case GameEnums.BiomeType.HotDesert:
                case GameEnums.BiomeType.InlandDesert:
                case GameEnums.BiomeType.ColdDesert:
                case GameEnums.BiomeType.CoastalDesert:
                case GameEnums.BiomeType.SemiAridShrubland:
                case GameEnums.BiomeType.SaltDesert:
                case GameEnums.BiomeType.GravelGobi:
                case GameEnums.BiomeType.Yardang:
                case GameEnums.BiomeType.BadlandsDesert:
                case GameEnums.BiomeType.ErgSea:
                    return GameEnums.TerrainCategory.Desert;

                // —— 丘陵/高地（含黄土高原、破碎高原、劣地、裂谷、低山） ——
                case GameEnums.BiomeType.LoessPlateau:
                case GameEnums.BiomeType.LoessKarst:
                case GameEnums.BiomeType.LowHills:
                case GameEnums.BiomeType.BrokenPlateau:
                case GameEnums.BiomeType.ErodedBadlands:
                case GameEnums.BiomeType.RiftValley:
                    return GameEnums.TerrainCategory.Hill;

                // —— 寒地：冰盖、冰川、冻原、高山草甸、永久冻土、冰川谷、间歇泉区 ——
                case GameEnums.BiomeType.IceSheet:
                case GameEnums.BiomeType.MountainGlacier:
                case GameEnums.BiomeType.Tundra:
                case GameEnums.BiomeType.AlpineMeadow:
                case GameEnums.BiomeType.PermafrostPlateau:
                case GameEnums.BiomeType.GlacialValley:
                case GameEnums.BiomeType.GeyserField:
                    return GameEnums.TerrainCategory.Cold;

                // —— 海岸/水域：岛屿、礁、海湾、潟湖、河口、陆架/洋盆/海沟、极地海、湖 ——
                case GameEnums.BiomeType.VolcanicIslands:
                case GameEnums.BiomeType.ContinentalIslands:
                case GameEnums.BiomeType.CoralAtoll:
                case GameEnums.BiomeType.ContinentalIslet:
                case GameEnums.BiomeType.ImpactCraterAtoll:
                case GameEnums.BiomeType.VolcanicIslandArc:
                case GameEnums.BiomeType.EndorheicLake:
                case GameEnums.BiomeType.CoralReef:
                case GameEnums.BiomeType.KelpForest:
                case GameEnums.BiomeType.SeagrassMeadow:
                case GameEnums.BiomeType.HydrothermalVent:
                case GameEnums.BiomeType.AbyssalPlain:
                case GameEnums.BiomeType.OceanicTrench:
                case GameEnums.BiomeType.ContinentalShelf:
                case GameEnums.BiomeType.ContinentalSlope:
                case GameEnums.BiomeType.MidOceanRidge:
                case GameEnums.BiomeType.SeaMount:
                case GameEnums.BiomeType.Estuary:
                case GameEnums.BiomeType.Lagoon:
                case GameEnums.BiomeType.UpwellingZone:
                case GameEnums.BiomeType.PolarSea:
                case GameEnums.BiomeType.SeaIce:
                case GameEnums.BiomeType.CalderaLake:
                    return GameEnums.TerrainCategory.Coast;

                // —— 自定义群系默认平原；可在 Biomes.json 的 terrainCategory 中覆盖 ——
                case GameEnums.BiomeType.CustomBiome1:
                case GameEnums.BiomeType.CustomBiome2:
                case GameEnums.BiomeType.CustomBiome3:
                case GameEnums.BiomeType.CustomBiome4:
                case GameEnums.BiomeType.CustomBiome5:
                default:
                    return GameEnums.TerrainCategory.Plain;
            }
        }

        /// <summary>
        /// 地块级分类：不存在→Plain；非陆地→Coast（海洋/湖泊均为水域）；河流→River（水文覆盖优先于群系）；
        /// 否则优先使用内容表覆盖值 terrainCategoryOverride（0..8），再退化到 92 群系映射表。
        /// 注意：不读取 buildingLevels；设防/堡垒不是地形类别，由 <see cref="IsFortified"/> + ArmyModifierContext 处理。
        /// </summary>
        public static GameEnums.TerrainCategory Classify(bool exists, bool isLand, bool isRiver, GameEnums.BiomeType biome, int terrainCategoryOverride = -1)
        {
            if (!exists)
            {
                return GameEnums.TerrainCategory.Plain;
            }
            if (!isLand)
            {
                return GameEnums.TerrainCategory.Coast;
            }
            if (isRiver)
            {
                return GameEnums.TerrainCategory.River;
            }
            if (terrainCategoryOverride >= (int)GameEnums.TerrainCategory.Plain && terrainCategoryOverride <= (int)GameEnums.TerrainCategory.Coast)
            {
                return (GameEnums.TerrainCategory)terrainCategoryOverride;
            }
            return ClassifyBiome(biome);
        }

        /// <summary>设防/城防判定（与 DetectionContactService 的设防判定同源：buildingLevels[3]&gt;0）。</summary>
        public static bool IsFortified(int[] buildingLevels)
        {
            return buildingLevels != null && buildingLevels.Length > 3 && buildingLevels[3] > 0;
        }

        public static GameEnums.ArmyModifierContext GetContext(bool isFortified)
        {
            return isFortified ? GameEnums.ArmyModifierContext.Fortified : GameEnums.ArmyModifierContext.Field;
        }

        public static string GetDisplayName(GameEnums.TerrainCategory category)
        {
            switch (category)
            {
                case GameEnums.TerrainCategory.Plain: return "平原";
                case GameEnums.TerrainCategory.Forest: return "森林";
                case GameEnums.TerrainCategory.Mountain: return "山地";
                case GameEnums.TerrainCategory.River: return "河流";
                case GameEnums.TerrainCategory.Wetland: return "湿地";
                case GameEnums.TerrainCategory.Desert: return "荒漠";
                case GameEnums.TerrainCategory.Hill: return "丘陵";
                case GameEnums.TerrainCategory.Cold: return "寒地";
                case GameEnums.TerrainCategory.Coast: return "海岸/水域";
                default: return category.ToString();
            }
        }
    }
}
