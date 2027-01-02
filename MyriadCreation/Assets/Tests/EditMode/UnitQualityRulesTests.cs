using NUnit.Framework;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Units;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>D260：兵员质量是编制层等级，独立于兵种类型/战术职能。</summary>
    public class UnitQualityRulesTests
    {
        [Test]
        public void GradeFromTraining_FollowsThresholds()
        {
            Assert.AreEqual(GameEnums.UnitQualityGrade.Militia, UnitQualityRules.GradeFromTraining(-10f));
            Assert.AreEqual(GameEnums.UnitQualityGrade.Militia, UnitQualityRules.GradeFromTraining(0f));
            Assert.AreEqual(GameEnums.UnitQualityGrade.Militia, UnitQualityRules.GradeFromTraining(19.99f));
            Assert.AreEqual(GameEnums.UnitQualityGrade.Recruit, UnitQualityRules.GradeFromTraining(20f));
            Assert.AreEqual(GameEnums.UnitQualityGrade.Recruit, UnitQualityRules.GradeFromTraining(39.99f));
            Assert.AreEqual(GameEnums.UnitQualityGrade.Regular, UnitQualityRules.GradeFromTraining(40f));
            Assert.AreEqual(GameEnums.UnitQualityGrade.Regular, UnitQualityRules.GradeFromTraining(59.99f));
            Assert.AreEqual(GameEnums.UnitQualityGrade.Veteran, UnitQualityRules.GradeFromTraining(60f));
            Assert.AreEqual(GameEnums.UnitQualityGrade.Veteran, UnitQualityRules.GradeFromTraining(79.99f));
            Assert.AreEqual(GameEnums.UnitQualityGrade.Elite, UnitQualityRules.GradeFromTraining(80f));
            Assert.AreEqual(GameEnums.UnitQualityGrade.Elite, UnitQualityRules.GradeFromTraining(100f));
            Assert.AreEqual(GameEnums.UnitQualityGrade.Elite, UnitQualityRules.GradeFromTraining(150f));
            Assert.AreEqual(GameEnums.UnitQualityGrade.Militia, UnitQualityRules.GradeFromTraining(float.NaN));
            Assert.AreEqual("民兵", UnitQualityRules.GetGradeName(0f));
            Assert.AreEqual("新兵", UnitQualityRules.GetGradeName(20f));
            Assert.AreEqual("常备", UnitQualityRules.GetGradeName(40f));
            Assert.AreEqual("老兵", UnitQualityRules.GetGradeName(60f));
            Assert.AreEqual("精锐", UnitQualityRules.GetGradeName(80f));
        }

        [Test]
        public void TrainingModifiers_AreContinuousAndBounded()
        {
            Assert.AreEqual(0.85f, UnitQualityRules.PowerMultiplier(0f), 0.0001f);
            Assert.AreEqual(1.00f, UnitQualityRules.PowerMultiplier(50f), 0.0001f);
            Assert.AreEqual(1.15f, UnitQualityRules.PowerMultiplier(100f), 0.0001f);
            Assert.AreEqual(0.85f, UnitQualityRules.PowerMultiplier(-10f), 0.0001f);
            Assert.AreEqual(1.15f, UnitQualityRules.PowerMultiplier(150f), 0.0001f);
            Assert.AreEqual(0.003f, UnitQualityRules.PowerMultiplier(80f) - UnitQualityRules.PowerMultiplier(79f), 0.0001f, "跨过精锐阈值不应跳变");
            Assert.AreEqual(1.0f, UnitQualityRules.OrganizationDamageMultiplier(0f), 0.0001f);
            Assert.AreEqual(0.75f, UnitQualityRules.OrganizationDamageMultiplier(50f), 0.0001f);
            Assert.AreEqual(0.5f, UnitQualityRules.OrganizationDamageMultiplier(100f), 0.0001f);
            Assert.AreEqual(0.10f, UnitQualityRules.RetreatModifier(0f), 0.0001f);
            Assert.AreEqual(0f, UnitQualityRules.RetreatModifier(50f), 0.0001f);
            Assert.AreEqual(-0.10f, UnitQualityRules.RetreatModifier(100f), 0.0001f);
            Assert.AreEqual(0.8f, UnitQualityRules.PursuitEfficiencyMultiplier(0f), 0.0001f);
            Assert.AreEqual(1.0f, UnitQualityRules.PursuitEfficiencyMultiplier(50f), 0.0001f);
            Assert.AreEqual(1.2f, UnitQualityRules.PursuitEfficiencyMultiplier(100f), 0.0001f);
        }

        [Test]
        public void QualityGrade_IsSeparateFromUnitRoles()
        {
            Assert.AreEqual(8, UnitCombatRules.RoleCount, "D260 战术职能应为 8 项（移除 EliteInfantry）");
            Assert.AreEqual(8, System.Enum.GetValues(typeof(GameEnums.UnitTacticalRole)).Length);
            Assert.AreEqual(5, System.Enum.GetValues(typeof(GameEnums.UnitQualityGrade)).Length);
            Assert.Less(System.Array.IndexOf(System.Enum.GetNames(typeof(GameEnums.UnitTacticalRole)), "EliteInfantry"), 0, "精锐不应再是职能名称");
            var army = new Army { training = 50f };
            Assert.AreEqual(GameEnums.UnitQualityGrade.Regular, army.QualityGrade);
            Assert.AreEqual("常备", army.GetTrainingLevel());
            army.training = 85f;
            Assert.AreEqual(GameEnums.UnitQualityGrade.Elite, army.QualityGrade);
            Assert.AreEqual("精锐", army.GetTrainingLevel(), "精锐只是军队质量档名，不是兵种类型");
        }
    }
}
