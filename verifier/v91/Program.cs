using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.World.Terrain;

namespace TerrainDynamicsCheck
{
    internal static class Program
    {
        private static int _assertions;
        private static string _root;

        private static void Check(bool condition, string message)
        {
            _assertions++;
            if (!condition)
            {
                Console.Error.WriteLine("FAIL: " + message);
                Environment.Exit(1);
            }
        }

        private static void Near(float expected, float actual, float tolerance, string message)
        {
            Check(Math.Abs(expected - actual) <= tolerance, message + " (expected " + expected + ", got " + actual + ")");
        }

        private static string ReadSource(string relativePath)
        {
            string path = Path.Combine(_root, relativePath);
            Check(File.Exists(path), "缺少源码: " + relativePath);
            return File.ReadAllText(path);
        }

        private sealed class BiomeRow
        {
            public int biomeId { get; set; }
            public string name { get; set; }
            public int terrainCategory { get; set; }
            public bool isOcean { get; set; }
        }

        private sealed class BiomeWrapper
        {
            public List<BiomeRow> biomes { get; set; }
        }

        private static BiomeWrapper LoadBiomes()
        {
            string path = Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Biome/Biomes.json");
            Check(File.Exists(path), "缺少 Biomes.json");
            BiomeWrapper wrapper = JsonSerializer.Deserialize<BiomeWrapper>(File.ReadAllText(path));
            Check(wrapper != null && wrapper.biomes != null, "Biomes.json 解析失败");
            return wrapper;
        }

        private static void ValidateEnums()
        {
            string[] names = Enum.GetNames(typeof(GameEnums.TerrainCategory));
            Check(names.Length == 9, "TerrainCategory 应为 9 类");
            string[] expected = { "Plain", "Forest", "Mountain", "River", "Wetland", "Desert", "Hill", "Cold", "Coast" };
            for (int i = 0; i < expected.Length; i++)
            {
                Check((int)(GameEnums.TerrainCategory)Enum.Parse(typeof(GameEnums.TerrainCategory), expected[i]) == i, "TerrainCategory 序号: " + expected[i]);
                Check(names[i] == expected[i], "TerrainCategory 顺序: " + expected[i]);
            }
            Check((int)GameEnums.ArmyModifierContext.Field == 0 && (int)GameEnums.ArmyModifierContext.Fortified == 1, "ArmyModifierContext 0/1");
            Check(Enum.GetNames(typeof(GameEnums.ArmyModifierContext)).Length == 2, "ArmyModifierContext 并列野战/设防两态");
            string enums = ReadSource("MyriadCreation/Assets/Scripts/Core/MyriadCreation.Core.Enums/GameEnums.cs");
            Check(!enums.Contains("TerrainTacticType"), "旧 TerrainTacticType 应从 GameEnums 删除");
            Check(!enums.Contains("enum TerrainTacticType") && !enums.Contains("TerrainCategory.Fortress") && !enums.Contains("TerrainCategory.Amphibious"), "地形枚举不应再有 Fortress/Amphibious");
            string[] display = { "平原", "森林", "山地", "河流", "湿地", "荒漠", "丘陵", "寒地", "海岸/水域" };
            var seen = new HashSet<string>();
            for (int i = 0; i < 9; i++)
            {
                string d = TerrainCategoryRules.GetDisplayName((GameEnums.TerrainCategory)i);
                Check(d == display[i] && seen.Add(d), "地形显示名: " + i + " -> " + d);
            }
        }

        private static void ValidateBiomeMapping()
        {
            BiomeWrapper wrapper = LoadBiomes();
            Check(wrapper.biomes.Count == 92, "Biomes.json 应有 92 条，实际 " + wrapper.biomes.Count);
            int[] expectedCounts = { 21, 10, 5, 0, 9, 11, 6, 7, 23 };
            int[] counts = new int[9];
            var seen = new HashSet<int>();
            foreach (BiomeRow row in wrapper.biomes)
            {
                Check(row.biomeId >= 0 && row.biomeId < 92 && seen.Add(row.biomeId), "biomeId 越界/重复: " + row.biomeId);
                Check(row.terrainCategory >= 0 && row.terrainCategory <= 8, "terrainCategory 越界: " + row.biomeId);
                counts[row.terrainCategory]++;
                GameEnums.TerrainCategory mapped = TerrainCategoryRules.ClassifyBiome((GameEnums.BiomeType)row.biomeId);
                Check((int)mapped == row.terrainCategory, "Biomes.json 与 C# 群系映射不一致: " + row.biomeId + " " + row.name + " json=" + row.terrainCategory + " cs=" + (int)mapped);
            }
            Check(seen.Count == 92, "biomeId 应覆盖 0..91");
            for (int i = 0; i < 9; i++)
            {
                Check(counts[i] == expectedCounts[i], "地形类别分布不符 " + (GameEnums.TerrainCategory)i + ": " + counts[i] + " / " + expectedCounts[i]);
            }
            Check(counts[(int)GameEnums.TerrainCategory.River] == 0, "无群系直接映射 River（River 是水文覆盖）");
            string def = ReadSource("MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Biome/BiomeDef.cs");
            Check(def.Contains("public int terrainCategory = -1;"), "BiomeDef 应含 terrainCategory 覆盖字段");
            string reg = ReadSource("MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Biome/BiomeRegistry.cs");
            Check(reg.Contains("GetTerrainCategory"), "BiomeRegistry 应提供 GetTerrainCategory");
            string rules = ReadSource("MyriadCreation/Assets/Scripts/Core/MyriadCreation.Core.Data/TerrainCategoryRules.cs");
            Check(!rules.Contains("buildingLevels[3]") || rules.Contains("IsFortified"), "TerrainCategoryRules 的设防判定应独立为 IsFortified");
            Check(rules.Contains("ClassifyBiome") && rules.Contains("terrainCategoryOverride"), "TerrainCategoryRules 应含群系兜底与覆盖值");
        }

        private static void ValidateTileClassification()
        {
            Check(TerrainCategoryRules.Classify(false, false, true, GameEnums.BiomeType.HotDesert, 4) == GameEnums.TerrainCategory.Plain, "不存在地块→Plain");
            Check(TerrainCategoryRules.Classify(true, false, false, GameEnums.BiomeType.HotDesert, 5) == GameEnums.TerrainCategory.Coast, "非陆地→Coast（覆盖值不改变水域）");
            Check(TerrainCategoryRules.Classify(true, true, true, GameEnums.BiomeType.BorealForest, 2) == GameEnums.TerrainCategory.River, "河流水文覆盖优先于群系");
            Check(TerrainCategoryRules.Classify(true, true, false, GameEnums.BiomeType.BorealForest, 7) == GameEnums.TerrainCategory.Cold, "内容覆盖值优先于群系");
            Check(TerrainCategoryRules.Classify(true, true, false, GameEnums.BiomeType.BorealForest, -1) == GameEnums.TerrainCategory.Forest, "无覆盖时用群系映射");
            Check(TerrainCategoryRules.Classify(true, true, false, GameEnums.BiomeType.BorealForest, 99) == GameEnums.TerrainCategory.Forest, "非法覆盖忽略");
            Check(TerrainCategoryRules.Classify(true, true, false, GameEnums.BiomeType.LowHills, -1) == GameEnums.TerrainCategory.Hill, "Loess/LowHills→Hill");
            Check(TerrainCategoryRules.Classify(true, true, false, GameEnums.BiomeType.Tundra, -1) == GameEnums.TerrainCategory.Cold, "Permafrost→Cold");
            Check(TerrainCategoryRules.Classify(true, false, false, GameEnums.BiomeType.CoralAtoll, -1) == GameEnums.TerrainCategory.Coast, "珊瑚礁→Coast");
            Check(TerrainCategoryRules.Classify(true, true, false, GameEnums.BiomeType.CustomBiome1, -1) == GameEnums.TerrainCategory.Plain, "自定义群系默认 Plain");

            Check(!TerrainCategoryRules.IsFortified(null), "null 建筑数组不设防");
            Check(!TerrainCategoryRules.IsFortified(new int[3]), "短于 4 的建筑数组不设防");
            Check(!TerrainCategoryRules.IsFortified(new[] { 0, 0, 0, 0 }), "buildingLevels[3]==0 不设防");
            Check(TerrainCategoryRules.IsFortified(new[] { 0, 0, 0, 1 }), "buildingLevels[3]>0 视为设防");
            Check(TerrainCategoryRules.GetContext(true) == GameEnums.ArmyModifierContext.Fortified, "设防→Fortified 情境");
            Check(TerrainCategoryRules.GetContext(false) == GameEnums.ArmyModifierContext.Field, "不设防→Field 情境");
        }

        private static void ValidateCryosphere()
        {
            Near(0.5f, CryosphereRules.FreezeCoverThreshold, 0.0001f, "封冻阈值 0.5");
            Near(-2.5f, CryosphereRules.RiverFreezingPointC, 0.0001f, "河流冰点");
            Near(-0.5f, CryosphereRules.LakeFreezingPointC, 0.0001f, "湖泊冰点");
            Near(-1.8f, CryosphereRules.SeaFreezingPointC, 0.0001f, "海洋冰点");
            Check(CryosphereRules.ClassifyWaterBody(true, false, false) == WaterBodyKind.River, "isRiver→River");
            Check(CryosphereRules.ClassifyWaterBody(false, true, false) == WaterBodyKind.None, "陆地→None");
            Check(CryosphereRules.ClassifyWaterBody(false, false, true) == WaterBodyKind.Lake, "内陆水体→Lake");
            Check(CryosphereRules.ClassifyWaterBody(false, false, false) == WaterBodyKind.Sea, "外部水体→Sea");
            Near(-2.5f, CryosphereRules.FreezingPoint(WaterBodyKind.River), 0.0001f, "FreezingPoint River");
            Near(-0.5f, CryosphereRules.FreezingPoint(WaterBodyKind.Lake), 0.0001f, "FreezingPoint Lake");
            Near(-1.8f, CryosphereRules.FreezingPoint(WaterBodyKind.Sea), 0.0001f, "FreezingPoint Sea");
            Near(0f, CryosphereRules.FreezingPoint(WaterBodyKind.None), 0.0001f, "FreezingPoint None");

            // 季节温度：北半球峰值约 0.55，南半球反转；内陆振幅大于海岸
            float northLandSummer = CryosphereRules.SeasonalTemperature(15f, 60f, 0.55f, true, false);
            float northLandWinter = CryosphereRules.SeasonalTemperature(15f, 60f, 0.05f, true, false);
            float northCoastSummer = CryosphereRules.SeasonalTemperature(15f, 60f, 0.55f, true, true);
            float southLandSummer = CryosphereRules.SeasonalTemperature(15f, -60f, 0.05f, true, false);
            float southLandWinter = CryosphereRules.SeasonalTemperature(15f, -60f, 0.55f, true, false);
            Near(33f, northLandSummer, 0.01f, "北纬60内陆夏季 ≈ 年均温+18");
            Near(-3f, northLandWinter, 0.01f, "北纬60内陆冬季 ≈ 年均温-18");
            Near(29f, northCoastSummer, 0.01f, "海岸振幅小于内陆");
            Near(33f, southLandSummer, 0.01f, "南半球季节相位反转（0.05 为夏）");
            Near(-3f, southLandWinter, 0.01f, "南半球 0.55 为冬");
            Check(CryosphereRules.SeasonalTemperature(15f, 0f, 0.55f, false, false) == 17f, "赤道振幅 2℃");

            // 初始冰盖与冻结/解冻推进
            Near(0f, CryosphereRules.InitialIceCover(-10f, WaterBodyKind.None), 0.0001f, "陆地无冰盖");
            Near(0f, CryosphereRules.InitialIceCover(-2.5f, WaterBodyKind.River), 0.0001f, "年温等于河流冰点无冰盖");
            Near(0.75f, CryosphereRules.InitialIceCover(-10f, WaterBodyKind.River), 0.0001f, "河流初始冰盖 ( -2.5+10)/10");
            Near(0f, CryosphereRules.InitialIceCover(-0.5f, WaterBodyKind.Lake), 0.0001f, "年温等于湖泊冰点无冰盖");
            Near(0.5f, CryosphereRules.InitialIceCover(-5.5f, WaterBodyKind.Lake), 0.0001f, "湖泊初始冰盖 0.5");
            Near(0.32f, CryosphereRules.InitialIceCover(-5f, WaterBodyKind.Sea), 0.0001f, "海洋初始冰盖 0.32");

            float riverIce = CryosphereRules.AdvanceIceCover(0f, -10f, -5f, WaterBodyKind.River, 10f);
            Near(0.5f, riverIce, 0.0001f, "河流阶跃 10 日冻结 0.05×10=0.5");
            Check(CryosphereRules.IsFrozen(riverIce), "冰盖 0.5 即封冻");
            Near(0.75f, CryosphereRules.AdvanceIceCover(riverIce, -10f, -5f, WaterBodyKind.River, 30f), 0.0001f, "持续低温冰盖收敛到目标 0.75");
            Near(0.35f, CryosphereRules.AdvanceIceCover(0.75f, 5f, -5f, WaterBodyKind.River, 5f), 0.0001f, "解冻速率 0.08×5=0.4");
            Check(!CryosphereRules.IsFrozen(0.35f), "冰盖 <0.5 解封");
            Near(0f, CryosphereRules.AdvanceIceCover(0f, -20f, 10f, WaterBodyKind.Sea, 30f), 0.0001f, "年均温>6℃ 海洋不封冻");
            Near(0f, CryosphereRules.AdvanceIceCover(0f, 10f, -5f, WaterBodyKind.River, 30f), 0.0001f, "河流解冻目标 0");
            Check(!CryosphereRules.IsFrozen(0.49f) && CryosphereRules.IsFrozen(0.5f), "封冻阈值边界 0.5");

            Near(0f, CryosphereRules.InitialSnowCover(2f, 500f, true), 0.0001f, "年温≥2℃ 无初始积雪");
            Near(1f, CryosphereRules.InitialSnowCover(-10f, 500f, true), 0.0001f, "严寒初始积雪 1");
            Near(0.5f, CryosphereRules.InitialSnowCover(-10f, 50f, true), 0.0001f, "少降水(<100mm)积雪减半");
            Near(0f, CryosphereRules.InitialSnowCover(-10f, 500f, false), 0.0001f, "非陆地不积雪");
            float snow = CryosphereRules.AdvanceSnowCover(0f, -8f, 500f, true, 10f);
            Near(0.6f, snow, 0.0001f, "积雪 10 日累积 0.06×10");
            Near(0.25f, CryosphereRules.AdvanceSnowCover(snow, 5f, 500f, true, 5f), 0.0001f, "积雪 5 日融化 0.07×5");
            Near(0f, CryosphereRules.AdvanceSnowCover(snow, 5f, 500f, false, 5f), 0.0001f, "非陆地积雪恒 0");

            string frozen = CryosphereRules.DescribeState(-5f, 0.8f, 0.7f, WaterBodyKind.Lake);
            Check(frozen.Contains("气温-5.0℃") && frozen.Contains("封冻"), "DescribeState 封冻: " + frozen);
            Check(CryosphereRules.DescribeState(0f, 0f, 0.2f, WaterBodyKind.River).Contains("初冻/融冰"), "DescribeState 初冻");
            Check(CryosphereRules.DescribeState(10f, 0f, 0f, WaterBodyKind.Sea).Contains("开阔水面"), "DescribeState 开阔");
            Check(CryosphereRules.DescribeState(10f, 0.6f, 0f, WaterBodyKind.None).Contains("积雪"), "DescribeState 积雪");
            Check(CryosphereRules.DescribeState(10f, 0.1f, 0f, WaterBodyKind.None).Contains("薄雪"), "DescribeState 薄雪");
            Check(CryosphereRules.DescribeState(10f, 0f, 0f, WaterBodyKind.None).Contains("无雪"), "DescribeState 无雪");
        }

        private static void ValidateGeology()
        {
            Check(GeologicalChangeRules.EpochYears == 100, "地质纪元 100 年");
            Near(0.0005f, GeologicalChangeRules.ClimateDirtyDelta, 0.000001f, "气候脏块阈值 0.0005");
            Near(0.5f, GeologicalChangeRules.NextLandElevation(0.5f, 0f, 0f, false, false, 100), 0.000001f, "无抬升/无侵蚀/无沉积保持高程");
            float boundary = GeologicalChangeRules.NextLandElevation(0.5f, 0f, 0f, false, true, 100);
            float noBoundary = GeologicalChangeRules.NextLandElevation(0.5f, 0f, 0f, false, false, 100);
            Near(0.5015f, boundary, 0.000001f, "板块边界百年抬升 0.0015");
            Near(0f, boundary - noBoundary - 0.0015f, 0.000001f, "边界相对非边界 +0.0015");
            float steepWet = GeologicalChangeRules.NextLandElevation(0.5f, 45f, 1200f, false, false, 100);
            Near(0.4993f, steepWet, 0.000001f, "45°+1200mm 百年侵蚀 0.0007");
            float gentleDry = GeologicalChangeRules.NextLandElevation(0.5f, 10f, 200f, false, false, 100);
            Check(steepWet < gentleDry && gentleDry < 0.5f, "坡度×降水越高侵蚀越多");
            float riverLow = GeologicalChangeRules.NextLandElevation(0.2f, 0f, 0f, true, false, 100);
            Near(0.2004f, riverLow, 0.000001f, "低地河流百年沉积 0.0004");
            float riverHigh = GeologicalChangeRules.NextLandElevation(0.5f, 0f, 0f, true, false, 100);
            Near(0.5f, riverHigh, 0.000001f, "elevation≥0.45 河流无沉积");
            Near(1f, GeologicalChangeRules.NextLandElevation(1f, 0f, 0f, false, true, 100), 0.000001f, "高程上限钳到 1");
            Near(0.02f, GeologicalChangeRules.NextLandElevation(0.001f, 0f, 0f, false, false, 100), 0.000001f, "陆地下限钳到 0.02");
            Near(0.02f, GeologicalChangeRules.NextLandElevation(0.001f, 0f, 0f, false, false, 0), 0.000001f, "years=0 仍钳制下限");
            Near(1f, GeologicalChangeRules.NextLandElevation(2f, 0f, 0f, false, false, 0), 0.000001f, "years=0 仍钳制上限");
            float halfCenturyUplift = GeologicalChangeRules.NextLandElevation(0.5f, 0f, 0f, false, true, 50);
            Near(0.50075f, halfCenturyUplift, 0.000001f, "50 年按 0.5 纪元线性缩放");
            Check(!GeologicalChangeRules.ShouldMarkClimateDirty(0.5f, 0.5004f), "变化 <0.0005 不标脏");
            Check(GeologicalChangeRules.ShouldMarkClimateDirty(0.5f, 0.5005f), "变化 ≥0.0005 标脏");

            TileData[] tiles = NewEpochTiles();
            var changed = new List<int>();
            int count = GeologicalDynamics.ApplyEpoch(tiles, GeologicalChangeRules.EpochYears, changed);
            float expected0 = GeologicalChangeRules.NextLandElevation(0.5f, 30f, 1000f, false, true, 100);
            Check(count == 2 && changed.Count == 2 && changed.Contains(0) && changed.Contains(3), "ApplyEpoch 应改 2 块陆地");
            Near(expected0, tiles[0].elevation01, 0.000001f, "tiles[0] 高程按规则演化");
            Check(tiles[0].elevation01 > 0.5f, "tiles[0] 边界抬升大于侵蚀");
            Near(0.9f, tiles[1].elevation01, 0.000001f, "海洋高程不变");
            Near(0.5f, tiles[2].elevation01, 0.000001f, "不存在地块高程不变");
            Near(0.02f, tiles[3].elevation01, 0.000001f, "tiles[3] 钳到陆地下限 0.02");
            Check(GeologicalDynamics.ApplyEpoch(tiles, 0, changed) == 0 && changed.Count == 0, "years=0 不改写高程");
            Check(GeologicalDynamics.ApplyEpoch(null, 100, changed) == 0, "null tiles 安全");
            Check(GeologicalDynamics.ApplyEpoch(NewEpochTiles(), 100, null) == 2, "changedIndices 可为 null");

            TileData[] subtle = new TileData[1];
            subtle[0].exists = true; subtle[0].isLand = true; subtle[0].elevation01 = 0.5f;
            subtle[0].slopeDegree = 10f; subtle[0].annualPrecipMm = 200f;
            var subtleChanged = new List<int>();
            int subtleCount = GeologicalDynamics.ApplyEpoch(subtle, 100, subtleChanged);
            Check(subtleCount == 0 && subtleChanged.Count == 0, "低于脏块阈值不标脏");
            Check(subtle[0].elevation01 < 0.5f && subtle[0].elevation01 > 0.499f, "低于阈值仍应累积写入高程");
            TileData[] zeroTiles = NewEpochTiles();
            zeroTiles[3].elevation01 = 0.01f;
            Check(GeologicalDynamics.ApplyEpoch(zeroTiles, 0, null) == 0 && zeroTiles[3].elevation01 == 0.01f, "years=0 不改写高程");
        }

        private static TileData[] NewEpochTiles()
        {
            var tiles = new TileData[4];
            tiles[0].exists = true; tiles[0].isLand = true; tiles[0].elevation01 = 0.5f; tiles[0].slopeDegree = 30f; tiles[0].annualPrecipMm = 1000f; tiles[0].plateBoundary = true;
            tiles[1].exists = true; tiles[1].isLand = false; tiles[1].elevation01 = 0.9f; tiles[1].slopeDegree = 45f; tiles[1].annualPrecipMm = 1200f; tiles[1].plateBoundary = true;
            tiles[2].exists = false; tiles[2].elevation01 = 0.5f; tiles[2].slopeDegree = 45f; tiles[2].annualPrecipMm = 1200f; tiles[2].plateBoundary = true;
            tiles[3].exists = true; tiles[3].isLand = true; tiles[3].elevation01 = 0.01f; tiles[3].slopeDegree = 0f; tiles[3].annualPrecipMm = 0f;
            return tiles;
        }

        private static void ValidateSourceWiring()
        {
            string gameEnums = ReadSource("MyriadCreation/Assets/Scripts/Core/MyriadCreation.Core.Enums/GameEnums.cs");
            string tileData = ReadSource("MyriadCreation/Assets/Scripts/Core/MyriadCreation.Core.Data/TileData.cs");
            Check(tileData.Contains("public bool isLake;"), "TileData 应含 isLake");
            Check(tileData.Contains("public float iceCover01;") && tileData.Contains("public bool waterFrozen;") && tileData.Contains("public bool seasonalStateInitialized;") && tileData.Contains("public float snowCover01;") && tileData.Contains("public float currentTemp;"), "TileData 应含季节冰雪字段");
            Check(tileData.Contains("public int plateId;") && tileData.Contains("public bool plateBoundary;"), "TileData 应含板块字段");

            string climate = ReadSource("MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Climate/PlanetClimateSimulator.cs");
            Check(climate.Contains("ApplySeasonalCryosphere") && climate.Contains("CryosphereRules.SeasonalTemperature") && climate.Contains("CryosphereRules.AdvanceIceCover") && climate.Contains("CryosphereRules.AdvanceSnowCover") && climate.Contains("CryosphereRules.ClassifyWaterBody"), "PlanetClimateSimulator 应接入封冻/积雪");
            Check(climate.Contains("InitializeSeasonalState") && climate.Contains("seasonalStateInitialized"), "年度气候重算应初始化季节冰雪状态");
            string sea = ReadSource("MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Terrain/SeaLandGenerator.cs");
            Check(sea.Contains("bool isInlandLake = !touchesEdge;") && sea.Contains("_tiles[list[k]].isLake = isInlandLake;"), "SeaLandGenerator 应区分内陆湖与外部海");
            Check(sea.Contains("touchesEdge") && sea.Contains("_width - 1") && sea.Contains("_height - 1"), "内陆湖判定应检测地图边界");
            string terrainGen = ReadSource("MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Terrain/PlanetTerrainGenerator.cs");
            Check(terrainGen.Contains("reference.plateId = grid[i];") && terrainGen.Contains("reference.plateBoundary = plateBoundary[i];"), "PlanetTerrainGenerator 应写板块编号/边界");
            string sim = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Simulation.cs");
            Check(sim.Contains("geology.epoch.century") && sim.Contains("GeologicalDynamics.ApplyEpoch") && sim.Contains("GeologicalChangeRules.EpochYears"), "GameWorld.Simulation 应注册百年地质调度");
            Check(sim.Contains("_worldMapSimulation?.MarkClimateDirty(oldTile)") && sim.Contains("_worldMapSimulation?.MarkClimateDirty(newTile)"), "河流改道应标记气候脏块");
            Check(sim.Contains("_worldMapSimulation?.MarkClimateDirty(changed[gi])"), "地质纪元应标记气候脏块");

            string conditions = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/TerrainConditions.cs");
            Check(conditions.Contains("public bool IsWaterFrozen;") && conditions.Contains("if (IsWaterFrozen)"), "TerrainConditions 应含封冻状态与通行规则");
            Check(conditions.Contains("return IsLake ? 0.25f : 0.2f;"), "封冻湖面/海面应有冰面通行倍率");
            Check(conditions.Contains("if (IsWaterFrozen)\n\t\t{\n\t\t\treturn 0.65f;"), "封冻河流应改用冰面通行倍率");
            string transport = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/TransportUnit.cs");
            Check(transport.Contains("conditions.IsWaterFrozen ? 0.15f"), "TransportUnit 应允许冰面慢行而非必须船");
            string barrier = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/BarrierSystem.cs");
            Check(barrier.Contains("tile.waterFrozen ? 1.15f : 1.5f"), "BarrierSystem 封冻河流渡河惩罚应降低");
            string army = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/Army.cs");
            Check(army.Contains("TerrainCategoryRules.Classify") && army.Contains("TerrainCategoryRules.IsFortified") && army.Contains("GetTerrainContext"), "Army 应使用 TerrainCategoryRules 与设防情境");
            Check(army.Contains("ArmyModifierRules.GetPowerMultiplier(doctrineIds, conditions, terrain, context)"), "Army 战力按地形+情境结算");
            string modDef = ReadSource("MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Definitions/ArmyModifierDef.cs");
            Check(modDef.Contains("IsFortificationSpecialization") && modDef.Contains("IsContextSpecific"), "军务修正应区分攻坚/情境作用域");
            string json = File.ReadAllText(Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Unit/ArmyModifiers.json"));
            Check(json.Contains("\"modifierId\": \"siege_specialist\"") && json.Contains("\"modifierId\": \"siege_adaptation\"") && json.Contains("\"modifierId\": \"hill_specialist\"") && json.Contains("\"modifierId\": \"cold_adaptation\""), "ArmyModifiers.json 应含攻坚情境与丘陵/寒地/海岸条目");
            Check(!json.Contains("fortress_specialist") && !json.Contains("fortress_adaptation") && !json.Contains("amphibious_specialist") && !json.Contains("amphibious_adaptation"), "ArmyModifiers.json 不应残留要塞/两栖旧 id");
            string units = File.ReadAllText(Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Unit/Units.json"));
            Check(!units.Contains("\"terrain\": 7"), "Units.json 不应再有旧地形 7（应改为 Coast=8）");
            Check(units.Contains("\"terrain\": 8"), "Units.json 舰船应改用 Coast(8)");

            string[] allScripts = Directory.GetFiles(Path.Combine(_root, "MyriadCreation/Assets/Scripts"), "*.cs", SearchOption.AllDirectories);
            foreach (string file in allScripts)
            {
                string text = File.ReadAllText(file);
                Check(!text.Contains("TerrainTacticType"), "生产脚本残留旧 TerrainTacticType: " + Path.GetFileName(file));
                Check(!text.Contains("fortress_specialist") && !text.Contains("amphibious_specialist"), "生产脚本残留旧要塞/两栖 id: " + Path.GetFileName(file));
            }
        }

        private static int Main()
        {
            _root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
            if (string.IsNullOrEmpty(_root)) _root = Directory.GetCurrentDirectory();
            ValidateEnums();
            ValidateBiomeMapping();
            ValidateTileClassification();
            ValidateCryosphere();
            ValidateGeology();
            ValidateSourceWiring();
            Console.WriteLine("TERRAIN_DYNAMICS_CHECK_OK assertions=" + _assertions);
            return 0;
        }
    }
}
