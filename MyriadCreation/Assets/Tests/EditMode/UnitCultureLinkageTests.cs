using System.Collections.Generic;
using NUnit.Framework;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.Units;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>D259：文化传统/族群气质 effect 键 → 兵种战力、伤亡、速度乘区。</summary>
    public class UnitCultureLinkageTests
    {
        private static Dictionary<int, UnitDef> Defs()
        {
            return new Dictionary<int, UnitDef>
            {
                { 100, new UnitDef { unitId = 100, tacticalRole = GameEnums.UnitTacticalRole.LineInfantry, defense = 8f, meleeAttack = 10f, manpowerCost = 50f, terrainModifiers = new Dictionary<GameEnums.TerrainTacticType, float>() } },
                { 102, new UnitDef { unitId = 102, tacticalRole = GameEnums.UnitTacticalRole.EliteInfantry, defense = 22f, meleeAttack = 20f, manpowerCost = 120f, terrainModifiers = new Dictionary<GameEnums.TerrainTacticType, float>() } },
                { 110, new UnitDef { unitId = 110, tacticalRole = GameEnums.UnitTacticalRole.MissileInfantry, defense = 6f, rangedAttack = 12f, manpowerCost = 40f, terrainModifiers = new Dictionary<GameEnums.TerrainTacticType, float>() } },
                { 201, new UnitDef { unitId = 201, tacticalRole = GameEnums.UnitTacticalRole.ShockCavalry, defense = 18f, meleeAttack = 20f, manpowerCost = 100f, terrainModifiers = new Dictionary<GameEnums.TerrainTacticType, float>() } },
                { 300, new UnitDef { unitId = 300, tacticalRole = GameEnums.UnitTacticalRole.Warship, defense = 18f, meleeAttack = 12f, manpowerCost = 80f, terrainModifiers = new Dictionary<GameEnums.TerrainTacticType, float>() } }
            };
        }

        private static UnitCultureProfile Profile(params (string key, float value)[] effects)
        {
            var list = new List<KeyValuePair<string, float>>();
            foreach (var e in effects) list.Add(new KeyValuePair<string, float>(e.key, e.value));
            return UnitCultureProfile.FromEffects(list);
        }

        [Test]
        public void TraditionKeys_MapToExpectedRoles()
        {
            var defs = Defs();
            var profile = Profile(("levy", 0.15f), ("cavalry", 0.10f), ("navy", 0.05f), ("defense", 0.05f), ("mobility", 0.05f));
            Assert.AreEqual(1.15f, profile.GetPowerMultiplier(defs[100]), 0.0001f);
            Assert.AreEqual(1.0f, profile.GetPowerMultiplier(defs[102]), 0.0001f);
            Assert.AreEqual(1.0f, profile.GetPowerMultiplier(defs[110]), 0.0001f);
            Assert.AreEqual(1.10f, profile.GetPowerMultiplier(defs[201]), 0.0001f);
            Assert.AreEqual(1.05f, profile.GetPowerMultiplier(defs[300]), 0.0001f);
            Assert.AreEqual(0.95f, profile.GetCasualtyMultiplier(defs[100]), 0.0001f);
            Assert.AreEqual(1.0f, profile.GetCasualtyMultiplier(defs[300]), 0.0001f);
            Assert.AreEqual(1.05f, profile.GetSpeedMultiplier(defs[100]), 0.0001f);
        }

        [Test]
        public void TraditionKeys_AreBounded()
        {
            var defs = Defs();
            var stacked = Profile(("levy", 0.15f), ("warfare", 0.20f), ("levy", 0.20f));
            Assert.AreEqual(1.35f, stacked.GetPowerMultiplier(defs[100]), 0.0001f, "战力加成应封顶 +35%");
            var endurance = Profile(("combat_loss", -0.10f));
            Assert.AreEqual(0.90f, endurance.GetCasualtyMultiplier(defs[300]), 0.0001f);
            var extreme = Profile(("combat_loss", -5f));
            Assert.AreEqual(0.5f, extreme.GetCasualtyMultiplier(defs[100]), 0.0001f);
        }

        [Test]
        public void CultureProfile_ScalesPowerAndLosses()
        {
            var defs = Defs();
            var laethis = Profile(("levy", 0.15f), ("defense", 0.05f));
            float baseline = UnitCombatRules.EvaluatePower(new Dictionary<int, float> { { 100, 10f } }, null, defs, GameEnums.TerrainTacticType.Plain);
            float withTradition = UnitCombatRules.EvaluatePower(new Dictionary<int, float> { { 100, 10f } }, null, defs, GameEnums.TerrainTacticType.Plain, laethis);
            Assert.AreEqual(baseline * 1.15f, withTradition, 0.001f);
            var roster = new Dictionary<int, float> { { 100, 10f } };
            float lost = UnitCombatRules.ApplyWeightedLosses(roster, defs, 0.2f, laethis);
            Assert.AreEqual(1.9f, lost, 0.001f, "defense 0.05 应使损失 2 降为 1.9");
        }
    }
}
