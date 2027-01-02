using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using MyriadCreation.Core.Enums;
using MyriadCreation.Content.Definitions;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>P2.4：兵种表外提后的完整性与转换。</summary>
    public class UnitContentTests
    {
        [Serializable]
        private class Wrapper
        {
            public List<UnitContentDef> units = new List<UnitContentDef>();
        }

        [TearDown]
        public void TearDown()
        {
            UnitCatalog.ResetContent();
        }

        [Test]
        public void ShippedUnits_AreCompleteAndUnique()
        {
            string path = Path.Combine(Application.dataPath, "StreamingAssets/Base/Unit/Units.json");
            Assert.IsTrue(File.Exists(path), "找不到 Units.json: " + path);
            Wrapper wrapper = JsonUtility.FromJson<Wrapper>(File.ReadAllText(path));
            Assert.IsNotNull(wrapper);
            Assert.AreEqual(14, wrapper.units.Count);

            var ids = new HashSet<int>();
            foreach (UnitContentDef def in wrapper.units)
            {
                Assert.Greater(def.unitId, 0);
                Assert.IsTrue(ids.Add(def.unitId), "重复兵种 id: " + def.unitId);
                Assert.IsFalse(string.IsNullOrEmpty(def.unitName));
                Assert.IsTrue(Enum.IsDefined(typeof(GameEnums.UnitArmType), def.category));
                Assert.Greater(def.tier, 0);
                Assert.Greater(def.manpowerCost, 0f);
                Assert.Greater(def.recruitCost.Count, 0, "兵种应有招募物资: " + def.unitId);
                Assert.IsTrue(Enum.IsDefined(typeof(GameEnums.UnitTacticalRole), def.tacticalRole), "D260 兵种缺少合法战术职能: " + def.unitId);
                Assert.GreaterOrEqual(def.armor, 0f);
                Assert.GreaterOrEqual(def.armorPenetration, 0f);
                Assert.GreaterOrEqual(def.shock, 0f);
                Assert.LessOrEqual(def.shock, 1f);
                Assert.GreaterOrEqual(def.brace, 0f);
                Assert.LessOrEqual(def.brace, 1f);
                Assert.IsNotNull(def.terrainModifiers);
                Assert.Greater(def.terrainModifiers.Count, 0, "D258 兵种应声明至少一项地形修正: " + def.unitId);
                Assert.IsTrue(def.countersRole == -1 || (def.countersRole >= 0 && def.countersRole <= (int)GameEnums.UnitTacticalRole.Transport));
                if (def.category == (int)GameEnums.UnitArmType.Navy)
                {
                    Assert.Greater(def.cargoCapacity, 0f, "D258 海军兵种应保留载货量: " + def.unitId);
                }
            }
        }

        [Test]
        public void LoadFromContent_ConvertsCategoryCostsAndInnovations()
        {
            UnitCatalog.LoadFromContent(new List<UnitContentDef>
            {
                new UnitContentDef
                {
                    unitId = 100,
                    unitName = "外提步兵",
                    category = (int)GameEnums.UnitArmType.Cavalry,
                    tier = 2,
                    tacticalRole = (int)GameEnums.UnitTacticalRole.ShockCavalry,
                    countersRole = (int)GameEnums.UnitTacticalRole.MissileInfantry,
                    counterStrength = 0.35f,
                    armor = 6f,
                    armorPenetration = 2f,
                    shock = 0.25f,
                    brace = 0.1f,
                    meleeAttack = 11f,
                    rangedAttack = 2f,
                    defense = 9f,
                    morale = 61f,
                    speed = 3f,
                    supplyConsumption = 1.5f,
                    manpowerCost = 55f,
                    cargoCapacity = 42f,
                    recruitCost = new List<UnitCostDef>
                    {
                        new UnitCostDef { goodsId = 70, amount = 1.2f }
                    },
                    terrainModifiers = new List<UnitTerrainModifierDef>
                    {
                        new UnitTerrainModifierDef { terrain = (int)GameEnums.TerrainTacticType.Plain, multiplier = 1.15f },
                        new UnitTerrainModifierDef { terrain = (int)GameEnums.TerrainTacticType.Forest, multiplier = 0.8f }
                    },
                    requiredInnovations = new List<int> { 202 }
                }
            });

            Assert.IsTrue(UnitCatalog.IsLoaded);
            UnitDef def = UnitCatalog.All[100];
            Assert.AreEqual("外提步兵", def.unitName);
            Assert.AreEqual(GameEnums.UnitArmType.Cavalry, def.category);
            Assert.AreEqual(GameEnums.UnitTacticalRole.ShockCavalry, def.tacticalRole);
            Assert.AreEqual((int)GameEnums.UnitTacticalRole.MissileInfantry, def.countersRole);
            Assert.AreEqual(0.35f, def.counterStrength, 0.001f);
            Assert.AreEqual(6f, def.armor, 0.001f);
            Assert.AreEqual(2f, def.armorPenetration, 0.001f);
            Assert.AreEqual(0.25f, def.shock, 0.001f);
            Assert.AreEqual(0.1f, def.brace, 0.001f);
            Assert.AreEqual(42f, def.cargoCapacity, 0.001f);
            Assert.AreEqual(55f, def.manpowerCost, 0.001f);
            Assert.AreEqual(1.2f, def.recruitCost[70], 0.001f);
            CollectionAssert.Contains(def.requiredInnovations, 202);
            Assert.AreEqual(1.15f, def.terrainModifiers[GameEnums.TerrainTacticType.Plain], 0.001f);
            Assert.AreEqual(0.8f, def.terrainModifiers[GameEnums.TerrainTacticType.Forest], 0.001f);
        }

        [Test]
        public void LoadFromContent_ClampsInvalidRoleAndTerrainAndDropsZeroStrengthCounter()
        {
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

            UnitDef def = UnitCatalog.All[199];
            Assert.AreEqual(GameEnums.UnitArmType.Infantry, def.category);
            Assert.AreEqual(GameEnums.UnitTacticalRole.LineInfantry, def.tacticalRole);
            Assert.AreEqual(-1, def.countersRole);
            Assert.AreEqual(0f, def.counterStrength, 0.001f);
            Assert.AreEqual(0f, def.armor, 0.001f);
            Assert.AreEqual(0f, def.armorPenetration, 0.001f);
            Assert.AreEqual(1f, def.shock, 0.001f);
            Assert.AreEqual(1f, def.brace, 0.001f);
            Assert.AreEqual(1, def.terrainModifiers.Count);
            Assert.AreEqual(2f, def.terrainModifiers[GameEnums.TerrainTacticType.Plain], 0.001f);
        }
    }
}
