using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.Units;

namespace ArmyModifierCheck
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

        private static ArmyModifierState Temp(string id, int days)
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
            public int defaultDurationDays { get; set; }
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
            string raw = File.ReadAllText(path);
            using (JsonDocument doc = JsonDocument.Parse(raw))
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
            Check(wrapper != null && wrapper.modifiers != null, "ArmyModifiers.json 解析失败");
            Check(wrapper.modifiers.Count == 5, "ArmyModifiers.json 应有 5 条，实际 " + wrapper.modifiers.Count);
            ArmyModifierCatalog.ResetContent();
            Check(ArmyModifierCatalog.All.Count == 5, "目录默认应有 5 条，实际 " + ArmyModifierCatalog.All.Count);
            var seen = new HashSet<string>();
            foreach (JsonDef row in wrapper.modifiers)
            {
                Check(!string.IsNullOrEmpty(row.modifierId) && seen.Add(row.modifierId), "modifierId 为空或重复: " + row.modifierId);
                Check(!string.IsNullOrEmpty(row.displayName), "displayName 为空: " + row.modifierId);
                Check(ArmyModifierCatalog.TryGet(row.modifierId, out ArmyModifierDef def), "目录缺少: " + row.modifierId);
                Check(def.Permanent == row.permanent && def.IsSpecialization == row.isSpecialization && def.DefaultDurationDays == row.defaultDurationDays, "基础字段不一致: " + row.modifierId);
                Near(row.powerBonus, def.PowerBonus, 0.0001f, "基础战力不一致: " + row.modifierId);
                Near(row.speedBonus, def.SpeedBonus, 0.0001f, "基础速度不一致: " + row.modifierId);
                Near(row.supplyConsumptionDelta, def.SupplyConsumptionDelta, 0.0001f, "基础补给不一致: " + row.modifierId);
                if (row.permanent)
                {
                    Check(row.defaultDurationDays == 0 && row.terrainOverrides != null, "长期特质持续应为0且有地形覆盖列表: " + row.modifierId);
                }
                else
                {
                    Check(row.defaultDurationDays > 0, "短期修正必须有默认天数: " + row.modifierId);
                    Check(!row.isSpecialization, "短期修正不能是专门兵种: " + row.modifierId);
                }
                Check(row.powerBonus >= -0.5f && row.powerBonus <= 0.5f && row.speedBonus >= -0.5f && row.speedBonus <= 0.5f && row.supplyConsumptionDelta >= -0.5f && row.supplyConsumptionDelta <= 0.5f, "单条修正数值超出 ±0.5: " + row.modifierId);
                Check(row.terrainOverrides != null && row.terrainOverrides.Count == (row.modifierId == "mountain_specialist" ? 1 : 0), "地形覆盖数不符: " + row.modifierId);
                foreach (JsonTerrain t in row.terrainOverrides ?? new List<JsonTerrain>())
                {
                    Check(Enum.IsDefined(typeof(GameEnums.TerrainTacticType), t.terrain), "非法地形 id: " + t.terrain);
                    Check(t.powerBonus >= -0.5f && t.powerBonus <= 0.5f && t.speedBonus >= -0.5f && t.speedBonus <= 0.5f && t.supplyConsumptionDelta >= -0.5f && t.supplyConsumptionDelta <= 0.5f, "地形覆盖数值超界: " + row.modifierId);
                }
            }
            Check(seen.Contains("mountain_specialist") && seen.Contains("combined_arms_doctrine") && seen.Contains("forced_march") && seen.Contains("victory_fervor") && seen.Contains("camp_fever"), "缺少示例特质/修正");
            Check(ArmyModifierCatalog.All["mountain_specialist"].IsSpecialization, "mountain_specialist 应为专门兵种特化");
            Check(!ArmyModifierCatalog.All["combined_arms_doctrine"].IsSpecialization, "combined_arms_doctrine 应是普通长期教范");
        }

        private static void ValidateSlotsAndDuration()
        {
            var traits = new List<string>();
            Check(ArmyModifierRules.AddPermanent(traits, "mountain_specialist", out string reason) && reason == "", "可加入山地战专精");
            Check(!ArmyModifierRules.AddPermanent(traits, "mountain_specialist", out reason) && reason == "已拥有该特质", "重复加入应被拒绝");
            Check(!ArmyModifierRules.AddPermanent(traits, "forced_march", out reason) && reason == "不是长期特质", "短期修正不可当长期特质");
            Check(!ArmyModifierRules.AddPermanent(traits, "not_exists", out reason), "未知 id 应被拒绝");
            Check(ArmyModifierRules.AddPermanent(traits, "combined_arms_doctrine", out reason), "可加入普通教范");
            // 注入测试定义：第二特化、更多普通永久、临时
            var extras = new List<ArmyModifierContentDef>
            {
                new ArmyModifierContentDef { modifierId = "test_spec2", displayName = "测试特化2", permanent = true, isSpecialization = true },
                new ArmyModifierContentDef { modifierId = "test_gen2", displayName = "测试教范2", permanent = true },
                new ArmyModifierContentDef { modifierId = "test_gen3", displayName = "测试教范3", permanent = true },
                new ArmyModifierContentDef { modifierId = "test_temp_power", displayName = "测试临时战力", permanent = false, defaultDurationDays = 5, powerBonus = 0.30f },
                new ArmyModifierContentDef { modifierId = "test_temp_speed", displayName = "测试临时速度", permanent = false, defaultDurationDays = 5, speedBonus = 0.30f },
                new ArmyModifierContentDef { modifierId = "test_temp_supply", displayName = "测试临时补给", permanent = false, defaultDurationDays = 5, supplyConsumptionDelta = 0.30f },
                new ArmyModifierContentDef { modifierId = "test_temp_neg", displayName = "测试临时负面", permanent = false, defaultDurationDays = 5, powerBonus = -0.40f, speedBonus = -0.40f, supplyConsumptionDelta = -0.40f },
                new ArmyModifierContentDef { modifierId = "test_temp_fill", displayName = "测试临时填充", permanent = false, defaultDurationDays = 5 },
                new ArmyModifierContentDef { modifierId = "test_temp_over", displayName = "测试临时超槽", permanent = false, defaultDurationDays = 5 }
            };
            ArmyModifierCatalog.LoadFromContent(extras);
            Check(!ArmyModifierRules.AddPermanent(traits, "test_spec2", out reason) && reason == "专门兵种特化槽已满", "第二个专门兵种应被拒绝");
            Check(ArmyModifierRules.AddPermanent(traits, "test_gen2", out reason), "第 3 个长期槽可用");
            Check(!ArmyModifierRules.AddPermanent(traits, "test_gen3", out reason) && reason == "长期特质槽已满", "第 4 个长期槽应被拒绝 (MaxPermanentTraits=3)");
            Check(ArmyModifierRules.RemovePermanent(traits, "combined_arms_doctrine"), "可移除长期特质");
            Check(!ArmyModifierRules.RemovePermanent(traits, "not_exists"), "移除不存在应返回 false");
            Check(traits.Count == 2, "移除后剩 2 个长期特质");

            var active = new List<ArmyModifierState>();
            Check(ArmyModifierRules.ApplyTemporary(active, "forced_march", 0, out reason) && active.Count == 1 && active[0].remainingDays == 20, "0 天时用默认 20 天");
            Check(ArmyModifierRules.ApplyTemporary(active, "forced_march", 5, out reason) && active[0].remainingDays == 20, "刷新较短不应缩短");
            Check(ArmyModifierRules.ApplyTemporary(active, "forced_march", 30, out reason) && active[0].remainingDays == 30, "刷新可延长");
            Check(!ArmyModifierRules.ApplyTemporary(active, "mountain_specialist", 0, out reason) && reason == "不是短期修正", "长期特质不可当短期修正");
            // 最多 8 个短期修正：forced_march + victory_fervor + camp_fever + 5 个测试临时 = 8
            foreach (string id in new[] { "victory_fervor", "camp_fever", "test_temp_power", "test_temp_speed", "test_temp_supply", "test_temp_neg", "test_temp_fill" })
            {
                Check(ArmyModifierRules.ApplyTemporary(active, id, 0, out reason), "短期修正应可加入: " + id + " / " + reason);
            }
            Check(active.Count == 8, "短期修正槽应到 8，实际 " + active.Count);
            Check(!ArmyModifierRules.ApplyTemporary(active, "test_temp_over", 0, out reason) && reason == "短期修正槽已满", "满槽时新短期修正应被拒绝");
            // 刷新已有项仍可在满槽时工作
            Check(ArmyModifierRules.CanAddTemporary(active, "forced_march", out reason) && reason == "", "满槽时刷新已有项应允许");
            Check(ArmyModifierRules.ApplyTemporary(active, "forced_march", 40, out reason) && active[0].remainingDays == 40 && active.Count == 8, "满槽刷新已有项延长至 40 天");
            // 日结倒计时
            var ticking = new List<ArmyModifierState> { Temp("victory_fervor", 2), Temp("forced_march", 1) };
            Check(ArmyModifierRules.TickDay(ticking) == 1 && ticking.Count == 1 && ticking[0].modifierId == "victory_fervor" && ticking[0].remainingDays == 1, "第 1 日到期 1 个");
            Check(ArmyModifierRules.TickDay(ticking) == 1 && ticking.Count == 0, "第 2 日全部到期");
            Check(ArmyModifierRules.TickDay(ticking) == 0, "空列表安全");
            Check(ArmyModifierRules.TickDay(null) == 0, "null 安全");
            ArmyModifierCatalog.ResetContent();
            LoadUnits();
        }

        private static void ValidateBonuses()
        {
            GameEnums.TerrainTacticType mountain = GameEnums.TerrainTacticType.Mountain;
            GameEnums.TerrainTacticType plain = GameEnums.TerrainTacticType.Plain;
            GameEnums.TerrainTacticType forest = GameEnums.TerrainTacticType.Forest;
            var mountainTraits = new List<string> { "mountain_specialist" };
            var none = new List<string>();
            var noTemp = new List<ArmyModifierState>();
            // 山地战专精：地形覆盖替换基础值
            Near(1.25f, ArmyModifierRules.GetPowerMultiplier(mountainTraits, noTemp, mountain), 0.0001f, "山地战专精在 Mountain 战力 +25%");
            Near(1.15f, ArmyModifierRules.GetSpeedMultiplier(mountainTraits, noTemp, mountain), 0.0001f, "山地战专精在 Mountain 速度 +15%");
            Near(0.80f, ArmyModifierRules.GetSupplyMultiplier(mountainTraits, noTemp, mountain), 0.0001f, "山地战专精在 Mountain 补给消耗 -20%");
            Near(0.90f, ArmyModifierRules.GetPowerMultiplier(mountainTraits, noTemp, plain), 0.0001f, "出山到 Plain 战力 -10%");
            Near(0.95f, ArmyModifierRules.GetSpeedMultiplier(mountainTraits, noTemp, plain), 0.0001f, "出山到 Plain 速度 -5%");
            Near(1.05f, ArmyModifierRules.GetSupplyMultiplier(mountainTraits, noTemp, plain), 0.0001f, "出山到 Plain 补给消耗 +5%");
            Near(0.90f, ArmyModifierRules.GetPowerMultiplier(mountainTraits, noTemp, forest), 0.0001f, "Forest 也用基础惩罚");
            Near(0.90f, ArmyModifierRules.GetPowerMultiplier(mountainTraits, noTemp, GameEnums.TerrainTacticType.Amphibious), 0.0001f, "未覆盖地形都用基础值");

            // 普通教范与特化叠加：Mountain +25%+5%=+30%；Plain -10%+5%=-5%
            var mixedTraits = new List<string> { "mountain_specialist", "combined_arms_doctrine" };
            Near(1.30f, ArmyModifierRules.GetPowerMultiplier(mixedTraits, noTemp, mountain), 0.0001f, "Mountain 特化+教范=+30%");
            Near(0.95f, ArmyModifierRules.GetPowerMultiplier(mixedTraits, noTemp, plain), 0.0001f, "Plain 特化+教范=-5%");
            Near(0f, ArmyModifierRules.GetPowerMultiplier(none, noTemp, mountain) - 1f, 0.0001f, "无特质无修正=1.0");

            // 短期修正：默认天数与效果
            var forced = new List<ArmyModifierState> { Temp("forced_march", 20) };
            Near(0.90f, ArmyModifierRules.GetPowerMultiplier(none, forced, plain), 0.0001f, "强行军战力 -10%");
            Near(1.20f, ArmyModifierRules.GetSpeedMultiplier(none, forced, plain), 0.0001f, "强行军速度 +20%");
            Near(1.25f, ArmyModifierRules.GetSupplyMultiplier(none, forced, plain), 0.0001f, "强行军补给消耗 +25%");
            var fervor = new List<ArmyModifierState> { Temp("victory_fervor", 15) };
            Near(1.10f, ArmyModifierRules.GetPowerMultiplier(none, fervor, plain), 0.0001f, "士气高涨战力 +10%");
            Near(1.00f, ArmyModifierRules.GetSpeedMultiplier(none, fervor, plain), 0.0001f, "士气高涨不改速度");
            var fever = new List<ArmyModifierState> { Temp("camp_fever", 30) };
            Near(0.85f, ArmyModifierRules.GetPowerMultiplier(none, fever, plain), 0.0001f, "疫病战力 -15%");
            Near(0.90f, ArmyModifierRules.GetSpeedMultiplier(none, fever, plain), 0.0001f, "疫病速度 -10%");
            Near(1.05f, ArmyModifierRules.GetSupplyMultiplier(none, fever, plain), 0.0001f, "疫病补给 +5%");
            // 长期+短期叠加：山地专精 + 强行军在 Mountain：power +15%, speed +35%, supply +5%
            Near(1.15f, ArmyModifierRules.GetPowerMultiplier(mountainTraits, forced, mountain), 0.0001f, "山地专精+强行军 Mountain 战力 +15%");
            Near(1.35f, ArmyModifierRules.GetSpeedMultiplier(mountainTraits, forced, mountain), 0.0001f, "山地专精+强行军 Mountain 速度 +35%");
            Near(1.05f, ArmyModifierRules.GetSupplyMultiplier(mountainTraits, forced, mountain), 0.0001f, "山地专精+强行军 Mountain 补给 +5%");

            // 到期/零天/未知 id 不生效
            var expired = new List<ArmyModifierState> { Temp("forced_march", 0), Temp("victory_fervor", -3), Temp("unknown", 10) };
            Near(0.90f, ArmyModifierRules.GetPowerMultiplier(mountainTraits, expired, plain), 0.0001f, "过期/未知修正不叠加（仅山地专精的 Plain 0.90）");

            // 封顶：注入 +0.30、+0.35 等，使三项都超 +40%；负向也钳到 -40%
            var caps = new List<ArmyModifierContentDef>
            {
                new ArmyModifierContentDef { modifierId = "cap_pos", displayName = "上限测试+", permanent = true, powerBonus = 0.30f, speedBonus = 0.30f, supplyConsumptionDelta = 0.30f },
                new ArmyModifierContentDef { modifierId = "cap_neg", displayName = "上限测试-", permanent = false, defaultDurationDays = 5, powerBonus = -0.60f, speedBonus = -0.60f, supplyConsumptionDelta = -0.60f }
            };
            ArmyModifierCatalog.LoadFromContent(caps);
            var capTraits = new List<string> { "mountain_specialist", "cap_pos" };
            Near(1.40f, ArmyModifierRules.GetPowerMultiplier(capTraits, noTemp, mountain), 0.0001f, "战力加算封顶 +40%（Mountain：.25+.30→.40）");
            Near(1.40f, ArmyModifierRules.GetSpeedMultiplier(capTraits, noTemp, mountain), 0.0001f, "速度加算封顶 +40%（Mountain：.15+.30→.40）");
            Near(1.10f, ArmyModifierRules.GetSupplyMultiplier(capTraits, noTemp, mountain), 0.0001f, "补给加算 -.20+.30=+.10 未超上限");
            var capActive = new List<ArmyModifierState> { Temp("forced_march", 10), Temp("camp_fever", 10) };
            Near(1.30f, ArmyModifierRules.GetPowerMultiplier(capTraits, capActive, mountain), 0.0001f, "Mountain 加临时后 .25+.30-.10-.15=.30");
            Near(1.40f, ArmyModifierRules.GetSpeedMultiplier(capTraits, capActive, mountain), 0.0001f, "速度 .15+.30+.20-.10=.55→封顶 .40");
            Near(1.40f, ArmyModifierRules.GetSupplyMultiplier(capTraits, capActive, mountain), 0.0001f, "补给 -.20+.30+.25+.05=.40→封顶 .40");
            var capPlain = new List<string> { "cap_pos" };
            Near(1.30f, ArmyModifierRules.GetPowerMultiplier(capPlain, noTemp, plain), 0.0001f, "Plain +30% 未超上限");
            // cap_neg 是临时，不能进长期 traits；用不同 id 临时叠加测负向钳制：
            var negActive2 = new List<ArmyModifierState> { Temp("camp_fever", 5), Temp("forced_march", 5), Temp("cap_neg", 5) };
            ArmyModifierRules.ResolveBonuses(none, negActive2, plain, out float p, out float s, out float c);
            Near(-0.40f, p, 0.0001f, "负向战力合计钳到 -40%（-.15-.10-.60）");
            Near(-0.40f, s, 0.0001f, "负向速度合计钳到 -40%（-.10+.20-.60=-.50）");
            Near(-0.30f, c, 0.0001f, "负向补给合计 -.30（.05+.25-.60）");
            var negTraits = new List<string> { "cap_neg" };
            ArmyModifierRules.ResolveBonuses(negTraits, noTemp, plain, out p, out s, out c);
            Near(0f, p, 0.0001f, "临时定义不能作为长期特质生效");
            ArmyModifierCatalog.ResetContent();
            LoadUnits();
        }

        private static void ValidateCultureVsSpecialization()
        {
            LoadUnits();
            UnitCultureProfile laethis = ProfileOf(new[] { "trad_agrarian_rites", "trad_craft_guild", "trad_ancestor_cult", "trad_valley_elite" }, "ethos_scholarly");
            var roster = new Dictionary<int, float> { { 101, 10f } };
            GameEnums.TerrainTacticType mountain = GameEnums.TerrainTacticType.Mountain;
            GameEnums.TerrainTacticType plain = GameEnums.TerrainTacticType.Plain;
            float baseMountain = UnitCombatRules.EvaluatePower(roster, null, UnitCatalog.All, mountain);
            float basePlain = UnitCombatRules.EvaluatePower(roster, null, UnitCatalog.All, plain);
            Near(baseMountain, basePlain, 0.0001f, "101 重装步兵基础战力不受平原/山地差影响（地形修正另算前）");
            float cultureMountain = UnitCombatRules.EvaluatePower(roster, null, UnitCatalog.All, mountain, laethis);
            Near(baseMountain * 1.15f, cultureMountain, 0.001f, "文化传统 levy +15% 对 101 全域生效（山地）");
            Near(1.15f, laethis.GetPowerMultiplier(UnitCatalog.All[101]), 0.0001f, "文化乘区与地形无关");
            var noTemp = new List<ArmyModifierState>();
            var mountainTrait = new List<string> { "mountain_specialist" };
            float withTraitMountain = cultureMountain * ArmyModifierRules.GetPowerMultiplier(mountainTrait, noTemp, mountain);
            float withTraitPlain = UnitCombatRules.EvaluatePower(roster, null, UnitCatalog.All, plain, laethis) * ArmyModifierRules.GetPowerMultiplier(mountainTrait, noTemp, plain);
            Near(baseMountain * 1.15f * 1.25f, withTraitMountain, 0.002f, "文化×特化：山地 1.15×1.25=1.4375");
            Near(basePlain * 1.15f * 0.90f, withTraitPlain, 0.002f, "文化×特化：平原 1.15×0.90=1.035");
            Check(withTraitMountain / cultureMountain > 1.24f && withTraitMountain / cultureMountain < 1.26f, "山地战专精相对文化加成的额外倍率约 +25%");
            Check(withTraitPlain / cultureMountain < 0.91f, "山地战专精出山有约 -10% 代价，区别于文化传统的全域小加成");

            // 文化传统对所有兵种/所有地形的小加成与军队特化的集中修正不同：102 钢甲步兵同理
            var heavySteel = new Dictionary<int, float> { { 102, 10f } };
            float steelBase = UnitCombatRules.EvaluatePower(heavySteel, null, UnitCatalog.All, mountain);
            float steelCulture = UnitCombatRules.EvaluatePower(heavySteel, null, UnitCatalog.All, mountain, laethis);
            Near(steelBase * 1.15f, steelCulture, 0.001f, "文化传统对 102 同样 +15%");
            Near(1.4375f, 1.15f * ArmyModifierRules.GetPowerMultiplier(mountainTrait, noTemp, mountain), 0.001f, "文化×山地特化的层间乘算");
        }

        private static void ValidateSources()
        {
            string army = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/Army.cs");
            Check(army.Contains("List<string> traitIds") && army.Contains("List<ArmyModifierState> temporaryModifiers"), "Army 应存长期特质与短期修正");
            Check(army.Contains("ArmyModifierRules.PowerMultiplier") || army.Contains("ArmyModifierRules.GetPowerMultiplier(traitIds, temporaryModifiers, terrain)"), "Army 战力应接入军队修正层");
            Check(army.Contains("ArmyModifierRules.GetPowerMultiplier(traitIds, temporaryModifiers, terrain)"), "Army 战力应传地形/特质/短期修正");
            Check(army.Contains("ArmyModifierRules.GetSupplyMultiplier(traitIds, temporaryModifiers, currentTerrain)"), "Army 补给应接入军队修正层");
            Check(army.Contains("ArmyModifierRules.GetSpeedMultiplier(traitIds, temporaryModifiers, GetCurrentTerrain(tiles))"), "Army 行军应接入军队修正层");
            Check(army.Contains("ArmyModifierRules.TickDay(temporaryModifiers)"), "Army 日结应倒计时短期修正");
            Check(army.Contains("AddPermanentTrait") && army.Contains("ApplyTemporaryModifier") && army.Contains("RemovePermanentTrait") && army.Contains("RemoveTemporaryModifier"), "Army 应提供特质/修正 API");
            string save = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/ArmySaveData.cs");
            Check(save.Contains("public string[] traitIds") && save.Contains("public string[] temporaryModifierIds") && save.Contains("public int[] temporaryModifierDays"), "ArmySaveData 应持久化特质/短期修正");
            Check(save.Contains("army.traitIds") && save.Contains("army.temporaryModifiers"), "ArmySaveData.FromArmy 应读写 Army 字段");
            string index = ReadSource("MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/ContentDefinitionIndex.cs");
            Check(index.Contains("Unit/ArmyModifiers.json") && index.Contains("ArmyModifierCatalog.LoadFromContent(parsed)") && index.Contains("ArmyModifierCatalog.ResetContent()"), "ContentDefinitionIndex 应加载 ArmyModifiers.json");
            string rules = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/ArmyModifierRules.cs");
            Check(rules.Contains("MaxPermanentTraits = 3") && rules.Contains("MaxSpecializations = 1") && rules.Contains("MaxTemporaryModifiers = 8"), "规则常量缺失");
            Check(rules.Contains("PowerBonusCap = 0.40f") && rules.Contains("SpeedBonusCap = 0.40f") && rules.Contains("SupplyDeltaCap = 0.40f"), "封顶常量缺失");
            Check(army.Contains("GetCombatPower") || army.Contains("CalculateCombatPowerAgainst"), "Army 战力方法仍在");
            Check(!army.Contains("Regiment") && !army.Contains("Battalion"), "不引入团/营级编制字段（保持人口块）");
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
