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
            GameEnums.TerrainCategory[] terrains = (GameEnums.TerrainCategory[])Enum.GetValues(typeof(GameEnums.TerrainCategory));
            Assert.AreEqual(9, terrains.Length);
            foreach (GameEnums.TerrainCategory terrain in terrains)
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
                GameEnums.TerrainCategory other = terrains[((int)terrain + 1) % terrains.Length];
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

        [Test]
        public void SiegeModifiers_AreFortifiedContextOnly_NotTerrain()
        {
            // 设防情境：攻坚专精只占一个攻坚槽，并占用 3 个教范槽之一；与地形专精分槽。
            Assert.AreEqual("siege_specialist", ArmyModifierRules.GetFortificationSpecializationId());
            Assert.IsTrue(ArmyModifierCatalog.TryGet("siege_specialist", out ArmyModifierDef siege));
            Assert.IsFalse(siege.IsTerrainSpecific, "攻坚专精不是地形");
            Assert.IsTrue(siege.IsFortificationSpecialization);
            Assert.IsFalse(siege.IsTerrainSpecialization);

            var army = new Army();
            Assert.IsTrue(army.AddDoctrine("hill_specialist", out string reason), reason);
            Assert.IsTrue(army.AddDoctrine("siege_specialist", out reason), reason);
            Assert.IsTrue(army.AddDoctrine("combined_arms_doctrine", out reason), reason);
            Assert.IsFalse(army.AddDoctrine("logistics_doctrine", out reason));
            Assert.AreEqual("教范槽已满", reason);

            // 野外：攻坚不生效、也不扣属性；地形专精照常按地形解析。
            float fieldMultiplier = ArmyModifierRules.GetPowerMultiplier(army.doctrineIds, army.conditions, GameEnums.TerrainCategory.Hill, GameEnums.ArmyModifierContext.Field);
            Assert.AreEqual(1.22f + 0.05f, fieldMultiplier, 0.0001f, "丘陵专精+协同战法，攻坚在野外零效果");
            float siegeField = ArmyModifierRules.GetPowerMultiplier(army.doctrineIds, army.conditions, GameEnums.TerrainCategory.Hill, GameEnums.ArmyModifierContext.Field)
                - ArmyModifierRules.GetPowerMultiplier(new List<string> { "hill_specialist", "combined_arms_doctrine" }, army.conditions, GameEnums.TerrainCategory.Hill, GameEnums.ArmyModifierContext.Field);
            Assert.AreEqual(0f, siegeField, 0.0001f, "攻坚专精在野战情境贡献为 0");

            // 设防：在非偏好地形（N/A 用 Hill 对比：设防情境下攻坚 +30%，但地形专精基础偏差仍在）。
            float fortMultiplier = ArmyModifierRules.GetPowerMultiplier(army.doctrineIds, army.conditions, GameEnums.TerrainCategory.Plain, GameEnums.ArmyModifierContext.Fortified);
            Assert.AreEqual(1f - 0.08f + 0.30f + 0.05f, fortMultiplier, 0.0001f, "平原设防：丘陵专精离场偏差-8% + 攻坚+30% + 协同+5%");

            // 攻坚准备不占地形适应槽。
            Assert.IsTrue(army.ApplyCondition("mountain_adaptation", 0, out reason), reason);
            Assert.IsTrue(army.ApplyCondition("siege_adaptation", 0, out reason), reason);
            Assert.AreEqual(2, army.conditions.Count);
            // 平原设防情境：丘陵专精 -8% + 攻坚 +30% + 协同 +5% + 攻坚准备 +10% = +37%（山地适应在平原零效果）。
            float fortWithAdapt = ArmyModifierRules.GetPowerMultiplier(army.doctrineIds, army.conditions, GameEnums.TerrainCategory.Plain, GameEnums.ArmyModifierContext.Fortified);
            Assert.AreEqual(1.37f, fortWithAdapt, 0.0001f);
        }
    }
}
