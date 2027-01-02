using System.Collections.Generic;
using NUnit.Framework;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.Units;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>D258：兵种战斗纯规则（地形、克制、装甲穿透、混编协同、差异化伤亡）。</summary>
    public class UnitCombatRulesTests
    {
        private static Dictionary<int, UnitDef> Defs()
        {
            var defs = new Dictionary<int, UnitDef>();
            defs[100] = new UnitDef
            {
                unitId = 100, category = GameEnums.UnitArmType.Infantry, tacticalRole = GameEnums.UnitTacticalRole.LineInfantry,
                countersRole = (int)GameEnums.UnitTacticalRole.MissileInfantry, counterStrength = 0.30f,
                armor = 1f, defense = 8f, meleeAttack = 10f, manpowerCost = 50f, shock = 0.05f, brace = 0.10f,
                terrainModifiers = new Dictionary<GameEnums.TerrainTacticType, float>
                {
                    { GameEnums.TerrainTacticType.Forest, 1.10f }, { GameEnums.TerrainTacticType.Mountain, 0.95f }
                }
            };
            defs[101] = new UnitDef
            {
                unitId = 101, category = GameEnums.UnitArmType.Infantry, tacticalRole = GameEnums.UnitTacticalRole.HeavyInfantry,
                countersRole = (int)GameEnums.UnitTacticalRole.ShockCavalry, counterStrength = 0.40f,
                armor = 5f, defense = 15f, meleeAttack = 15f, manpowerCost = 80f, brace = 0.30f,
                terrainModifiers = new Dictionary<GameEnums.TerrainTacticType, float>
                {
                    { GameEnums.TerrainTacticType.Plain, 1.05f }, { GameEnums.TerrainTacticType.Forest, 0.85f }
                }
            };
            defs[102] = new UnitDef
            {
                unitId = 102, category = GameEnums.UnitArmType.Infantry, tacticalRole = GameEnums.UnitTacticalRole.HeavyInfantry,
                countersRole = (int)GameEnums.UnitTacticalRole.ShockCavalry, counterStrength = 0.30f,
                armor = 6f, defense = 22f, meleeAttack = 20f, manpowerCost = 120f, brace = 0.35f,
                terrainModifiers = new Dictionary<GameEnums.TerrainTacticType, float>()
            };
            defs[110] = new UnitDef
            {
                unitId = 110, category = GameEnums.UnitArmType.Infantry, tacticalRole = GameEnums.UnitTacticalRole.MissileInfantry,
                countersRole = (int)GameEnums.UnitTacticalRole.LineInfantry, counterStrength = 0.25f,
                armor = 1f, defense = 6f, rangedAttack = 12f, manpowerCost = 40f, brace = 0.05f,
                terrainModifiers = new Dictionary<GameEnums.TerrainTacticType, float>{{ GameEnums.TerrainTacticType.Forest, 1.05f }}
            };
            defs[111] = new UnitDef
            {
                unitId = 111, category = GameEnums.UnitArmType.Infantry, tacticalRole = GameEnums.UnitTacticalRole.MissileInfantry,
                countersRole = (int)GameEnums.UnitTacticalRole.HeavyInfantry, counterStrength = 0.35f,
                armor = 2f, armorPenetration = 7f, defense = 8f, rangedAttack = 18f, manpowerCost = 60f,
                terrainModifiers = new Dictionary<GameEnums.TerrainTacticType, float>()
            };
            defs[201] = new UnitDef
            {
                unitId = 201, category = GameEnums.UnitArmType.Cavalry, tacticalRole = GameEnums.UnitTacticalRole.ShockCavalry,
                countersRole = (int)GameEnums.UnitTacticalRole.MissileInfantry, counterStrength = 0.35f,
                armor = 4f, defense = 18f, meleeAttack = 20f, rangedAttack = 8f, manpowerCost = 100f, shock = 0.25f,
                terrainModifiers = new Dictionary<GameEnums.TerrainTacticType, float>
                {
                    { GameEnums.TerrainTacticType.Plain, 1.15f }, { GameEnums.TerrainTacticType.Forest, 0.80f }
                }
            };
            defs[202] = new UnitDef
            {
                unitId = 202, category = GameEnums.UnitArmType.Cavalry, tacticalRole = GameEnums.UnitTacticalRole.ShockCavalry,
                countersRole = (int)GameEnums.UnitTacticalRole.MissileInfantry, counterStrength = 0.35f,
                armor = 8f, defense = 25f, meleeAttack = 28f, rangedAttack = 10f, manpowerCost = 150f, shock = 0.30f,
                terrainModifiers = new Dictionary<GameEnums.TerrainTacticType, float>()
            };
            return defs;
        }

        [Test]
        public void TerrainModifiers_AreExplicitAndContextual()
        {
            var defs = Defs();
            var inf = new Dictionary<int, float> { { 100, 10f } };
            var cav = new Dictionary<int, float> { { 201, 10f } };
            float infForest = UnitCombatRules.EvaluatePower(inf, null, defs, GameEnums.TerrainTacticType.Forest);
            float infPlain = UnitCombatRules.EvaluatePower(inf, null, defs, GameEnums.TerrainTacticType.Plain);
            Assert.Greater(infForest, infPlain, "轻装步兵在森林应获得地形修正");
            float cavForest = UnitCombatRules.EvaluatePower(cav, null, defs, GameEnums.TerrainTacticType.Forest);
            float cavPlain = UnitCombatRules.EvaluatePower(cav, null, defs, GameEnums.TerrainTacticType.Plain);
            Assert.Less(cavForest, cavPlain, "重骑兵在森林应受到地形惩罚");
        }

        [Test]
        public void ArmorPenetration_CancelsArmorMitigation()
        {
            float light = UnitCombatRules.ArmorDamageMultiplier(8f, 0f);
            float crossbow = UnitCombatRules.ArmorDamageMultiplier(8f, 7f);
            Assert.Less(light, crossbow, "破甲应提高对高装甲目标的伤害倍率");
            Assert.AreEqual(1f, UnitCombatRules.ArmorDamageMultiplier(8f, 20f), 0.001f);
            Assert.GreaterOrEqual(UnitCombatRules.ArmorDamageMultiplier(10000f, 0f), 0.4f, "减免应封顶 60%");
            Assert.Less(UnitCombatRules.ArmorDamageMultiplier(10000f, 0f), 0.41f);
        }

        [Test]
        public void Counter_ScalesWithCoverageAndCapsAt45Percent()
        {
            var defs = Defs();
            var cav = new Dictionary<int, float> { { 201, 10f } };
            var heavy = new Dictionary<int, float> { { 101, 10f } };
            var light = new Dictionary<int, float> { { 100, 10f } };
            float[] againstHeavy = UnitCombatRules.ComputeCounterReduction(cav, heavy, defs);
            Assert.Greater(againstHeavy[(int)GameEnums.UnitTacticalRole.ShockCavalry], 0.3f);
            float powerVsHeavy = UnitCombatRules.EvaluatePower(cav, heavy, defs, GameEnums.TerrainTacticType.Plain);
            float powerVsLight = UnitCombatRules.EvaluatePower(cav, light, defs, GameEnums.TerrainTacticType.Plain);
            Assert.Less(powerVsHeavy, powerVsLight, "被枪阵克制时重骑兵战力应下降");
            var heavyFlood = new Dictionary<int, float> { { 101, 30f } };
            float[] capped = UnitCombatRules.ComputeCounterReduction(cav, heavyFlood, defs);
            Assert.LessOrEqual(capped[(int)GameEnums.UnitTacticalRole.ShockCavalry], UnitCombatRules.CounterReductionCap + 0.0001f);
        }

        [Test]
        public void CombinedArmsBonus_RewardsDiversityWithThresholdAndCap()
        {
            var defs = Defs();
            var mono = new Dictionary<int, float> { { 101, 10f } };
            var two = new Dictionary<int, float> { { 101, 10f }, { 110, 10f } };
            var three = new Dictionary<int, float> { { 101, 10f }, { 110, 10f }, { 201, 10f } };
            Assert.AreEqual(0f, UnitCombatRules.ComputeCombinedArmsBonus(mono, defs), 0.0001f);
            Assert.AreEqual(0.03f, UnitCombatRules.ComputeCombinedArmsBonus(two, defs), 0.0001f);
            Assert.AreEqual(0.06f, UnitCombatRules.ComputeCombinedArmsBonus(three, defs), 0.0001f);
            var token = new Dictionary<int, float> { { 101, 100f }, { 110, 1f } };
            Assert.AreEqual(0f, UnitCombatRules.ComputeCombinedArmsBonus(token, defs), 0.0001f, "权重低于 8% 的陪衬兵种不应触发混编");
            var heavyVariants = new Dictionary<int, float> { { 101, 10f }, { 102, 10f } };
            Assert.AreEqual(0f, UnitCombatRules.ComputeCombinedArmsBonus(heavyVariants, defs), 0.0001f, "同为重装步兵的不同装备/质量不应被算作两个职能");
        }

        [Test]
        public void ApplyWeightedLosses_GivesArmoredHeavyInfantryFewerCasualties()
        {
            var defs = Defs();
            var roster = new Dictionary<int, float> { { 100, 10f }, { 102, 10f } };
            float lost = UnitCombatRules.ApplyWeightedLosses(roster, defs, 0.2f);
            Assert.AreEqual(4f, lost, 0.05f);
            float lightLoss = 10f - roster[100];
            float heavyLoss = 10f - roster[102];
            Assert.Greater(lightLoss, heavyLoss, "低防低甲单位应承担更多损失");
            Assert.Less(heavyLoss, 2f, "高甲重装步兵损失应低于平均");
        }
    }
}
