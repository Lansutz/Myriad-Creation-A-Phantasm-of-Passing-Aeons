using System.Collections.Generic;
using NUnit.Framework;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Units;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>D261：军队长期特质 vs 短期修正，以及山地战专精与人口块编成的结合。</summary>
    public class ArmyModifierRulesTests
    {
        [TearDown]
        public void TearDown()
        {
            ArmyModifierCatalog.ResetContent();
        }

        [Test]
        public void PermanentTraits_HaveBoundedSlotsAndSpecializationLimit()
        {
            var army = new Army();
            Assert.IsTrue(army.AddPermanentTrait("mountain_specialist", out string reason), reason);
            Assert.IsFalse(army.AddPermanentTrait("mountain_specialist", out reason));
            Assert.AreEqual("已拥有该特质", reason);
            Assert.AreNotEqual(0, army.traitIds.Count);

            ArmyModifierCatalog.LoadFromContent(new[]
            {
                new ArmyModifierContentDef { modifierId = "test_spec2", displayName = "测试特化2", permanent = true, isSpecialization = true }
            });
            Assert.IsFalse(army.AddPermanentTrait("test_spec2", out reason));
            Assert.AreEqual("专门兵种特化槽已满", reason);
            Assert.IsTrue(army.RemovePermanentTrait("mountain_specialist"));
            Assert.IsTrue(army.AddPermanentTrait("test_spec2", out reason));
        }

        [Test]
        public void TemporaryModifiers_RefreshAndExpire()
        {
            var army = new Army();
            Assert.IsTrue(army.ApplyTemporaryModifier("forced_march", 0, out string reason), reason);
            Assert.AreEqual(20, army.temporaryModifiers[0].remainingDays);
            Assert.IsTrue(army.ApplyTemporaryModifier("forced_march", 30, out reason));
            Assert.AreEqual(30, army.temporaryModifiers[0].remainingDays);
            Assert.AreEqual(1, army.temporaryModifiers.Count, "重复施加同一修正应刷新/延长而非叠层");
            Assert.AreEqual(0, army.TickTemporaryModifiers());
            Assert.AreEqual(29, army.temporaryModifiers[0].remainingDays);
            Assert.IsFalse(army.ApplyTemporaryModifier("mountain_specialist", 0, out reason));
        }

        [Test]
        public void MountainSpecialist_TradesMountainBonusForOutOfTerrainPenalty()
        {
            var traits = new List<string> { "mountain_specialist" };
            var none = new List<ArmyModifierState>();
            Assert.AreEqual(1.25f, ArmyModifierRules.GetPowerMultiplier(traits, none, MyriadCreation.Core.Enums.GameEnums.TerrainTacticType.Mountain), 0.0001f);
            Assert.AreEqual(0.90f, ArmyModifierRules.GetPowerMultiplier(traits, none, MyriadCreation.Core.Enums.GameEnums.TerrainTacticType.Plain), 0.0001f);
            Assert.AreEqual(0.80f, ArmyModifierRules.GetSupplyMultiplier(traits, none, MyriadCreation.Core.Enums.GameEnums.TerrainTacticType.Mountain), 0.0001f);
            Assert.AreEqual(1.05f, ArmyModifierRules.GetSupplyMultiplier(traits, none, MyriadCreation.Core.Enums.GameEnums.TerrainTacticType.Plain), 0.0001f);
            var forced = new List<ArmyModifierState> { new ArmyModifierState { modifierId = "forced_march", remainingDays = 20 } };
            Assert.AreEqual(1.20f, ArmyModifierRules.GetSpeedMultiplier(new List<string>(), forced, MyriadCreation.Core.Enums.GameEnums.TerrainTacticType.Plain), 0.0001f);
            Assert.AreEqual(1.35f, ArmyModifierRules.GetSpeedMultiplier(traits, forced, MyriadCreation.Core.Enums.GameEnums.TerrainTacticType.Mountain), 0.0001f);
        }
    }
}
