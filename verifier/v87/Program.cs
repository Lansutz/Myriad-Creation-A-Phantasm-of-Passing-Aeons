using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.Units;

namespace CultureUnitLinkageCheck
{
    internal static class Program
    {
        private static int _assertions;
        private static readonly Dictionary<string, Dictionary<string, float>> TraditionEffects = new Dictionary<string, Dictionary<string, float>>();
        private static readonly Dictionary<string, Dictionary<string, float>> EthosEffects = new Dictionary<string, Dictionary<string, float>>();
        private static readonly HashSet<int> InnovationIds = new HashSet<int>();
        private static readonly Dictionary<int, List<int>> UnitUnlockRefs = new Dictionary<int, List<int>>();
        private static readonly Dictionary<string, List<int>> TraditionRequiredInnovations = new Dictionary<string, List<int>>();
        private static readonly List<string> EthnicTraditionIds = new List<string>();
        private static readonly List<string> EthnicEthosIds = new List<string>();
        private static string _root;

        private sealed class UnitWrapper
        {
            public List<UnitContentDef> units;
        }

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
            Check(File.Exists(path), "找不到源码: " + relativePath);
            return File.ReadAllText(path);
        }

        private static Dictionary<string, float> ReadEffectMap(JsonElement container)
        {
            var map = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            if (!container.TryGetProperty("effects", out JsonElement effects) || effects.ValueKind != JsonValueKind.Array)
            {
                return map;
            }
            foreach (JsonElement effect in effects.EnumerateArray())
            {
                string key = effect.TryGetProperty("key", out JsonElement keyEl) ? keyEl.GetString() : "";
                float value = effect.TryGetProperty("value", out JsonElement valueEl) ? valueEl.GetSingle() : 0f;
                if (!string.IsNullOrEmpty(key))
                {
                    map[key] = map.TryGetValue(key, out float existing) ? existing + value : value;
                }
            }
            return map;
        }

        private static UnitCultureProfile ProfileOf(IEnumerable<string> traditionIds, string ethosId)
        {
            var effects = new List<KeyValuePair<string, float>>();
            foreach (string id in traditionIds)
            {
                if (TraditionEffects.TryGetValue(id, out Dictionary<string, float> map))
                {
                    foreach (KeyValuePair<string, float> pair in map) effects.Add(pair);
                }
            }
            if (!string.IsNullOrEmpty(ethosId) && EthosEffects.TryGetValue(ethosId, out Dictionary<string, float> ethosMap))
            {
                foreach (KeyValuePair<string, float> pair in ethosMap) effects.Add(pair);
            }
            return UnitCultureProfile.FromEffects(effects);
        }

        private static Dictionary<int, float> Roster(params (int unitId, float count)[] items)
        {
            var roster = new Dictionary<int, float>();
            for (int i = 0; i < items.Length; i++) roster[items[i].unitId] = items[i].count;
            return roster;
        }

        private static void CheckLine(string label, UnitCultureProfile profile, int unitId, float expectedPower, float expectedCasualty, float expectedSpeed)
        {
            UnitDef def = UnitCatalog.All[unitId];
            Near(expectedPower, profile.GetPowerMultiplier(def), 0.0001f, label + " 战力乘区 unit=" + unitId);
            Near(expectedCasualty, profile.GetCasualtyMultiplier(def), 0.0001f, label + " 伤亡乘区 unit=" + unitId);
            Near(expectedSpeed, profile.GetSpeedMultiplier(def), 0.0001f, label + " 速度乘区 unit=" + unitId);
        }

        private static void LoadData()
        {
            string baseDir = Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base");
            string unitPath = Path.Combine(baseDir, "Unit/Units.json");
            Check(File.Exists(unitPath), "找不到 Units.json: " + unitPath);
            var options = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true };
            UnitWrapper wrapper = JsonSerializer.Deserialize<UnitWrapper>(File.ReadAllText(unitPath), options);
            Check(wrapper != null && wrapper.units != null && wrapper.units.Count == 14, "Units.json 应解析 14 个兵种");
            UnitCatalog.ResetContent();
            UnitCatalog.LoadFromContent(wrapper.units);
            Check(UnitCatalog.All.Count == 14, "UnitCatalog 应加载 14 条");

            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(baseDir, "Tradition/Traditions.json"))))
            {
                foreach (JsonElement item in doc.RootElement.GetProperty("traditions").EnumerateArray())
                {
                    string id = item.GetProperty("traditionId").GetString();
                    TraditionEffects[id] = ReadEffectMap(item);
                    var required = new List<int>();
                    if (item.TryGetProperty("requiredInnovations", out JsonElement req) && req.ValueKind == JsonValueKind.Array)
                    {
                        foreach (JsonElement r in req.EnumerateArray()) required.Add(r.GetInt32());
                    }
                    TraditionRequiredInnovations[id] = required;
                }
            }
            Check(TraditionEffects.Count == 13, "Traditions.json 应有 13 条");

            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(baseDir, "Ethos/Ethos.json"))))
            {
                foreach (JsonElement item in doc.RootElement.GetProperty("ethos").EnumerateArray())
                {
                    EthosEffects[item.GetProperty("ethosId").GetString()] = ReadEffectMap(item);
                }
            }
            Check(EthosEffects.Count == 8, "Ethos.json 应有 8 条");

            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(baseDir, "Innovation/Innovations.json"))))
            {
                foreach (JsonElement item in doc.RootElement.GetProperty("innovations").EnumerateArray())
                {
                    int innovationId = item.GetProperty("innovationId").GetInt32();
                    InnovationIds.Add(innovationId);
                    if (!item.TryGetProperty("unlockRefs", out JsonElement refs) || refs.ValueKind != JsonValueKind.Array) continue;
                    foreach (JsonElement r in refs.EnumerateArray())
                    {
                        if (!r.TryGetProperty("kind", out JsonElement kindEl) || kindEl.GetInt32() != 2) continue;
                        int unitId = r.TryGetProperty("id", out JsonElement idEl) ? idEl.GetInt32() : -1;
                        if (!UnitUnlockRefs.TryGetValue(unitId, out List<int> list)) UnitUnlockRefs[unitId] = list = new List<int>();
                        list.Add(innovationId);
                    }
                }
            }

            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(baseDir, "EthnicGroup/EthnicGroups.json"))))
            {
                foreach (JsonElement item in doc.RootElement.GetProperty("groups").EnumerateArray())
                {
                    if (item.TryGetProperty("traditionIds", out JsonElement tids) && tids.ValueKind == JsonValueKind.Array)
                    {
                        foreach (JsonElement tid in tids.EnumerateArray()) EthnicTraditionIds.Add(tid.GetString());
                    }
                    if (item.TryGetProperty("ethosId", out JsonElement ethosEl)) EthnicEthosIds.Add(ethosEl.GetString());
                }
            }
        }

        private static int Main()
        {
            _root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
            if (string.IsNullOrEmpty(_root)) _root = Directory.GetCurrentDirectory();
            LoadData();

            // ===== 1. 文化/族群/气质 → 兵种乘区（真实数据） =====
            UnitCultureProfile identity = UnitCultureProfile.Identity;
            foreach (KeyValuePair<int, UnitDef> pair in UnitCatalog.All)
            {
                Near(1f, identity.GetPowerMultiplier(pair.Value), 0f, "Identity 战力应为 1");
                Near(1f, identity.GetCasualtyMultiplier(pair.Value), 0f, "Identity 伤亡应为 1");
                Near(1f, identity.GetSpeedMultiplier(pair.Value), 0f, "Identity 速度应为 1");
            }
            UnitCultureProfile empty = UnitCultureProfile.FromEffects(null);
            Check(ReferenceEquals(empty, UnitCultureProfile.Identity), "空效果应返回 Identity");

            // Laethis：agrarian/craft/ancestor/valley_elite + scholarly（只有 valley_elite 的 levy/defense 对兵种生效）
            UnitCultureProfile laethis = ProfileOf(new[] { "trad_agrarian_rites", "trad_craft_guild", "trad_ancestor_cult", "trad_valley_elite" }, "ethos_scholarly");
            CheckLine("laethis", laethis, 100, 1.15f, 0.95f, 1f);
            CheckLine("laethis", laethis, 101, 1.15f, 0.95f, 1f);
            CheckLine("laethis", laethis, 102, 1.15f, 0.95f, 1f); // D260：102 改属 HeavyInfantry，与 101 一样吃 levy
            CheckLine("laethis", laethis, 110, 1f, 0.95f, 1f);
            CheckLine("laethis", laethis, 200, 1f, 0.95f, 1f);
            CheckLine("laethis", laethis, 210, 1f, 0.95f, 1f);
            CheckLine("laethis", laethis, 300, 1f, 1f, 1f);
            CheckLine("laethis", laethis, 303, 1f, 1f, 1f);

            // 游牧骑兵传统 + 好战气质：cavalry 0.10 / mobility 0.05 / levy 0.15 / warfare 0.05
            UnitCultureProfile steppe = ProfileOf(new[] { "trad_pastoral_riding" }, "ethos_warlike");
            CheckLine("steppe", steppe, 100, 1.20f, 1f, 1.05f);
            CheckLine("steppe", steppe, 101, 1.20f, 1f, 1.05f);
            CheckLine("steppe", steppe, 102, 1.20f, 1f, 1.05f); // D260：levy .15 + warfare .05
            CheckLine("steppe", steppe, 110, 1.05f, 1f, 1.05f);
            CheckLine("steppe", steppe, 200, 1.15f, 1f, 1.05f);
            CheckLine("steppe", steppe, 201, 1.15f, 1f, 1.05f);
            CheckLine("steppe", steppe, 202, 1.15f, 1f, 1.05f);
            CheckLine("steppe", steppe, 210, 1.05f, 1f, 1.05f);
            CheckLine("steppe", steppe, 300, 1.05f, 1f, 1.05f);
            CheckLine("steppe", steppe, 303, 1.05f, 1f, 1.05f);

            // 海洋贸易传统：navy 0.05（trade 未映射，留给经济系统）
            UnitCultureProfile maritime = ProfileOf(new[] { "trad_maritime_trade" }, "");
            CheckLine("maritime", maritime, 300, 1.05f, 1f, 1f);
            CheckLine("maritime", maritime, 301, 1.05f, 1f, 1f);
            CheckLine("maritime", maritime, 302, 1.05f, 1f, 1f);
            CheckLine("maritime", maritime, 303, 1.05f, 1f, 1f);
            CheckLine("maritime", maritime, 100, 1f, 1f, 1f);
            CheckLine("maritime", maritime, 201, 1f, 1f, 1f);

            // 坚韧气质：combat_loss -0.10 对陆海都降低 10% 伤亡
            UnitCultureProfile endurance = ProfileOf(new string[0], "ethos_endurance");
            CheckLine("endurance", endurance, 100, 1f, 0.90f, 1f);
            CheckLine("endurance", endurance, 300, 1f, 0.90f, 1f);
            CheckLine("endurance", endurance, 303, 1f, 0.90f, 1f);

            // 多种军事传统叠加触发 +35% 封顶
            UnitCultureProfile stacked = ProfileOf(new[] { "trad_valley_elite", "trad_war_bands", "trad_conqueror_legacy" }, "ethos_warlike");
            CheckLine("stacked", stacked, 100, 1.35f, 0.95f, 1f);
            CheckLine("stacked", stacked, 101, 1.35f, 0.95f, 1f);
            CheckLine("stacked", stacked, 102, 1.35f, 0.95f, 1f); // D260：HeavyInfantry 吃满 levy+warfare 封顶
            CheckLine("stacked", stacked, 200, 1.05f, 0.95f, 1f);
            CheckLine("stacked", stacked, 300, 1.05f, 1f, 1f);

            // 合成边界：封顶/钳制
            UnitCultureProfile capsHigh = new UnitCultureProfile(new Dictionary<string, float> { ["warfare"] = 5f, ["mobility"] = 5f });
            CheckLine("capsHigh", capsHigh, 100, 1.35f, 1f, 1.25f);
            UnitCultureProfile capsLow = new UnitCultureProfile(new Dictionary<string, float> { ["warfare"] = -5f, ["defense"] = 10f, ["mobility"] = -1f });
            Near(1f, capsLow.GetPowerMultiplier(UnitCatalog.All[100]), 0.0001f, "负战力加成不应低于 1");
            Near(0.5f, capsLow.GetCasualtyMultiplier(UnitCatalog.All[100]), 0.0001f, "陆战伤亡乘区下限 0.5");
            Near(1f, capsLow.GetSpeedMultiplier(UnitCatalog.All[100]), 0.0001f, "负 mobility 不应减速");
            UnitCultureProfile maxCasualty = new UnitCultureProfile(new Dictionary<string, float> { ["combat_loss"] = 2f });
            Near(1.5f, maxCasualty.GetCasualtyMultiplier(UnitCatalog.All[100]), 0.0001f, "伤亡乘区上限 1.5");
            Near(1.5f, maxCasualty.GetCasualtyMultiplier(UnitCatalog.All[300]), 0.0001f, "combat_loss 对海军同样生效");
            UnitCultureProfile unknown = new UnitCultureProfile(new Dictionary<string, float> { ["aggression"] = 9f, ["piety"] = 9f, ["trade"] = 9f });
            CheckLine("unknown", unknown, 100, 1f, 1f, 1f);
            CheckLine("unknown", unknown, 300, 1f, 1f, 1f);

            // FromEffects 同名键累加 + 大小写无关
            UnitCultureProfile merged = UnitCultureProfile.FromEffects(new[]
            {
                new KeyValuePair<string, float>("Warfare", 0.05f),
                new KeyValuePair<string, float>("warfare", 0.05f),
                new KeyValuePair<string, float>("cavalry", 0.10f)
            });
            Near(1.10f, merged.GetPowerMultiplier(UnitCatalog.All[100]), 0.0001f, "重复 warfare 应累加");
            Near(1.20f, merged.GetPowerMultiplier(UnitCatalog.All[201]), 0.0001f, "warfare+cavalry 对冲击骑叠加");

            // 整军加权伤亡与 ApplyWeightedLosses 缩放
            UnitCultureProfile mixedDefense = new UnitCultureProfile(new Dictionary<string, float> { ["defense"] = 0.2f });
            var landRoster = Roster((100, 10f));
            Near(0.8f, mixedDefense.GetArmyCasualtyMultiplier(landRoster, UnitCatalog.All), 0.0001f, "陆军 defense 0.2 应为 0.8");
            Near(0.9f, mixedDefense.GetArmyCasualtyMultiplier(Roster((100, 10f), (300, 10f)), UnitCatalog.All), 0.0001f, "陆海混合应按单位数加权 0.9");

            var baseRoster = Roster((100, 10f));
            float baseLoss = UnitCombatRules.ApplyWeightedLosses(baseRoster, UnitCatalog.All, 0.2f);
            Near(2f, baseLoss, 0.001f, "基线损失 10×0.2=2");
            var laethisRoster = Roster((100, 10f));
            float laethisLoss = UnitCombatRules.ApplyWeightedLosses(laethisRoster, UnitCatalog.All, 0.2f, laethis);
            Near(1.9f, laethisLoss, 0.001f, "laethis defense 0.05 应使损失 2→1.9");
            var enduranceRoster = Roster((300, 10f));
            float enduranceLoss = UnitCombatRules.ApplyWeightedLosses(enduranceRoster, UnitCatalog.All, 0.2f, endurance);
            Near(1.8f, enduranceLoss, 0.001f, "坚韧气质应使战舰损失 2→1.8");

            // EvaluatePower 与 profile
            float baselineInf = UnitCombatRules.EvaluatePower(Roster((100, 10f)), null, UnitCatalog.All, GameEnums.TerrainTacticType.Plain);
            float laethisInf = UnitCombatRules.EvaluatePower(Roster((100, 10f)), null, UnitCatalog.All, GameEnums.TerrainTacticType.Plain, laethis);
            Near(baselineInf * 1.15f, laethisInf, 0.001f, "laethis 线列步兵战力应为基线 1.15 倍");
            float baselineArcher = UnitCombatRules.EvaluatePower(Roster((110, 10f)), null, UnitCatalog.All, GameEnums.TerrainTacticType.Plain);
            float laethisArcher = UnitCombatRules.EvaluatePower(Roster((110, 10f)), null, UnitCatalog.All, GameEnums.TerrainTacticType.Plain, laethis);
            Near(baselineArcher, laethisArcher, 0.001f, "弓箭手不受 levy 影响");
            float steppeCav = UnitCombatRules.EvaluatePower(Roster((201, 10f)), null, UnitCatalog.All, GameEnums.TerrainTacticType.Plain, steppe);
            float baseCav = UnitCombatRules.EvaluatePower(Roster((201, 10f)), null, UnitCatalog.All, GameEnums.TerrainTacticType.Plain);
            Near(baseCav * 1.15f, steppeCav, 0.001f, "steppe 冲击骑战力应为基线 1.15 倍");
            var mixedRoster = Roster((100, 10f), (110, 10f));
            float baseMixed = UnitCombatRules.EvaluatePower(mixedRoster, null, UnitCatalog.All, GameEnums.TerrainTacticType.Plain);
            float laethisMixed = UnitCombatRules.EvaluatePower(mixedRoster, null, UnitCatalog.All, GameEnums.TerrainTacticType.Plain, laethis);
            Check(laethisMixed > baseMixed && laethisMixed < baseMixed * 1.15f, "混编时只有线列步兵部分获得 levy 加成");

            // ===== 2. 数据完整性：兵种↔革新、传统↔革新、族群↔传统/气质 =====
            foreach (KeyValuePair<int, UnitDef> pair in UnitCatalog.All)
            {
                UnitDef def = pair.Value;
                Check(def.requiredInnovations != null && def.requiredInnovations.Count > 0, "兵种缺少 requiredInnovations: " + def.unitId);
                foreach (int innovationId in def.requiredInnovations)
                {
                    Check(InnovationIds.Contains(innovationId), "兵种必需革新不存在: unit=" + def.unitId + " innovation=" + innovationId);
                }
                Check(UnitUnlockRefs.ContainsKey(def.unitId) && UnitUnlockRefs[def.unitId].Count > 0, "兵种未被任何革新 unlockRefs(kind=2) 引用: " + def.unitId);
            }
            Check(UnitUnlockRefs[101].Contains(202) && UnitUnlockRefs[102].Contains(203), "重装/钢甲步兵革新引用");
            Check(UnitUnlockRefs[110].Contains(907) && UnitUnlockRefs[111].Contains(304), "弓/弩革新引用");
            Check(UnitUnlockRefs[203].Contains(1006) && UnitUnlockRefs[210].Contains(1013), "超重装骑兵/战车革新引用");
            Check(UnitUnlockRefs[300].Contains(402) && UnitUnlockRefs[301].Contains(405), "桨帆/帆船革新引用");
            Check(UnitUnlockRefs[302].Contains(1007) && UnitUnlockRefs[303].Contains(1008), "撞角/远洋贸易船革新引用");
            foreach (KeyValuePair<string, List<int>> pair in TraditionRequiredInnovations)
            {
                Check(pair.Value.Count > 0, "传统缺少 requiredInnovations: " + pair.Key);
                foreach (int innovationId in pair.Value)
                {
                    Check(InnovationIds.Contains(innovationId), "传统必需革新不存在: " + pair.Key + " -> " + innovationId);
                }
            }
            Check(TraditionRequiredInnovations["trad_war_bands"].Contains(995), "trad_war_bands 应引用 995 军队编制");
            Check(!TraditionRequiredInnovations["trad_war_bands"].Contains(300), "trad_war_bands 不应引用不存在的 300");

            foreach (string tid in EthnicTraditionIds)
            {
                Check(TraditionEffects.ContainsKey(tid), "族群引用不存在的传统: " + tid);
            }
            foreach (string eid in EthnicEthosIds)
            {
                Check(EthosEffects.ContainsKey(eid), "族群引用不存在的族群气质: " + eid);
            }
            var mappedKeys = new HashSet<string> { "levy", "cavalry", "navy", "defense", "warfare", "combat_loss", "mobility" };
            var seenKeys = new HashSet<string>();
            foreach (Dictionary<string, float> map in TraditionEffects.Values)
            {
                foreach (string key in map.Keys) if (mappedKeys.Contains(key)) seenKeys.Add(key);
            }
            foreach (Dictionary<string, float> map in EthosEffects.Values)
            {
                foreach (string key in map.Keys) if (mappedKeys.Contains(key)) seenKeys.Add(key);
            }
            foreach (string key in mappedKeys) Check(seenKeys.Contains(key), "真实数据中缺少兵种映射键: " + key);

            using (JsonDocument tradDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Tradition/Traditions.json"))))
            {
                foreach (JsonElement item in tradDoc.RootElement.GetProperty("traditions").EnumerateArray())
                {
                    string id = item.GetProperty("traditionId").GetString();
                    if (id != "trad_valley_elite") continue;
                    string upgrades = item.TryGetProperty("upgradesFrom", out JsonElement up) ? up.GetString() : "";
                    Check(upgrades == "trad_war_bands", "trad_valley_elite 应由 trad_war_bands 升级");
                    bool exclusive = false;
                    if (item.TryGetProperty("exclusiveToCultureIds", out JsonElement exc) && exc.ValueKind == JsonValueKind.Array)
                    {
                        foreach (JsonElement c in exc.EnumerateArray()) if (c.GetInt32() == 1) exclusive = true;
                    }
                    Check(exclusive, "trad_valley_elite 应专属于 culture 1");
                }
            }

            // ===== 3. 源码接线检查（这些文件不被纯核心 verifier 编译） =====
            string profileSrc = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/UnitCultureProfile.cs");
            Check(profileSrc.Contains("PowerBonusCap = 0.35f") && profileSrc.Contains("CasualtyMultiplierMin = 0.5f") && profileSrc.Contains("SpeedBonusCap = 0.25f"), "UnitCultureProfile 封顶常量缺失");
            Check(profileSrc.Contains("GetPowerMultiplier") && profileSrc.Contains("GetCasualtyMultiplier") && profileSrc.Contains("GetSpeedMultiplier") && profileSrc.Contains("GetArmyCasualtyMultiplier"), "UnitCultureProfile API 缺失");

            string combatRulesSrc = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/UnitCombatRules.cs");
            Check(combatRulesSrc.Contains("UnitCultureProfile culture = null"), "UnitCombatRules 未接 culture 参数");
            Check(combatRulesSrc.Contains("culture.GetPowerMultiplier(def)"), "EvaluatePower 未乘文化战力");
            Check(combatRulesSrc.Contains("culture.GetArmyCasualtyMultiplier(roster, unitDefs)"), "ApplyWeightedLosses 未乘文化伤亡");

            string combatSrc = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/CombatManager.cs");
            Check(combatSrc.Contains("Func<int, UnitCultureProfile> _cultureProfileResolver"), "CombatManager 缺少文化画像解析器字段");
            Check(combatSrc.Contains("Func<int, UnitCultureProfile> cultureProfileResolver = null"), "CombatManager 构造缺少文化画像解析器参数");
            Check(combatSrc.Contains("attackerCulture") && combatSrc.Contains("defenderCulture"), "CombatManager 未解析双方文化画像");
            Check(combatSrc.Contains("CalculateCombatPowerAgainst(_unitDefs, _tiles[attacker.currentTileIndex], defender, attackerCulture)"), "CombatManager 战力未传攻击方文化画像");
            Check(combatSrc.Contains("ApplyLosses(attacker, lossRate, attackerCulture)") && combatSrc.Contains("ApplyLosses(defender, lossRate2, defenderCulture)"), "CombatManager 伤亡未传文化画像");
            Check(!combatSrc.Contains("Random.Range") && !combatSrc.Contains("Random.value"), "CombatManager 不应回退 Unity Random");

            string armySrc = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/Army.cs");
            Check(armySrc.Contains("UnitCultureProfile culture = null"), "Army 方法缺少可选文化画像参数");
            Check(armySrc.Contains("EvaluatePower(unitCounts, enemyCounts, unitDefs, terrain, culture)"), "Army 战力未传文化画像");
            Check(armySrc.Contains("culture.GetSpeedMultiplier(value)"), "Army 行军速度未应用 mobility");

            string scheduleSrc = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/ArmySchedule.cs");
            Check(scheduleSrc.Contains("Func<int, UnitCultureProfile> cultureProfileResolver = null"), "ArmySchedule 缺少文化画像解析器");
            Check(scheduleSrc.Contains("army.DailyTick(unitDefs, tiles, seaLand, cultureProfileResolver != null ? cultureProfileResolver(army.ownerRealmId) : null)"), "ArmySchedule 未按政权注入文化画像");

            string worldSrc = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs");
            Check(worldSrc.Contains("ResolveUnitCultureProfile"), "GameWorld 缺少 ResolveUnitCultureProfile");
            Check(worldSrc.Contains("ContentResolvers.Traditions.TryGet") && worldSrc.Contains("ContentResolvers.Ethos.TryGet") && worldSrc.Contains("ContentResolvers.EthnicGroups.All"), "ResolveUnitCultureProfile 未汇总传统/气质/族群");
            Check(worldSrc.Contains("randomSeed, ResolveUnitCultureProfile"), "GameWorld 未向 CombatManager 注入文化画像");
            string worldSimSrc = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Simulation.cs");
            Check(worldSimSrc.Contains("_innovationTree, ResolveUnitCultureProfile"), "ArmySchedule 注册未注入文化画像");

            string traditionSrc = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/TraditionConversionSystem.cs");
            Check(traditionSrc.Contains("def.CanCultureHold(culture.cultureId)"), "传统固化未检查文化专属");
            Check(traditionSrc.Contains("def.upgradesFrom"), "传统固化未检查升级来源");
            Check(traditionSrc.Contains("ContentLookupAdapter.Default"), "传统固化未使用含族群传统的查询");
            Check(traditionSrc.Contains("HasIncompatible(def, culture, lookup)"), "传统互斥未走族群传统查询");

            Console.WriteLine("CULTURE_UNIT_LINKAGE_CHECK_OK assertions=" + _assertions);
            return 0;
        }
    }
}
