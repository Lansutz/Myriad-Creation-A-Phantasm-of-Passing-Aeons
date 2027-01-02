using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.Units;

namespace UnitCombatCheck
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

        private static Dictionary<int, float> Roster(params (int unitId, float count)[] items)
        {
            var roster = new Dictionary<int, float>();
            for (int i = 0; i < items.Length; i++) roster[items[i].unitId] = items[i].count;
            return roster;
        }

        private static int Main()
        {
            string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
            if (string.IsNullOrEmpty(root)) root = Directory.GetCurrentDirectory();
            string path = Path.Combine(root, "MyriadCreation/Assets/StreamingAssets/Base/Unit/Units.json");
            Check(File.Exists(path), "找不到 Units.json: " + path);
            var options = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true };
            UnitWrapper wrapper = JsonSerializer.Deserialize<UnitWrapper>(File.ReadAllText(path), options);
            Check(wrapper != null && wrapper.units != null, "Units.json 解析失败");
            Check(wrapper.units.Count == 14, "应有 14 个兵种，实际 " + (wrapper.units == null ? 0 : wrapper.units.Count));

            UnitCatalog.ResetContent();
            UnitCatalog.LoadFromContent(wrapper.units);
            Check(UnitCatalog.IsLoaded, "UnitCatalog 未加载");
            Check(UnitCatalog.All.Count == 14, "加载后应为 14 条");

            var seenRoles = new HashSet<GameEnums.UnitTacticalRole>();
            foreach (KeyValuePair<int, UnitDef> pair in UnitCatalog.All)
            {
                UnitDef def = pair.Value;
                Check(Enum.IsDefined(typeof(GameEnums.UnitTacticalRole), def.tacticalRole), "非法战术角色: " + def.unitId);
                seenRoles.Add(def.tacticalRole);
                Check(def.countersRole >= -1 && def.countersRole < UnitCombatRules.RoleCount, "克制角色越界: " + def.unitId);
                Check(def.counterStrength >= 0f && def.counterStrength <= UnitCombatRules.CounterReductionCap + 0.0001f, "克制强度越界: " + def.unitId);
                Check(def.armor >= 0f && def.armorPenetration >= 0f, "装甲/破甲不应为负: " + def.unitId);
                Check(def.shock >= 0f && def.shock <= 1f && def.brace >= 0f && def.brace <= 1f, "冲击/结阵应在 0..1: " + def.unitId);
                Check(def.terrainModifiers != null && def.terrainModifiers.Count > 0, "地形修正未加载: " + def.unitId);
                foreach (KeyValuePair<GameEnums.TerrainTacticType, float> tm in def.terrainModifiers)
                {
                    Check(tm.Value >= 0.25f && tm.Value <= 2f, "地形修正倍率越界: " + def.unitId);
                }
                if (def.category == GameEnums.UnitArmType.Navy)
                {
                    Check(def.cargoCapacity > 0f, "海军兵种载货量丢失: " + def.unitId);
                }
            }
            Check(seenRoles.Count == 8, "D260 战术职能应覆盖全部 8 项");
            Near(800f, UnitCatalog.All[303].cargoCapacity, 0.001f, "远洋贸易船载货量应为 800");
            Near(1.10f, UnitCatalog.All[100].terrainModifiers[GameEnums.TerrainTacticType.Forest], 0.001f, "轻装步兵森林修正");
            Near(1.15f, UnitCatalog.All[201].terrainModifiers[GameEnums.TerrainTacticType.Plain], 0.001f, "重骑兵平原修正");
            Near(0.80f, UnitCatalog.All[201].terrainModifiers[GameEnums.TerrainTacticType.Forest], 0.001f, "重骑兵森林修正");
            Near(7f, UnitCatalog.All[111].armorPenetration, 0.001f, "弩手破甲值");
            Near(8f, UnitCatalog.All[202].armor, 0.001f, "具装甲骑装甲值");
            Check(UnitCatalog.All[101].countersRole == (int)GameEnums.UnitTacticalRole.ShockCavalry, "重装步兵应克制冲击骑兵");
            Near(0.40f, UnitCatalog.All[101].counterStrength, 0.001f, "重装步兵克制强度");

            // ===== 地形：同一兵种在不同地形战力不同，且不依赖 tier =====
            var lightInf = Roster((100, 10f));
            var heavyCav = Roster((201, 10f));
            float infForest = UnitCombatRules.EvaluatePower(lightInf, null, UnitCatalog.All, GameEnums.TerrainTacticType.Forest);
            float infPlain = UnitCombatRules.EvaluatePower(lightInf, null, UnitCatalog.All, GameEnums.TerrainTacticType.Plain);
            Check(infForest > infPlain, "轻装步兵森林应强于平原");
            float cavForest = UnitCombatRules.EvaluatePower(heavyCav, null, UnitCatalog.All, GameEnums.TerrainTacticType.Forest);
            float cavPlain = UnitCombatRules.EvaluatePower(heavyCav, null, UnitCatalog.All, GameEnums.TerrainTacticType.Plain);
            Check(cavForest < cavPlain, "重骑兵森林应弱于平原");

            // ===== 装甲/破甲 =====
            float armorNoPen = UnitCombatRules.ArmorDamageMultiplier(8f, 0f);
            float armorCrossbow = UnitCombatRules.ArmorDamageMultiplier(8f, 7f);
            Check(armorCrossbow > armorNoPen, "破甲应提高对高装甲目标的伤害倍率");
            Near(1f, UnitCombatRules.ArmorDamageMultiplier(8f, 20f), 0.001f, "破甲超过装甲应无减免");
            Check(UnitCombatRules.ArmorDamageMultiplier(10000f, 0f) >= 0.4f, "装甲减免应封顶 60%");
            Check(UnitCombatRules.ArmorDamageMultiplier(10000f, 0f) < 0.41f, "装甲减免曲线应趋近封顶");
            float crossbowVsCataphract = UnitCombatRules.EvaluatePower(Roster((111, 10f)), Roster((202, 10f)), UnitCatalog.All, GameEnums.TerrainTacticType.Plain);
            float archerVsCataphract = UnitCombatRules.EvaluatePower(Roster((110, 10f)), Roster((202, 10f)), UnitCatalog.All, GameEnums.TerrainTacticType.Plain);
            Check(crossbowVsCataphract > archerVsCataphract, "弩手对具装甲骑应优于普通弓箭手");

            // ===== 角色克制：按覆盖率折算、封顶 45%、带对手时生效 =====
            var heavyInf = Roster((101, 10f));
            float[] reductionAgainstCav = UnitCombatRules.ComputeCounterReduction(heavyCav, heavyInf, UnitCatalog.All);
            Check(reductionAgainstCav[(int)GameEnums.UnitTacticalRole.ShockCavalry] > 0.3f, "重装步兵应克制冲击骑兵");
            float cavVsHeavy = UnitCombatRules.EvaluatePower(heavyCav, heavyInf, UnitCatalog.All, GameEnums.TerrainTacticType.Plain);
            float cavVsLight = UnitCombatRules.EvaluatePower(heavyCav, lightInf, UnitCatalog.All, GameEnums.TerrainTacticType.Plain);
            Check(cavVsHeavy < cavVsLight, "被克制时重骑兵战力应下降");
            float[] flooded = UnitCombatRules.ComputeCounterReduction(heavyCav, Roster((101, 40f)), UnitCatalog.All);
            Check(flooded[(int)GameEnums.UnitTacticalRole.ShockCavalry] <= UnitCombatRules.CounterReductionCap + 0.0001f, "克制压制不得超过 45%");
            var balanced = Roster((100, 1f), (101, 1f), (110, 1f), (200, 1f));
            float[] mixedReduction = UnitCombatRules.ComputeCounterReduction(balanced, heavyInf, UnitCatalog.All);
            Check(mixedReduction[(int)GameEnums.UnitTacticalRole.ShockCavalry] < 0.45f, "单一克制兵种不应同等压制混编全军");
            Check(UnitCombatRules.ComputeCounterReduction(balanced, heavyInf, UnitCatalog.All)[(int)GameEnums.UnitTacticalRole.LineInfantry] == 0f, "未被克制角色不应受损");

            // ===== 混编协同：门槛 8%、每多一角色 +3%、封顶 +12% =====
            Check(UnitCombatRules.ComputeCombinedArmsBonus(Roster((101, 10f)), UnitCatalog.All) == 0f, "单兵种不应有混编加成");
            Near(0.03f, UnitCombatRules.ComputeCombinedArmsBonus(Roster((101, 10f), (110, 10f)), UnitCatalog.All), 0.0001f, "两角色混编 +3%");
            Near(0.06f, UnitCombatRules.ComputeCombinedArmsBonus(Roster((101, 10f), (110, 10f), (201, 10f)), UnitCatalog.All), 0.0001f, "三兵种混编 +6%");
            Check(UnitCombatRules.ComputeCombinedArmsBonus(Roster((101, 100f), (110, 1f)), UnitCatalog.All) == 0f, "权重不足 8% 的陪衬不应触发混编");

            // ===== 差异化伤亡：总损失守恒，高防高甲损失更少 =====
            var mixed = Roster((100, 10f), (102, 10f));
            float lost = UnitCombatRules.ApplyWeightedLosses(mixed, UnitCatalog.All, 0.2f);
            Near(4f, lost, 0.05f, "总损失单位数应等于 20 × 0.2");
            float lightLoss = 10f - mixed[100];
            float heavyLoss = 10f - mixed[102];
            Check(lightLoss > heavyLoss, "低防低甲兵种应承担更多损失");
            Check(heavyLoss < 2f, "钢甲重装步兵损失应低于平均");
            Check(lost > 0f, "ApplyWeightedLosses 应返回实际损失");

            // ===== 确定性：同种子同输入必得同结果 =====
            float r1 = DeterministicRandom.Value01(42, 7, 1, 2, 1101);
            float r2 = DeterministicRandom.Value01(42, 7, 1, 2, 1101);
            float r3 = DeterministicRandom.Value01(42, 7, 1, 2, 1102);
            Near(r1, r2, 0f, "确定性随机同输入应相等");
            Check(r3 >= 0f && r3 < 1f && r3 != r1, "不同 salt 应得到不同随机值");
            float p1 = UnitCombatRules.EvaluatePower(mixed, heavyInf, UnitCatalog.All, GameEnums.TerrainTacticType.Plain);
            float p2 = UnitCombatRules.EvaluatePower(mixed, heavyInf, UnitCatalog.All, GameEnums.TerrainTacticType.Plain);
            Near(p1, p2, 0f, "战力评估应为纯函数");

            // ===== 加载清洗：非法/缺失值兜底 =====
            UnitCatalog.ResetContent();
            UnitCatalog.LoadFromContent(new List<UnitContentDef>
            {
                new UnitContentDef
                {
                    unitId = 199,
                    unitName = "边界兵种",
                    category = 99,
                    tacticalRole = 99,
                    countersRole = 3,
                    counterStrength = 0f,
                    armor = -3f,
                    armorPenetration = -1f,
                    shock = 4f,
                    brace = 9f,
                    terrainModifiers = new List<UnitTerrainModifierDef>
                    {
                        new UnitTerrainModifierDef { terrain = 9, multiplier = 1.2f },
                        new UnitTerrainModifierDef { terrain = (int)GameEnums.TerrainTacticType.Plain, multiplier = 9f }
                    }
                }
            });
            UnitDef clamped = UnitCatalog.All[199];
            Check(clamped.category == GameEnums.UnitArmType.Infantry, "非法军种应回退步兵");
            Check(clamped.tacticalRole == GameEnums.UnitTacticalRole.LineInfantry, "非法角色应回退线列步兵");
            Check(clamped.countersRole == -1 && clamped.counterStrength == 0f, "零克制强度应清空克制目标");
            Check(clamped.armor == 0f && clamped.armorPenetration == 0f, "负装甲/破甲应归零");
            Near(1f, clamped.shock, 0.001f, "shock 应封顶 1");
            Near(1f, clamped.brace, 0.001f, "brace 应封顶 1");
            Check(clamped.terrainModifiers.Count == 1, "非法地形应被丢弃");
            Near(2f, clamped.terrainModifiers[GameEnums.TerrainTacticType.Plain], 0.001f, "地形倍率应封顶 2");

            Console.WriteLine("UNIT_COMBAT_CHECK_OK assertions=" + _assertions + " data=14");
            return 0;
        }
    }
}
