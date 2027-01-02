using System;
using System.Collections.Generic;
using NUnit.Framework;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Units;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>D262：军务修正——常设教范（长期/地形专精）与临时军况（短期/地形适应），含成本与训练门槛。</summary>
    public class ArmyModifierRulesTests
    {
        [TearDown]
        public void TearDown()
        {
            ArmyModifierCatalog.ResetContent();
        }

        [Test]
        public void Doctrines_HaveBoundedSlotsAndTerrainSpecializationLimit()
        {
            var army = new Army();
            Assert.IsTrue(army.AddDoctrine("mountain_specialist", out string reason), reason);
            Assert.IsFalse(army.AddDoctrine("mountain_specialist", out reason));
            Assert.AreEqual("已拥有该教范", reason);
            Assert.AreEqual(1, army.doctrineIds.Count);

            Assert.IsTrue(army.AddDoctrine("combined_arms_doctrine", out reason), reason);
            Assert.IsTrue(army.AddDoctrine("logistics_doctrine", out reason), reason);
            Assert.IsFalse(army.AddDoctrine("rapid_march_doctrine", out reason));
            Assert.AreEqual("教范槽已满", reason);
            Assert.IsTrue(army.RemoveDoctrine("logistics_doctrine"));
            Assert.IsFalse(army.AddDoctrine("plain_specialist", out reason));
            Assert.AreEqual("地形专精槽已满", reason);
            Assert.IsTrue(army.AddDoctrine("rapid_march_doctrine", out reason), reason);
        }

        [Test]
        public void Conditions_RefreshExpireAndOnlyOneTerrainAdaptation()
        {
            var army = new Army();
            Assert.IsTrue(army.ApplyCondition("mountain_adaptation", 0, out string reason), reason);
            Assert.AreEqual(14, army.conditions[0].remainingDays);
            Assert.IsFalse(army.ApplyCondition("desert_adaptation", 0, out reason));
            Assert.AreEqual("地形适应槽已满", reason);
            Assert.IsTrue(army.ApplyCondition("mountain_adaptation", 30, out reason));
            Assert.AreEqual(30, army.conditions[0].remainingDays);
            Assert.AreEqual(1, army.conditions.Count, "重复施加同一军况应刷新而非叠层");
            Assert.IsTrue(army.ApplyCondition("forced_march", 0, out reason), reason);
            Assert.AreEqual(0, army.TickConditions());
            Assert.AreEqual(29, army.conditions[0].remainingDays);
            Assert.IsTrue(army.ApplyCondition("victory_fervor", 1, out reason), reason);
            Assert.AreEqual(1, army.TickConditions());
            Assert.IsFalse(army.conditions.Exists(c => c.modifierId == "victory_fervor"));
        }

        [Test]
        public void EveryTerrainHasLongAndShortPair_WithExpectedShape()
        {
            GameEnums.TerrainTacticType[] terrains = (GameEnums.TerrainTacticType[])Enum.GetValues(typeof(GameEnums.TerrainTacticType));
            Assert.AreEqual(8, terrains.Length);
            foreach (GameEnums.TerrainTacticType terrain in terrains)
            {
                string specId = ArmyModifierRules.GetTerrainSpecializationId(terrain);
                string adaptId = ArmyModifierRules.GetTerrainAdaptationId(terrain);
                Assert.AreEqual(terrain + "_specialist", specId, "地形专精 id");
                Assert.IsTrue(specId != "" && adaptId != "");
                Assert.IsTrue(ArmyModifierCatalog.TryGet(specId, out ArmyModifierDef spec) && spec.IsTerrainSpecialization);
                Assert.IsTrue(ArmyModifierCatalog.TryGet(adaptId, out ArmyModifierDef adapt) && adapt.IsTerrainAdaptation);
                spec.Resolve(terrain, out float p, out _, out float c);
                Assert.Greater(p, 0f, "专精在偏好地形战力应为正: " + specId);
                Assert.Less(c, 0f, "专精在偏好地形应更省补给: " + specId);
                adapt.Resolve(terrain, out float ap, out _, out _);
                Assert.Greater(ap, 0f, "地形适应在偏好地形战力应为正: " + adaptId);
                GameEnums.TerrainTacticType other = terrains[((int)terrain + 1) % terrains.Length];
                spec.Resolve(other, out float op, out _, out _);
                Assert.Less(op, 0f, "地形专精离开偏好地形应付出代价: " + specId);
                adapt.Resolve(other, out float oap, out float oas, out float oac);
                Assert.AreEqual(0f, oap, 0.0001f);
                Assert.AreEqual(0f, oas, 0.0001f);
                Assert.AreEqual(0f, oac, 0.0001f);
            }
        }

        [Test]
        public void Acquisition_ChargesTreasuryAndChecksTraining()
        {
            var army = new Army();
            var realm = new RealmData { treasury = 500f };
            army.training = 20f;
            Assert.IsFalse(army.TryAcquireDoctrine(realm, "mountain_specialist", out string reason));
            StringAssert.Contains("训练不足", reason);
            Assert.AreEqual(500f, realm.treasury, 0.001f);
            army.training = 60f;
            Assert.IsTrue(army.TryAcquireDoctrine(realm, "mountain_specialist", out reason), reason);
            Assert.AreEqual(380f, realm.treasury, 0.001f);
            Assert.IsTrue(army.doctrineIds.Contains("mountain_specialist"));
            realm.treasury = 10f;
            Assert.IsFalse(army.TryAcquireDoctrine(realm, "combined_arms_doctrine", out reason));
            Assert.AreEqual("国库不足", reason);
            realm.treasury = 200f;
            Assert.IsTrue(army.TryAcquireCondition(realm, "mountain_adaptation", 0, out reason), reason);
            Assert.AreEqual(170f, realm.treasury, 0.001f);
            Assert.AreEqual(1, army.conditions.Count);
            Assert.AreEqual(14, army.conditions[0].remainingDays);
            Assert.IsFalse(army.TryAcquireCondition(realm, "camp_fever", 0, out reason));
            Assert.AreEqual("该军况不可主动采购", reason);
            Assert.IsFalse(army.TryAcquireCondition(realm, "desert_adaptation", 0, out reason));
            Assert.AreEqual("地形适应槽已满", reason);
        }
    }
}
