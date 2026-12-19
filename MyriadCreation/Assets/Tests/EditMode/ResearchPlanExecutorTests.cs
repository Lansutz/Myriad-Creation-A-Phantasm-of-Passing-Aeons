using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Simulation.ContentHost;
using MyriadCreation.Simulation.Planning;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.WorldState;
using MyriadCreation.World.Generation;

namespace MyriadCreation.Tests.EditMode
{
    public class ResearchPlanExecutorTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            ContentRegistry.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _objects)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            _objects.Clear();
        }

        [Test]
        public void VerificationProgress_UsesEffectiveScholarship()
        {
            var go = new GameObject("ResearchExecutorWorld");
            _objects.Add(go);
            var world = go.AddComponent<GameWorld>();
            world.mapWidth = 8;
            world.mapHeight = 8;
            world.SetupOptions = WorldSetupOptions.CreateStandard();
            world.InitializeWorld();
            world.realms[0] = new RealmData { realmId = 0 };

            CharacterData researcher = world.Characters.CreateCharacter(
                "研", "测", 40, true, 0, 0, -1, CharacterRole.Scholar);
            researcher.realmId = 0;
            researcher.scholarship = 50f;
            researcher.traits.Add(new PersonalityTrait
            {
                traitId = "test_effective_scholarship",
                learningMod = -40f
            });
            researcher.GetEffectiveStats(
                out _, out _, out _, out _, out _, out float effectiveScholarship, out _);
            Assert.AreEqual(10f, effectiveScholarship, 0.001f, "测试前置：有效学识应不同于原始学识");

            const int innovationId = 987101;
            world.Innovations.RegisterInnovation(new InnovationDef
            {
                innovationId = innovationId,
                innovationName = "有效学识验证",
                field = InnovationField.Craft,
                researchCost = 10000f
            });
            Plan plan = world.ResearchPlans.CreateResearchPlan(
                researcher, world.Innovations.GetInnovation(innovationId), 1f);
            Assert.IsNotNull(plan);
            Assert.IsTrue(world.ResearchPlans.StartResearchPlan(plan.planId));

            world.Plans.DailyTick(1, 1f);

            Assert.IsTrue(world.ResearchPlans.TryGetResearchData(
                plan.planId, out ResearchPlanData data));
            // 有效学识 10：(0.004 + 0.1×0.012)×(0.75+1×0.5)=0.0065。
            // 若错误使用原始学识 50，结果会是 0.0125。
            Assert.AreEqual(0.0065f, data.verificationProgress, 0.00001f);
            Assert.AreEqual(0.0065f, plan.progress, 0.00001f);
        }
    }
}
