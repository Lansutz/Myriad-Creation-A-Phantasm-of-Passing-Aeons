using System;
using System.Collections.Generic;
using MyriadCreation.Core.Enums;

namespace MyriadCreation.Content.Definitions
{
    /// <summary>D261：军队特质/修正的地形覆盖条目（Unity JsonUtility 不支持字典，故用列表声明）。</summary>
    [Serializable]
    public sealed class ArmyModifierTerrainEntry
    {
        /// <summary>GameEnums.TerrainTacticType 的 int 值。</summary>
        public int terrain;

        public float powerBonus;

        public float speedBonus;

        public float supplyConsumptionDelta;
    }

    /// <summary>D261：ArmyModifiers.json 的内容表行。</summary>
    [Serializable]
    public sealed class ArmyModifierContentDef
    {
        public string modifierId = "";

        public string displayName = "";

        /// <summary>true = 长期/永久特质（Army.traitIds）；false = 短期修正（Army.temporaryModifiers，按天过期）。</summary>
        public bool permanent;

        /// <summary>仅对 permanent 有效：是否为“专门兵种/特化”类特质（占专门兵种槽，默认 1 个）。</summary>
        public bool isSpecialization;

        /// <summary>短期修正的默认持续天数；长期特质为 0。</summary>
        public int defaultDurationDays;

        /// <summary>未命中 terrainOverrides 时生效的基础加成（加算到本层合计，正=增益）。</summary>
        public float powerBonus;

        public float speedBonus;

        /// <summary>补给消耗变化（正=消耗更多，负=更省补给）。</summary>
        public float supplyConsumptionDelta;

        /// <summary>按地形覆盖基础三项（命中时替换基础值，不叠加基础值）。</summary>
        public List<ArmyModifierTerrainEntry> terrainOverrides = new List<ArmyModifierTerrainEntry>();
    }

    /// <summary>
    /// D261：解析后的军队特质/修正定义（纯核心，不依赖 Unity）。
    /// 长期特质与短期修正共用同一效果模式：基础三项 + 可选地形覆盖。
    /// </summary>
    public sealed class ArmyModifierDef
    {
        public string ModifierId { get; private set; }

        public string DisplayName { get; private set; }

        public bool Permanent { get; private set; }

        public bool IsSpecialization { get; private set; }

        public int DefaultDurationDays { get; private set; }

        public float PowerBonus { get; private set; }

        public float SpeedBonus { get; private set; }

        public float SupplyConsumptionDelta { get; private set; }

        private readonly Dictionary<int, ArmyModifierTerrainEntry> _terrainOverrides;

        public ArmyModifierDef(string modifierId, string displayName, bool permanent, bool isSpecialization, int defaultDurationDays,
            float powerBonus, float speedBonus, float supplyConsumptionDelta, IEnumerable<ArmyModifierTerrainEntry> terrainOverrides)
        {
            ModifierId = modifierId ?? "";
            DisplayName = displayName ?? "";
            Permanent = permanent;
            IsSpecialization = permanent && isSpecialization;
            DefaultDurationDays = permanent ? 0 : Math.Max(0, defaultDurationDays);
            PowerBonus = powerBonus;
            SpeedBonus = speedBonus;
            SupplyConsumptionDelta = supplyConsumptionDelta;
            _terrainOverrides = new Dictionary<int, ArmyModifierTerrainEntry>();
            if (terrainOverrides != null)
            {
                foreach (ArmyModifierTerrainEntry entry in terrainOverrides)
                {
                    if (entry != null)
                    {
                        _terrainOverrides[entry.terrain] = entry;
                    }
                }
            }
        }

        /// <summary>解析当前地形实际生效的三项加成：有地形覆盖用覆盖值，否则用基础值。</summary>
        public void Resolve(GameEnums.TerrainTacticType terrain, out float powerBonus, out float speedBonus, out float supplyConsumptionDelta)
        {
            int key = (int)terrain;
            if (_terrainOverrides.TryGetValue(key, out ArmyModifierTerrainEntry entry))
            {
                powerBonus = entry.powerBonus;
                speedBonus = entry.speedBonus;
                supplyConsumptionDelta = entry.supplyConsumptionDelta;
                return;
            }
            powerBonus = PowerBonus;
            speedBonus = SpeedBonus;
            supplyConsumptionDelta = SupplyConsumptionDelta;
        }
    }

    /// <summary>
    /// D261：军队特质/修正内容目录。内置默认表（与 Base/Unit/ArmyModifiers.json 一致）作为兜底，
    /// ContentDefinitionIndex 读取 Base/Mods 的 JSON 后覆盖/扩展同名条目。
    /// </summary>
    public static class ArmyModifierCatalog
    {
        private static Dictionary<string, ArmyModifierDef> _defs = BuildDefaults();

        public static IReadOnlyDictionary<string, ArmyModifierDef> All
        {
            get { return _defs; }
        }

        public static bool TryGet(string modifierId, out ArmyModifierDef def)
        {
            if (string.IsNullOrEmpty(modifierId))
            {
                def = null;
                return false;
            }
            return _defs.TryGetValue(modifierId, out def);
        }

        /// <summary>恢复内置默认表（ContentDefinitionIndex.Reset 调用）。</summary>
        public static void ResetContent()
        {
            _defs = BuildDefaults();
        }

        /// <summary>用 JSON 内容覆盖/追加条目（Base 打底、Mods 按 id 覆盖）。</summary>
        public static void LoadFromContent(IEnumerable<ArmyModifierContentDef> defs)
        {
            if (defs == null)
            {
                return;
            }
            _defs ??= BuildDefaults();
            foreach (ArmyModifierContentDef row in defs)
            {
                if (row == null || string.IsNullOrEmpty(row.modifierId))
                {
                    continue;
                }
                _defs[row.modifierId] = new ArmyModifierDef(row.modifierId, row.displayName, row.permanent, row.isSpecialization,
                    row.defaultDurationDays, row.powerBonus, row.speedBonus, row.supplyConsumptionDelta, row.terrainOverrides);
            }
        }

        private static ArmyModifierDef Make(string id, string name, bool permanent, bool specialization, int days,
            float power, float speed, float supply, params ArmyModifierTerrainEntry[] terrain)
        {
            return new ArmyModifierDef(id, name, permanent, specialization, days, power, speed, supply, terrain);
        }

        private static ArmyModifierTerrainEntry Terrain(GameEnums.TerrainTacticType terrain, float power, float speed, float supply)
        {
            return new ArmyModifierTerrainEntry
            {
                terrain = (int)terrain,
                powerBonus = power,
                speedBonus = speed,
                supplyConsumptionDelta = supply
            };
        }

        private static Dictionary<string, ArmyModifierDef> BuildDefaults()
        {
            var defs = new Dictionary<string, ArmyModifierDef>(StringComparer.Ordinal);
            // 长期/永久：专门兵种（山地战专精）——在文化传统的小幅全域加成之外，提供集中的地形特化与代价。
            ArmyModifierDef mountain = Make("mountain_specialist", "山地战专精", true, true, 0,
                -0.10f, -0.05f, 0.05f,
                Terrain(GameEnums.TerrainTacticType.Mountain, 0.25f, 0.15f, -0.20f));
            defs[mountain.ModifierId] = mountain;
            // 长期/永久：普通教范（非专门兵种），展示永久特质槽的通用用法。
            ArmyModifierDef doctrine = Make("combined_arms_doctrine", "协同战法", true, false, 0,
                0.05f, 0f, 0f);
            defs[doctrine.ModifierId] = doctrine;
            // 短期：强行军——高机动、高补给消耗、战力下降，到期自动消失。
            ArmyModifierDef march = Make("forced_march", "强行军", false, false, 20,
                -0.10f, 0.20f, 0.25f);
            defs[march.ModifierId] = march;
            // 短期：士气高涨——纯正面小增益，到期自动消失。
            ArmyModifierDef fervor = Make("victory_fervor", "士气高涨", false, false, 15,
                0.10f, 0f, 0f);
            defs[fervor.ModifierId] = fervor;
            // 短期：营中疫病——负面状态，可被事件/医疗清除或等待到期。
            ArmyModifierDef fever = Make("camp_fever", "营中疫病", false, false, 30,
                -0.15f, -0.10f, 0.05f);
            defs[fever.ModifierId] = fever;
            return defs;
        }
    }
}
