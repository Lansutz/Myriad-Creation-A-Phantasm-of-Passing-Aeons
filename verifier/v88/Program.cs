using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.Units;

namespace UnitClassificationCheck
{
    internal static class Program
    {
        private static int _assertions;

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

        private static string ReadSource(string root, string relativePath)
        {
            string path = Path.Combine(root, relativePath);
            Check(File.Exists(path), "找不到源码: " + relativePath);
            return File.ReadAllText(path);
        }

        private static Dictionary<int, float> Roster(params (int unitId, float count)[] items)
        {
            var roster = new Dictionary<int, float>();
            for (int i = 0; i < items.Length; i++) roster[items[i].unitId] = items[i].count;
            return roster;
        }

        private static UnitCultureProfile ProfileOf(string[] traditions, string ethos)
        {
            var effects = new List<KeyValuePair<string, float>>();
            string tradPath = "MyriadCreation/Assets/StreamingAssets/Base/Tradition/Traditions.json";
            string ethosPath = "MyriadCreation/Assets/StreamingAssets/Base/Ethos/Ethos.json";
            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(_root, tradPath))))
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
                using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(_root, ethosPath))))
                {
                    foreach (JsonElement item in doc.RootElement.GetProperty("ethos").EnumerateArray())
                    {
                        string id = item.GetProperty("ethosId").GetString();
                        if (id != ethos) continue;
                        foreach (JsonElement e in item.GetProperty("effects").EnumerateArray())
                            effects.Add(new KeyValuePair<string, float>(e.GetProperty("key").GetString(), e.GetProperty("value").GetSingle()));
                    }
                }
            }
            return UnitCultureProfile.FromEffects(effects);
        }

        private static string _root;

        private static int Main()
        {
            string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
            if (string.IsNullOrEmpty(root)) root = Directory.GetCurrentDirectory();
            _root = root;

            // ===== 1. 三轴结构：兵科 / 战术职能 / 兵员质量 =====
            string[] roleNames = Enum.GetNames(typeof(GameEnums.UnitTacticalRole));
            Check(roleNames.Length == 8, "D260 战术职能应为 8 项，实际 " + roleNames.Length);
            Check(Array.IndexOf(roleNames, "EliteInfantry") < 0, "EliteInfantry 不应再是战术职能/兵种类型");
            Check(UnitCombatRules.RoleCount == 8, "UnitCombatRules.RoleCount 应为 8");
            string[] qualityNames = Enum.GetNames(typeof(GameEnums.UnitQualityGrade));
            Check(qualityNames.Length == 5, "质量等级应为 5 档");
            Check(qualityNames[0] == "Militia" && qualityNames[1] == "Recruit" && qualityNames[2] == "Regular" && qualityNames[3] == "Veteran" && qualityNames[4] == "Elite", "质量等级顺序应为 Militia..Elite");
            Check(typeof(UnitDef).GetField("qualityGrade", BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic) == null, "UnitDef 不应携带质量等级字段（质量属于编制层）");
            Check(typeof(UnitDef).GetField("quality", BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic) == null, "UnitDef 不应携带 quality 字段");

            // ===== 2. 真实 Units.json =====
            string path = Path.Combine(root, "MyriadCreation/Assets/StreamingAssets/Base/Unit/Units.json");
            Check(File.Exists(path), "找不到 Units.json: " + path);
            string rawJson = File.ReadAllText(path);
            Check(!rawJson.Contains("EliteInfantry"), "Units.json 不可出现 EliteInfantry");
            Check(!rawJson.Contains("精锐"), "Units.json 不应把精锐做成兵种名/类型");
            var options = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true };
            UnitWrapper wrapper = JsonSerializer.Deserialize<UnitWrapper>(rawJson, options);
            Check(wrapper != null && wrapper.units != null && wrapper.units.Count == 14, "Units.json 应有 14 条");
            UnitCatalog.ResetContent();
            UnitCatalog.LoadFromContent(wrapper.units);
            Check(UnitCatalog.IsLoaded && UnitCatalog.All.Count == 14, "UnitCatalog 应加载 14 条");

            var expected = new Dictionary<int, (string name, GameEnums.UnitTacticalRole role, int counters, GameEnums.UnitArmType arm, int innovation)> 
            {
                { 100, ("轻装步兵", GameEnums.UnitTacticalRole.LineInfantry, (int)GameEnums.UnitTacticalRole.MissileInfantry, GameEnums.UnitArmType.Infantry, 906) },
                { 101, ("重装步兵", GameEnums.UnitTacticalRole.HeavyInfantry, (int)GameEnums.UnitTacticalRole.ShockCavalry, GameEnums.UnitArmType.Infantry, 202) },
                { 102, ("钢甲步兵", GameEnums.UnitTacticalRole.HeavyInfantry, (int)GameEnums.UnitTacticalRole.ShockCavalry, GameEnums.UnitArmType.Infantry, 203) },
                { 110, ("弓箭手", GameEnums.UnitTacticalRole.MissileInfantry, (int)GameEnums.UnitTacticalRole.LineInfantry, GameEnums.UnitArmType.Infantry, 907) },
                { 111, ("弩手", GameEnums.UnitTacticalRole.MissileInfantry, (int)GameEnums.UnitTacticalRole.HeavyInfantry, GameEnums.UnitArmType.Infantry, 304) },
                { 200, ("轻骑兵", GameEnums.UnitTacticalRole.LightCavalry, (int)GameEnums.UnitTacticalRole.MissileInfantry, GameEnums.UnitArmType.Cavalry, 923) },
                { 201, ("重骑兵", GameEnums.UnitTacticalRole.ShockCavalry, (int)GameEnums.UnitTacticalRole.MissileInfantry, GameEnums.UnitArmType.Cavalry, 924) },
                { 202, ("具装甲骑", GameEnums.UnitTacticalRole.ShockCavalry, (int)GameEnums.UnitTacticalRole.MissileInfantry, GameEnums.UnitArmType.Cavalry, 303) },
                { 203, ("超重装骑兵", GameEnums.UnitTacticalRole.ShockCavalry, (int)GameEnums.UnitTacticalRole.MissileInfantry, GameEnums.UnitArmType.Cavalry, 1006) },
                { 210, ("战车兵", GameEnums.UnitTacticalRole.Chariot, (int)GameEnums.UnitTacticalRole.LineInfantry, GameEnums.UnitArmType.Cavalry, 1013) },
                { 300, ("桨帆船", GameEnums.UnitTacticalRole.Warship, (int)GameEnums.UnitTacticalRole.Transport, GameEnums.UnitArmType.Navy, 402) },
                { 301, ("帆船战舰", GameEnums.UnitTacticalRole.Warship, (int)GameEnums.UnitTacticalRole.Warship, GameEnums.UnitArmType.Navy, 405) },
                { 302, ("撞角战船", GameEnums.UnitTacticalRole.Warship, (int)GameEnums.UnitTacticalRole.Warship, GameEnums.UnitArmType.Navy, 1007) },
                { 303, ("远洋贸易船", GameEnums.UnitTacticalRole.Transport, -1, GameEnums.UnitArmType.Navy, 1008) }
            };
            var seenRoles = new HashSet<GameEnums.UnitTacticalRole>();
            foreach (KeyValuePair<int, UnitDef> pair in UnitCatalog.All)
            {
                UnitDef def = pair.Value;
                Check(expected.TryGetValue(def.unitId, out var exp), "未预期的兵种 id: " + def.unitId);
                Check(def.unitName == exp.name, "兵种名称不符: " + def.unitId + " -> " + def.unitName);
                Check(def.tacticalRole == exp.role, "战术职能不符: " + def.unitId + " -> " + def.tacticalRole);
                Check(def.category == exp.arm, "兵科不符: " + def.unitId + " -> " + def.category);
                Check(def.countersRole == exp.counters, "克制职能编号不符: " + def.unitId + " -> " + def.countersRole);
                Check(Enum.IsDefined(typeof(GameEnums.UnitTacticalRole), def.tacticalRole), "非法战术职能: " + def.unitId);
                Check(def.requiredInnovations != null && def.requiredInnovations.Count == 1 && def.requiredInnovations[0] == exp.innovation, "兵种革新引用不符: " + def.unitId);
                seenRoles.Add(def.tacticalRole);
                // 兵科与职能必须一致：步兵职能 0..2；骑兵职能 3..5；海军职能 6..7
                int role = (int)def.tacticalRole;
                if (role <= (int)GameEnums.UnitTacticalRole.MissileInfantry) Check(def.category == GameEnums.UnitArmType.Infantry, "职能与步兵兵科不一致: " + def.unitId);
                else if (role <= (int)GameEnums.UnitTacticalRole.Chariot) Check(def.category == GameEnums.UnitArmType.Cavalry, "职能与骑兵兵科不一致: " + def.unitId);
                else Check(def.category == GameEnums.UnitArmType.Navy, "职能与海军兵科不一致: " + def.unitId);
            }
            Check(seenRoles.Count == 8, "真实数据应覆盖 8 个战术职能，实际 " + seenRoles.Count);
            Check(UnitCatalog.All[102].armor == 6f && UnitCatalog.All[102].brace == 0.35f, "102 钢甲步兵应保留原装备数值");

            // ===== 3. 分类轴不再充当“精锐拼合元件”：混编/克制/权重只看职能 =====
            float[] weights = UnitCombatRules.BuildRoleWeights(Roster((101, 10f), (102, 10f)), UnitCatalog.All);
            Check(weights[(int)GameEnums.UnitTacticalRole.HeavyInfantry] > 0f, "101/102 应共同计入重装步兵权重");
            for (int i = 0; i < weights.Length; i++)
            {
                if (i != (int)GameEnums.UnitTacticalRole.HeavyInfantry) Check(weights[i] == 0f, "101+102 不应产生其他职能权重: role=" + i);
            }
            Check(UnitCombatRules.ComputeCombinedArmsBonus(Roster((101, 10f), (102, 10f)), UnitCatalog.All) == 0f, "101+102 同为重装步兵，不应获得两角色混编 +3%");
            float[] pooled = UnitCombatRules.ComputeCounterReduction(Roster((101, 10f), (102, 10f)), Roster((111, 10f)), UnitCatalog.All);
            Near(0.105f, pooled[(int)GameEnums.UnitTacticalRole.HeavyInfantry], 0.0001f, "101+102 被同一重装步兵池克制（10*60*0.35/(10*80+10*120)=0.105）");
            float[] shockRed = UnitCombatRules.ComputeCounterReduction(Roster((201, 10f)), Roster((101, 10f), (102, 10f)), UnitCatalog.All);
            Check(shockRed[(int)GameEnums.UnitTacticalRole.ShockCavalry] > 0.3f && shockRed[(int)GameEnums.UnitTacticalRole.ShockCavalry] <= UnitCombatRules.CounterReductionCap + 0.0001f, "101+102 的克制压力合并后仍受 45% 封顶");
            Near(0.03f, UnitCombatRules.ComputeCombinedArmsBonus(Roster((101, 10f), (110, 10f)), UnitCatalog.All), 0.0001f, "重装+投射仍是两职能 +3%");
            float[] many = UnitCombatRules.BuildRoleWeights(Roster((100, 10f), (101, 10f), (102, 10f), (110, 10f), (200, 10f), (201, 10f)), UnitCatalog.All);
            Check(many[(int)GameEnums.UnitTacticalRole.HeavyInfantry] > UnitCombatRules.GetRosterWeight(Roster((101, 10f)), UnitCatalog.All), "101+102 权重合并到重装步兵");
            Near(0.12f, UnitCombatRules.ComputeCombinedArmsBonus(Roster((100, 10f), (101, 10f), (102, 10f), (110, 10f), (200, 10f), (201, 10f)), UnitCatalog.All), 0.0001f, "五职能混编封顶 +12%（102 不额外计一职能）");

            // ===== 4. 文化传统按职能映射：102 与 101 一样属于重装步兵 =====
            UnitCultureProfile laethis = ProfileOf(new[] { "trad_agrarian_rites", "trad_craft_guild", "trad_ancestor_cult", "trad_valley_elite" }, "ethos_scholarly");
            Near(1.15f, laethis.GetPowerMultiplier(UnitCatalog.All[101]), 0.0001f, "laethis 对 101 重装步兵 levy .15");
            Near(1.15f, laethis.GetPowerMultiplier(UnitCatalog.All[102]), 0.0001f, "laethis 对 102 钢甲步兵同样 levy .15");
            Near(0.95f, laethis.GetCasualtyMultiplier(UnitCatalog.All[102]), 0.0001f, "102 陆战防御乘区");
            UnitCultureProfile steppe = ProfileOf(new[] { "trad_pastoral_riding" }, "ethos_warlike");
            Near(1.20f, steppe.GetPowerMultiplier(UnitCatalog.All[102]), 0.0001f, "steppe 对 102：levy .15 + warfare .05");
            Near(1.15f, steppe.GetPowerMultiplier(UnitCatalog.All[201]), 0.0001f, "steppe 对 201 冲击骑：cavalry .10 + warfare .05（102 不再充当额外骑兵角色）");

            // ===== 5. 质量等级：5 档、阈值与原 GetTrainingLevel 一致、连续不跳变 =====
            Check(UnitQualityRules.GradeFromTraining(-10f) == GameEnums.UnitQualityGrade.Militia, "负训练→民兵");
            Check(UnitQualityRules.GradeFromTraining(0f) == GameEnums.UnitQualityGrade.Militia, "0训练→民兵");
            Check(UnitQualityRules.GradeFromTraining(19.99f) == GameEnums.UnitQualityGrade.Militia, "19.99→民兵");
            Check(UnitQualityRules.GradeFromTraining(20f) == GameEnums.UnitQualityGrade.Recruit, "20→新兵");
            Check(UnitQualityRules.GradeFromTraining(39.99f) == GameEnums.UnitQualityGrade.Recruit, "39.99→新兵");
            Check(UnitQualityRules.GradeFromTraining(40f) == GameEnums.UnitQualityGrade.Regular, "40→常备");
            Check(UnitQualityRules.GradeFromTraining(59.99f) == GameEnums.UnitQualityGrade.Regular, "59.99→常备");
            Check(UnitQualityRules.GradeFromTraining(60f) == GameEnums.UnitQualityGrade.Veteran, "60→老兵");
            Check(UnitQualityRules.GradeFromTraining(79.99f) == GameEnums.UnitQualityGrade.Veteran, "79.99→老兵");
            Check(UnitQualityRules.GradeFromTraining(80f) == GameEnums.UnitQualityGrade.Elite, "80→精锐");
            Check(UnitQualityRules.GradeFromTraining(100f) == GameEnums.UnitQualityGrade.Elite, "100→精锐");
            Check(UnitQualityRules.GradeFromTraining(500f) == GameEnums.UnitQualityGrade.Elite, "超界仍钳到精锐");
            Check(UnitQualityRules.GradeFromTraining(float.NaN) == GameEnums.UnitQualityGrade.Militia, "NaN训练回退民兵");
            Check(UnitQualityRules.GetGradeName(0f) == "民兵" && UnitQualityRules.GetGradeName(20f) == "新兵" && UnitQualityRules.GetGradeName(40f) == "常备" && UnitQualityRules.GetGradeName(60f) == "老兵" && UnitQualityRules.GetGradeName(80f) == "精锐", "五档名称应与旧 GetTrainingLevel 一致");
            Near(0.85f, UnitQualityRules.PowerMultiplier(0f), 0.0001f, "训练0战力乘区0.85");
            Near(1.00f, UnitQualityRules.PowerMultiplier(50f), 0.0001f, "训练50战力乘区1.00");
            Near(1.15f, UnitQualityRules.PowerMultiplier(100f), 0.0001f, "训练100战力乘区1.15");
            Near(0.85f, UnitQualityRules.PowerMultiplier(-50f), 0.0001f, "负训练钳到0.85");
            Near(1.15f, UnitQualityRules.PowerMultiplier(500f), 0.0001f, "超界训练钳到1.15");
            Near(0.003f, UnitQualityRules.PowerMultiplier(80f) - UnitQualityRules.PowerMultiplier(79f), 0.0001f, "跨精锐阈值战力连续（无离散跳变）");
            Near(1.0f, UnitQualityRules.OrganizationDamageMultiplier(0f), 0.0001f, "组织损失0训练=1.0");
            Near(0.75f, UnitQualityRules.OrganizationDamageMultiplier(50f), 0.0001f, "组织损失50训练=0.75");
            Near(0.5f, UnitQualityRules.OrganizationDamageMultiplier(100f), 0.0001f, "组织损失100训练=0.5");
            Near(0.10f, UnitQualityRules.RetreatModifier(0f), 0.0001f, "溃退训练项0训练=+0.10");
            Near(0f, UnitQualityRules.RetreatModifier(50f), 0.0001f, "溃退训练项50训练=0");
            Near(-0.10f, UnitQualityRules.RetreatModifier(100f), 0.0001f, "溃退训练项100训练=-0.10");
            Near(0.8f, UnitQualityRules.PursuitEfficiencyMultiplier(0f), 0.0001f, "追击训练项0训练=0.8");
            Near(1.0f, UnitQualityRules.PursuitEfficiencyMultiplier(50f), 0.0001f, "追击训练项50训练=1.0");
            Near(1.2f, UnitQualityRules.PursuitEfficiencyMultiplier(100f), 0.0001f, "追击训练项100训练=1.2");
            // 质量不改变兵种职能/克制：同兵种任意训练等级下，角色仍是定义好的职能
            Check(UnitCatalog.All[102].tacticalRole == GameEnums.UnitTacticalRole.HeavyInfantry, "钢甲步兵在精锐训练下仍是重装步兵职能");
            Check(!(UnitCatalog.All[102].countersRole == (int)GameEnums.UnitTacticalRole.ShockCavalry && UnitCatalog.All[102].counterStrength <= 0f), "102 仍克制冲击骑兵");

            // ===== 6. 源码接线：Army/CombatManager 统一走 UnitQualityRules =====
            string enumSrc = ReadSource(root, "MyriadCreation/Assets/Scripts/Core/MyriadCreation.Core.Enums/GameEnums.cs");
            Check(enumSrc.Contains("enum UnitQualityGrade") && enumSrc.Contains("Elite = 4") && !enumSrc.Contains("EliteInfantry"), "GameEnums 应定义质量等级且不再含 EliteInfantry");
            string armySrc = ReadSource(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/Army.cs");
            Check(armySrc.Contains("UnitQualityRules.GradeFromTraining(training)"), "Army.QualityGrade 应派生自 UnitQualityRules");
            Check(armySrc.Contains("UnitQualityRules.PowerMultiplier(training)"), "Army 战力应走质量规则");
            Check(armySrc.Contains("UnitQualityRules.GetGradeName(training)"), "Army.GetTrainingLevel 应委托质量规则");
            Check(armySrc.Contains("UnitQualityRules.RetreatModifier(training)"), "Army.ShouldRetreat 应走质量规则");
            Check(armySrc.Contains("UnitQualityRules.PursuitEfficiencyMultiplier(training)"), "Army 追击应走质量规则");
            Check(!armySrc.Contains("0.85f + training") && !armySrc.Contains("0.8f + training"), "Army 不应残留旧训练公式");
            string combatSrc = ReadSource(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/CombatManager.cs");
            Check(combatSrc.Contains("UnitQualityRules.OrganizationDamageMultiplier(attacker.training)") && combatSrc.Contains("UnitQualityRules.OrganizationDamageMultiplier(defender.training)"), "CombatManager 组织损失应走质量规则");
            Check(!combatSrc.Contains("1f - attacker.training / 100f * 0.5f"), "CombatManager 不应残留旧训练公式");
            string worldSrc = ReadSource(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs");
            Check(worldSrc.Contains("AddUnitDef(102, \"钢甲步兵\""), "GameWorld 兜底名称应为钢甲步兵");
            Check(worldSrc.Contains("SetUnitCombatProfile(102, GameEnums.UnitTacticalRole.HeavyInfantry, 4, 0.30f"), "GameWorld 兜底 102 应为 HeavyInfantry 且克制编号 4");
            Check(!worldSrc.Contains("EliteInfantry"), "GameWorld 不应再引用 EliteInfantry");
            string qualitySrc = ReadSource(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/UnitQualityRules.cs");
            Check(qualitySrc.Contains("RecruitThreshold = 20f") && qualitySrc.Contains("RegularThreshold = 40f") && qualitySrc.Contains("VeteranThreshold = 60f") && qualitySrc.Contains("EliteThreshold = 80f"), "质量规则阈值常量缺失");

            Console.WriteLine("UNIT_CLASSIFICATION_CHECK_OK assertions=" + _assertions);
            return 0;
        }
    }
}
