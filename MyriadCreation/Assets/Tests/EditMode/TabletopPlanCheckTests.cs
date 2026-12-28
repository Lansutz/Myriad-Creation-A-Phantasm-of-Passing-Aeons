using System;
using System.Collections.Generic;
using NUnit.Framework;
using MyriadCreation.Simulation.Planning;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>D216：TRPG 骰点、区间概率、角色拼点与计划快照的核心契约（不依赖场景）。</summary>
    public class TabletopPlanCheckTests
    {
        [Test]
        public void Dice_BuildsExactDistributionAndBandProbabilities()
        {
            TabletopDiceExpression dice = TabletopDiceExpression.Parse("2d6+3");
            TabletopDistribution distribution = dice.BuildDistribution();
            Assert.AreEqual(5, distribution.minTotal);
            Assert.AreEqual(15, distribution.maxTotal);
            Assert.AreEqual(10f, (float)distribution.mean, 1e-4f);
            Assert.AreEqual(3f / 36f, (float)distribution.ProbabilityOf(7), 1e-5f);

            TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
            TabletopCheckProfile profile = TabletopCheckProfile.Create(new TabletopDiceExpression(1, 20, 0), 6);
            List<TabletopOutcomeBand> bands = TabletopCheckEngine.BuildBands(profile, 10, rules);
            double sum = 0.0;
            foreach (TabletopOutcomeBand band in bands) sum += band.probability;
            Assert.AreEqual(1f, (float)sum, 1e-5f, "分段概率合计应为 1");
            Assert.AreEqual(17f / 20f, (float)TabletopCheckEngine.CalculateSuccessProbability(profile, 10, rules), 1e-5f);
            Assert.AreEqual(TabletopOutcome.CriticalSuccess, TabletopCheckEngine.ResolveOutcome(10, rules));
            Assert.AreEqual(TabletopOutcome.PartialSuccess, TabletopCheckEngine.ResolveOutcome(-5, rules));
            Assert.AreEqual(TabletopOutcome.Failure, TabletopCheckEngine.ResolveOutcome(-6, rules));
        }

        [Test]
        public void CharacterProfile_UsesEffectiveAttributeAndSkillModifiers()
        {
            var character = new CharacterData { characterId = 5, scholarship = 50f, learningMod = 20f };
            character.skills[PlanCheckSkills.Study] = 35f;
            TabletopCheckProfile profile = CharacterCheckProfiles.Build(character, TabletopAttribute.Scholarship,
                PlanCheckSkills.Study, TabletopCheckRules.CreateDefault(), 1);
            Assert.AreEqual(70f, profile.attributeValue, 1e-4f);
            Assert.AreEqual(2, profile.attributeModifier);
            Assert.AreEqual(3, profile.skillModifier);
            Assert.AreEqual(6, profile.modifier);
            Assert.AreEqual(7, profile.MinTotal);
            Assert.AreEqual(26, profile.MaxTotal);
        }

        [Test]
        public void Contest_ProbabilitiesSumAndSeriesAmplifiesAdvantage()
        {
            TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
            var symmetric = new List<TabletopContestant>
            {
                new TabletopContestant("a", "甲", CharacterCheckProfiles.BuildFromValues(50f, 0f, rules)),
                new TabletopContestant("b", "乙", CharacterCheckProfiles.BuildFromValues(50f, 0f, rules))
            };
            TabletopContestProbabilityResult probabilities = TabletopContestEngine.CalculateProbabilities(symmetric, 2);
            Assert.AreEqual(0.05f, (float)probabilities.tieProbability, 1e-5f);
            Assert.AreEqual(0.5f, (float)probabilities.seriesWinProbabilities[0], 1e-5f);
            Assert.AreEqual(1f, (float)(probabilities.seriesWinProbabilities[0] + probabilities.seriesWinProbabilities[1]), 1e-5f);

            var uneven = new List<TabletopContestant>
            {
                new TabletopContestant("strong", "强", CharacterCheckProfiles.BuildFromValues(100f, 100f, rules)),
                new TabletopContestant("weak", "弱", CharacterCheckProfiles.BuildFromValues(0f, 0f, rules))
            };
            TabletopContestProbabilityResult unevenProbabilities = TabletopContestEngine.CalculateProbabilities(uneven, 2);
            Assert.Greater(unevenProbabilities.seriesWinProbabilities[0], unevenProbabilities.normalizedRoundWinProbabilities[0]);

            TabletopContestResult result = TabletopContestEngine.Resolve(uneven, 2, new System.Random(123), "test.contest");
            StringAssert.Contains(result.winnerContestantId, "strong");
            Assert.GreaterOrEqual(result.resolvedRounds, 2);
        }

        [Test]
        public void Contest_IsDeterministicAndRecordsSnapshotOnPlan()
        {
            TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
            var contestants = new List<TabletopContestant>
            {
                new TabletopContestant("1", "甲", CharacterCheckProfiles.BuildFromValues(100f, 100f, rules)),
                new TabletopContestant("2", "乙", CharacterCheckProfiles.BuildFromValues(0f, 0f, rules))
            };
            TabletopContestResult first = TabletopContestEngine.Resolve(contestants, 2, new System.Random(42), "intrigue.det");
            TabletopContestResult second = TabletopContestEngine.Resolve(contestants, 2, new System.Random(42), "intrigue.det");
            Assert.AreEqual(first.winnerContestantId, second.winnerContestantId);
            Assert.AreEqual(first.resolvedRounds, second.resolvedRounds);

            var plan = new Plan(1, PlanType.Intrigue, 1, 2, 1);
            PlanCheckSystem.RecordContest(plan, first, 1);
            Assert.AreEqual("contest", plan.lastCheckBand);
            Assert.AreEqual(first.winnerContestantId, plan.lastContestWinnerId);
            Assert.Greater(plan.lastContestWinProbability, 0.9f);
        }

        [Test]
        public void ChoiceOption_EvaluatesRequirementsAndPreviewsCheckOdds()
        {
            TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
            var actor = new TabletopChoiceActorSnapshot { actorId = "7" };
            actor.SetAttribute(TabletopAttribute.Conspiracy, 70f);
            actor.SetSkill(PlanCheckSkills.Intrigue, 40f);
            var option = new TabletopChoiceOption
            {
                optionId = "scheme.single",
                resolution = TabletopChoiceResolution.SingleCheck,
                attribute = TabletopAttribute.Conspiracy,
                skillId = PlanCheckSkills.Intrigue,
                difficulty = 15,
                aiWeight = 2,
                requirements = new List<TabletopChoiceRequirement>
                {
                    new TabletopChoiceRequirement
                    {
                        kind = TabletopChoiceRequirementKind.SkillAtLeast,
                        skillId = PlanCheckSkills.Intrigue,
                        threshold = 50f,
                        failureText = "需要密谋技能 50"
                    }
                }
            };
            TabletopChoiceEvaluation evaluation = TabletopChoiceEngine.EvaluateOption(option, actor, null, rules);
            Assert.IsTrue(evaluation.isVisible);
            Assert.IsFalse(evaluation.isEnabled);
            Assert.AreEqual("需要密谋技能 50", evaluation.disabledReason);
            Assert.AreEqual(0, evaluation.effectiveAiWeight);
            Assert.AreEqual(6, evaluation.preview.actorProfile.modifier);
            Assert.AreEqual(12f / 20f, (float)evaluation.preview.successProbability, 1e-5f);

            option.requirements.Clear();
            TabletopChoiceEvaluation enabled = TabletopChoiceEngine.EvaluateOption(option, actor, null, rules);
            Assert.IsTrue(enabled.isEnabled);
            Assert.AreEqual(2, enabled.effectiveAiWeight);
            Assert.AreEqual(6, enabled.preview.actorProfile.modifier);
            Assert.AreEqual(12f / 20f, (float)enabled.preview.successProbability, 1e-5f);
        }

        [Test]
        public void ChoiceOption_ResolvesDeterministicallyAndRecordsOnPlan()
        {
            TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
            var actor = new TabletopChoiceActorSnapshot { actorId = "7" };
            actor.SetAttribute(TabletopAttribute.Conspiracy, 70f);
            actor.SetSkill(PlanCheckSkills.Intrigue, 40f);
            var option = new TabletopChoiceOption
            {
                optionId = "scheme.resolve",
                resolution = TabletopChoiceResolution.SingleCheck,
                attribute = TabletopAttribute.Conspiracy,
                skillId = PlanCheckSkills.Intrigue,
                difficulty = 15,
                outcomes = new List<TabletopChoiceBranch>
                {
                    new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "scheme.success", effectId = "e.ok" },
                    new TabletopChoiceBranch { outcome = TabletopOutcome.Failure, resultCode = "scheme.failure", effectId = "e.bad" }
                }
            };
            TabletopChoiceResolutionResult first = TabletopChoiceEngine.Resolve(option, actor, null, "choice.edit", new System.Random(5), rules);
            TabletopChoiceResolutionResult second = TabletopChoiceEngine.Resolve(option, actor, null, "choice.edit", new System.Random(5), rules);
            Assert.IsTrue(first.isResolved);
            Assert.IsNotNull(first.checkResult);
            Assert.AreEqual(first.resultCode, second.resultCode);
            Assert.AreEqual(first.checkResult.total, second.checkResult.total);

            var plan = new Plan(2, PlanType.Custom, 7, -1, 1);
            PlanCheckSystem.RecordChoice(plan, first);
            Assert.AreEqual("choice.edit", plan.lastChoiceId);
            Assert.AreEqual("scheme.resolve", plan.lastChoiceOptionId);
            Assert.AreEqual(first.resultCode, plan.lastChoiceResultCode);
            Assert.AreEqual(first.checkResult.checkId, plan.lastCheckId);
        }
    }
}