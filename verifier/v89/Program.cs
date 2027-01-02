using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.Units;

namespace ArmyModifierCheck
{
    /// <summary>D261 基线回归（D262 术语迁移后按“军务修正/常设教范/临时军况”更新断言；D262 完整覆盖见 v90）。</summary>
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

        private static ArmyModifierState Active(string id, int days)
        {
            return new ArmyModifierState { modifierId = id, remainingDays = days };
        }

        private sealed class JsonTerrain
        {
            public int terrain { get; set; }
            public float powerBonus { get; set; }
            public float speedBonus { get; set; }
            public float supplyConsumptionDelta { get; set; }
        }

        private sealed class JsonDef
        {
            public string modifierId { get; set; }
            public string displayName { get; set; }
            public bool permanent { get; set; }
            public bool isSpecialization { get; set; }
            public int terrain { get; set; }
            public int context { get; set; }
            public int defaultDurationDays { get; set; }
            public float treasuryCost { get; set; }
            public float minTraining { get; set; }
            public float powerBonus { get; set; }
            public float speedBonus { get; set; }
            public float supplyConsumptionDelta { get; set; }
            public List<JsonTerrain> terrainOverrides { get; set; }
        }

        private sealed class JsonWrapper
        {
            public List<JsonDef> modifiers { get; set; }
        }

        private static UnitCultureProfile ProfileOf(string[] traditions, string ethos)
        {
            var effects = new List<KeyValuePair<string, float>>();
            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Tradition/Traditions.json"))))
            {
                foreach (JsonElement item in doc.RootElement.GetProperty("traditions").EnumerateArray())
                {
                    string id = item.GetProperty("traditionId").GetString();
                    if (Array.IndexOf(traditions, id) < 0) continue;
                    foreach (JsonElement e in item.GetProperty("effects").EnumerateArray())
                        effects.Add(new KeyValuePair<string, float>(e.GetProperty("key").GetString(), e.GetProperty("value").GetSingle()));
                }
            }
            if (!string.IsNullOrEmpty(ethos))
            {
                using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Ethos/Ethos.json"))))
                {
                    foreach (JsonElement item in doc.RootElement.GetProperty("ethos").EnumerateArray())
                    {
                        if (item.GetProperty("ethosId").GetString() != ethos) continue;
                        foreach (JsonElement e in item.GetProperty("effects").EnumerateArray())
                            effects.Add(new KeyValuePair<string, float>(e.GetProperty("key").GetString(), e.GetProperty("value").GetSingle()));
                    }
                }
            }
            return UnitCultureProfile.FromEffects(effects);
        }

        private static void LoadUnits()
        {
            string path = Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Unit/Units.json");
            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path)))
            {
                var list = new List<UnitContentDef>();
                foreach (JsonElement e in doc.RootElement.GetProperty("units").EnumerateArray())
                {
                    list.Add(new UnitContentDef
                    {
                        unitId = e.GetProperty("unitId").GetInt32(),
                        unitName = e.GetProperty("unitName").GetString(),
                        category = e.GetProperty("category").GetInt32(),
                        tier = e.GetProperty("tier").GetInt32(),
                        tacticalRole = e.GetProperty("tacticalRole").GetInt32(),
                        countersRole = e.GetProperty("countersRole").GetInt32(),
                        counterStrength = e.GetProperty("counterStrength").GetSingle(),
                        armor = e.GetProperty("armor").GetSingle(),
                        armorPenetration = e.GetProperty("armorPenetration").GetSingle(),
                        shock = e.GetProperty("shock").GetSingle(),
                        brace = e.GetProperty("brace").GetSingle(),
                        cargoCapacity = e.GetProperty("cargoCapacity").GetSingle(),
                        meleeAttack = e.GetProperty("meleeAttack").GetSingle(),
                        rangedAttack = e.GetProperty("rangedAttack").GetSingle(),
                        defense = e.GetProperty("defense").GetSingle(),
                        morale = e.GetProperty("morale").GetSingle(),
                        speed = e.GetProperty("speed").GetSingle(),
                        supplyConsumption = e.GetProperty("supplyConsumption").GetSingle(),
                        manpowerCost = e.GetProperty("manpowerCost").GetSingle()
                    });
                }
                UnitCatalog.ResetContent();
                UnitCatalog.LoadFromContent(list);
            }
        }

        private static void ValidateJsonAndCatalog()
        {
            string path = Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Unit/ArmyModifiers.json");
            Check(File.Exists(path), "缺少 ArmyModifiers.json");
            var wrapper = JsonSerializer.Deserialize<JsonWrapper>(File.ReadAllText(path));
            Check(wrapper != null && wrapper.modifiers != null && wrapper.modifiers.Count == 27, "ArmyModifiers.json 应有 27 条");
            ArmyModifierCatalog.ResetContent();
            Check(ArmyModifierCatalog.All.Count == 27, "目录默认应有 27 条");
            var seen = new HashSet<string>();
            foreach (JsonDef row in wrapper.modifiers)
            {
                Check(!string.IsNullOrEmpty(row.modifierId) && seen.Add(row.modifierId), "modifierId 为空或重复");
                Check(ArmyModifierCatalog.TryGet(row.modifierId, out ArmyModifierDef def), "目录缺少: " + row.modifierId);
                Check(def.Permanent == row.permanent && def.IsSpecialization == row.isSpecialization && def.Terrain == row.terrain && def.Context == row.context && def.DefaultDurationDays == row.defaultDurationDays, "基础字段不一致: " + row.modifierId);
                Near(row.powerBonus, def.PowerBonus, 0.0001f, "基础战力不一致: " + row.modifierId);
                Near(row.speedBonus, def.SpeedBonus, 0.0001f, "基础速度不一致: " + row.modifierId);
                Near(row.supplyConsumptionDelta, def.SupplyConsumptionDelta, 0.0001f, "基础补给不一致: " + row.modifierId);
                Check(row.terrain >= -1 && row.terrain <= 8, "terrain 越界");
            }
            Check(ArmyModifierCatalog.All["mountain_specialist"].IsSpecialization, "mountain_specialist 应为地形专精");
            Check(!ArmyModifierCatalog.All["combined_arms_doctrine"].IsSpecialization, "combined_arms_doctrine 应是通用教范");
        }

        private static void ValidateSlotsAndDuration()
        {
            var docs = new List<string>();
            Check(ArmyModifierRules.AddDoctrine(docs, "mountain_specialist", out string reason) && reason == "", "可加入山地专精");
            Check(!ArmyModifierRules.AddDoctrine(docs, "mountain_specialist", out reason) && reason == "已拥有该教范", "重复加入拒绝");
            Check(!ArmyModifierRules.AddDoctrine(docs, "forced_march", out reason) && reason == "不是常设教范", "短期军况不可当教范");
            Check(ArmyModifierRules.AddDoctrine(docs, "combined_arms_doctrine", out reason), "可加入协同战法");
            Check(ArmyModifierRules.AddDoctrine(docs, "logistics_doctrine", out reason), "可加入辎重教范");
            Check(!ArmyModifierRules.AddDoctrine(docs, "rapid_march_doctrine", out reason) && reason == "教范槽已满", "第 4 个教范拒绝");
            Check(ArmyModifierRules.RemoveDoctrine(docs, "logistics_doctrine"), "可移除教范");
            Check(!ArmyModifierRules.AddDoctrine(docs, "plain_specialist", out reason) && reason == "地形专精槽已满", "第二地形专精拒绝");
            Check(ArmyModifierRules.AddDoctrine(docs, "rapid_march_doctrine", out reason), "补入普通教范");
            Check(docs.Count == 3, "教范槽应为 3");

            var active = new List<ArmyModifierState>();
            Check(ArmyModifierRules.ApplyCondition(active, "mountain_adaptation", 0, out reason) && active[0].remainingDays == 14, "地形适应默认 14 天");
            Check(!ArmyModifierRules.ApplyCondition(active, "desert_adaptation", 0, out reason) && reason == "地形适应槽已满", "第二地形适应拒绝");
            Check(ArmyModifierRules.ApplyCondition(active, "mountain_adaptation", 30, out reason) && active[0].remainingDays == 30, "刷新可延长");
            Check(ArmyModifierRules.ApplyCondition(active, "forced_march", 0, out reason) && active[1].remainingDays == 20, "0 天用默认 20 天");
            Check(ArmyModifierRules.ApplyCondition(active, "victory_fervor", 0, out reason) && active[2].remainingDays == 15, "士气高涨 15 天");
            Check(ArmyModifierRules.ApplyCondition(active, "camp_fever", 0, out reason) && active[3].remainingDays == 30, "营中疫病 30 天");
            Check(!ArmyModifierRules.ApplyCondition(active, "mountain_specialist", 0, out reason) && reason == "不是临时军况", "教范不可当军况");
            Check(active.Count == 4, "军况应有 4 个");
            var ticking = new List<ArmyModifierState> { Active("victory_fervor", 2), Active("forced_march", 1) };
            Check(ArmyModifierRules.TickConditions(ticking) == 1 && ticking.Count == 1 && ticking[0].modifierId == "victory_fervor" && ticking[0].remainingDays == 1, "第 1 日到期 1 个");
            Check(ArmyModifierRules.TickConditions(ticking) == 1 && ticking.Count == 0, "第 2 日全部到期");
            Check(ArmyModifierRules.TickConditions(null) == 0, "null 安全");
            ArmyModifierCatalog.ResetContent();
            LoadUnits();
        }

        private static void ValidateBonuses()
        {
            GameEnums.TerrainCategory mountain = GameEnums.TerrainCategory.Mountain;
            GameEnums.TerrainCategory plain = GameEnums.TerrainCategory.Plain;
            GameEnums.TerrainCategory forest = GameEnums.TerrainCategory.Forest;
            var mountainDocs = new List<string> { "mountain_specialist" };
            var none = new List<string>();
            var noCond = new List<ArmyModifierState>();
            Near(1.25f, ArmyModifierRules.GetPowerMultiplier(mountainDocs, noCond, mountain), 0.0001f, "山地专精 Mountain 战力 +25%");
            Near(1.15f, ArmyModifierRules.GetSpeedMultiplier(mountainDocs, noCond, mountain), 0.0001f, "山地专精 Mountain 速度 +15%");
            Near(0.80f, ArmyModifierRules.GetSupplyMultiplier(mountainDocs, noCond, mountain), 0.0001f, "山地专精 Mountain 补给 -20%");
            Near(0.90f, ArmyModifierRules.GetPowerMultiplier(mountainDocs, noCond, plain), 0.0001f, "Plain 战力 -10%");
            Near(0.95f, ArmyModifierRules.GetSpeedMultiplier(mountainDocs, noCond, plain), 0.0001f, "Plain 速度 -5%");
            Near(1.05f, ArmyModifierRules.GetSupplyMultiplier(mountainDocs, noCond, plain), 0.0001f, "Plain 补给 +5%");
            Near(0.90f, ArmyModifierRules.GetPowerMultiplier(mountainDocs, noCond, forest), 0.0001f, "Forest 用基础惩罚");
            var mixed = new List<string> { "mountain_specialist", "combined_arms_doctrine" };
            Near(1.30f, ArmyModifierRules.GetPowerMultiplier(mixed, noCond, mountain), 0.0001f, "Mountain 专精+教范 +30%");
            Near(0.95f, ArmyModifierRules.GetPowerMultiplier(mixed, noCond, plain), 0.0001f, "Plain 专精+教范 -5%");
            var forced = new List<ArmyModifierState> { Active("forced_march", 20) };
            Near(0.90f, ArmyModifierRules.GetPowerMultiplier(none, forced, plain), 0.0001f, "强行军战力 -10%");
            Near(1.20f, ArmyModifierRules.GetSpeedMultiplier(none, forced, plain), 0.0001f, "强行军速度 +20%");
            Near(1.25f, ArmyModifierRules.GetSupplyMultiplier(none, forced, plain), 0.0001f, "强行军补给 +25%");
            var fervor = new List<ArmyModifierState> { Active("victory_fervor", 15) };
            Near(1.10f, ArmyModifierRules.GetPowerMultiplier(none, fervor, plain), 0.0001f, "士气高涨 +10%");
            var fever = new List<ArmyModifierState> { Active("camp_fever", 30) };
            Near(0.85f, ArmyModifierRules.GetPowerMultiplier(none, fever, plain), 0.0001f, "疫病战力 -15%");
            Near(0.90f, ArmyModifierRules.GetSpeedMultiplier(none, fever, plain), 0.0001f, "疫病速度 -10%");
            Near(1.05f, ArmyModifierRules.GetSupplyMultiplier(none, fever, plain), 0.0001f, "疫病补给 +5%");
            var expired = new List<ArmyModifierState> { Active("forced_march", 0), Active("victory_fervor", -3), Active("unknown", 10) };
            Near(0.90f, ArmyModifierRules.GetPowerMultiplier(mountainDocs, expired, plain), 0.0001f, "过期/未知不叠加");
            // 封顶
            var caps = new List<ArmyModifierContentDef>
            {
                new ArmyModifierContentDef { modifierId = "cap_pos", displayName = "上限测试+", permanent = true, powerBonus = 0.30f, speedBonus = 0.30f, supplyConsumptionDelta = 0.30f },
                new ArmyModifierContentDef { modifierId = "cap_neg", displayName = "上限测试-", permanent = false, defaultDurationDays = 5, powerBonus = -0.60f, speedBonus = -0.60f, supplyConsumptionDelta = -0.60f }
            };
            ArmyModifierCatalog.LoadFromContent(caps);
            Near(1.40f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "mountain_specialist", "cap_pos" }, noCond, mountain), 0.0001f, "战力封顶 +40%");
            Near(1.40f, ArmyModifierRules.GetSpeedMultiplier(new List<string> { "mountain_specialist", "cap_pos" }, noCond, mountain), 0.0001f, "速度封顶 +40%");
            Near(1.10f, ArmyModifierRules.GetSupplyMultiplier(new List<string> { "mountain_specialist", "cap_pos" }, noCond, mountain), 0.0001f, "补给 -.20+.30=+.10");
            var neg = new List<ArmyModifierState> { Active("camp_fever", 5), Active("forced_march", 5), Active("cap_neg", 5) };
            ArmyModifierRules.ResolveBonuses(none, neg, plain, out float p, out float s, out float c);
            Near(-0.40f, p, 0.0001f, "负向战力封顶 -40%");
            Near(-0.40f, s, 0.0001f, "负向速度封顶 -40%");
            Near(-0.30f, c, 0.0001f, "负向补给 -30%");
            var negDocs = new List<string> { "cap_neg" };
            ArmyModifierRules.ResolveBonuses(negDocs, noCond, plain, out p, out s, out c);
            Near(0f, p, 0.0001f, "临时定义不能作为教范生效");
            ArmyModifierCatalog.ResetContent();
            LoadUnits();
        }

        private static void ValidateCultureVsSpecialization()
        {
            LoadUnits();
            UnitCultureProfile laethis = ProfileOf(new[] { "trad_agrarian_rites", "trad_craft_guild", "trad_ancestor_cult", "trad_valley_elite" }, "ethos_scholarly");
            var roster = new Dictionary<int, float> { { 101, 10f } };
            GameEnums.TerrainCategory mountain = GameEnums.TerrainCategory.Mountain;
            GameEnums.TerrainCategory plain = GameEnums.TerrainCategory.Plain;
            float baseMountain = UnitCombatRules.EvaluatePower(roster, null, UnitCatalog.All, mountain);
            float basePlain = UnitCombatRules.EvaluatePower(roster, null, UnitCatalog.All, plain);
            Near(baseMountain, basePlain, 0.0001f, "101 基础战力不因地形改变");
            float cultureMountain = UnitCombatRules.EvaluatePower(roster, null, UnitCatalog.All, mountain, laethis);
            Near(baseMountain * 1.15f, cultureMountain, 0.001f, "Laethis 文化 +15% 全域生效");
            Near(1.15f, laethis.GetPowerMultiplier(UnitCatalog.All[101]), 0.0001f, "文化乘区与地形无关");
            var noCond = new List<ArmyModifierState>();
            var mountainDocs = new List<string> { "mountain_specialist" };
            float withTraitMountain = cultureMountain * ArmyModifierRules.GetPowerMultiplier(mountainDocs, noCond, mountain);
            float withTraitPlain = UnitCombatRules.EvaluatePower(roster, null, UnitCatalog.All, plain, laethis) * ArmyModifierRules.GetPowerMultiplier(mountainDocs, noCond, plain);
            Near(baseMountain * 1.15f * 1.25f, withTraitMountain, 0.002f, "文化×特化：山地 1.15×1.25=1.4375");
            Near(basePlain * 1.15f * 0.90f, withTraitPlain, 0.002f, "文化×特化：平原 1.15×0.90=1.035");
            Check(withTraitMountain / cultureMountain > 1.24f && withTraitMountain / cultureMountain < 1.26f, "山地专精相对文化加成额外约 +25%");
            Check(withTraitPlain / cultureMountain < 0.91f, "山地专精出山约 -10% 代价");
            var steel = new Dictionary<int, float> { { 102, 10f } };
            float steelBase = UnitCombatRules.EvaluatePower(steel, null, UnitCatalog.All, mountain);
            float steelCulture = UnitCombatRules.EvaluatePower(steel, null, UnitCatalog.All, mountain, laethis);
            Near(steelBase * 1.15f, steelCulture, 0.001f, "文化传统对 102 同样 +15%");
        }

        private static void ValidateSources()
        {
            string army = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/Army.cs");
            Check(army.Contains("List<string> doctrineIds") && army.Contains("List<ArmyModifierState> conditions"), "Army 应存教范与军况");
            Check(army.Contains("ArmyModifierRules.GetPowerMultiplier(doctrineIds, conditions, terrain, context)"), "Army 战力接入军务修正");
            Check(army.Contains("ArmyModifierRules.GetSupplyMultiplier(doctrineIds, conditions, currentTerrain, currentContext)"), "Army 补给接入军务修正");
            Check(army.Contains("ArmyModifierRules.GetSpeedMultiplier(doctrineIds, conditions, GetCurrentTerrain(tiles), GetCurrentContext(tiles))"), "Army 行军接入军务修正");
            Check(army.Contains("TickConditions(conditions)"), "Army 日结倒计时军况");
            Check(army.Contains("TryAcquireDoctrine") && army.Contains("TryAcquireCondition"), "Army 提供采购入口");
            string save = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/ArmySaveData.cs");
            Check(save.Contains("public string[] doctrineIds") && save.Contains("public string[] conditionIds") && save.Contains("public int[] conditionDays"), "ArmySaveData 持久化新字段");
            Check(save.Contains("army.doctrineIds") && save.Contains("army.conditions"), "ArmySaveData 读写 Army 新字段");
            string index = ReadSource("MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/ContentDefinitionIndex.cs");
            Check(index.Contains("Unit/ArmyModifiers.json") && index.Contains("ArmyModifierCatalog.LoadFromContent(parsed)") && index.Contains("ArmyModifierCatalog.ResetContent()"), "ContentDefinitionIndex 加载 ArmyModifiers.json");
            string rules = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/ArmyModifierRules.cs");
            Check(rules.Contains("MaxDoctrines = 3") && rules.Contains("MaxSpecializations = 1") && rules.Contains("MaxConditions = 8") && rules.Contains("MaxTerrainAdaptations = 1"), "规则常量缺失");
            Check(rules.Contains("PowerBonusCap = 0.40f") && rules.Contains("SpeedBonusCap = 0.40f") && rules.Contains("SupplyDeltaCap = 0.40f"), "封顶常量缺失");
            Check(!army.Contains("Regiment") && !army.Contains("Battalion"), "不引入团/营级编制");
        }

        private static int Main()
        {
            _root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
            if (string.IsNullOrEmpty(_root)) _root = Directory.GetCurrentDirectory();
            ValidateJsonAndCatalog();
            LoadUnits();
            ValidateSlotsAndDuration();
            ValidateBonuses();
            ValidateCultureVsSpecialization();
            ValidateSources();
            Console.WriteLine("ARMY_MODIFIER_CHECK_OK assertions=" + _assertions);
            return 0;
        }
    }
}
