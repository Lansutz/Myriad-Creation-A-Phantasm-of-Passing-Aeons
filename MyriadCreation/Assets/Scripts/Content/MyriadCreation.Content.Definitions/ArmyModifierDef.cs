using System;
using System.Collections.Generic;
using MyriadCreation.Core.Enums;

namespace MyriadCreation.Content.Definitions
{
    /// <summary>D263：军务修正的地形覆盖条目（Unity JsonUtility 不支持字典，故用列表声明）。</summary>
    [Serializable]
    public sealed class ArmyModifierTerrainEntry
    {
        /// <summary>GameEnums.TerrainCategory 的 int 值（0..8）。</summary>
        public int terrain;

        public float powerBonus;

        public float speedBonus;

        public float supplyConsumptionDelta;
    }

    /// <summary>
    /// D263：ArmyModifiers.json 的内容表行。军务修正分两类：常设教范（permanent=true，长期）与临时军况（permanent=false，按天过期）；
    /// 作用域由 terrain（地形类别 0..8）或 context（ArmyModifierContext：0=野战，1=设防/攻城）决定，两者互斥。
    /// </summary>
    [Serializable]
    public sealed class ArmyModifierContentDef
    {
        public string modifierId = "";

        public string displayName = "";

        /// <summary>true = 常设教范（Army.doctrineIds，长期不随日流逝）；false = 临时军况（Army.conditions，带 remainingDays）。</summary>
        public bool permanent;

        /// <summary>仅对 permanent 有效：是否为专精（地形专精占唯一地形专精槽；攻坚专精占唯一攻坚专精槽）。</summary>
        public bool isSpecialization;

        /// <summary>偏好地形（GameEnums.TerrainCategory 的 int）；-1 = 非地形专属（通用教范/通用军况/设防情境）。</summary>
        public int terrain = -1;

        /// <summary>作战情境（GameEnums.ArmyModifierContext 的 int）；0 = 野战/通用，1 = 设防/攻城（与 terrain 互斥）。</summary>
        public int context;

        /// <summary>临时军况的默认持续天数；常设教范为 0。</summary>
        public int defaultDurationDays;

        /// <summary>主动采用/施加一次的国库成本；0 表示不可主动采购（只能由事件/战斗施加，如营中疫病）。</summary>
        public float treasuryCost;

        /// <summary>采用该常设教范所需的最低训练度（0–100）；0 表示无门槛。</summary>
        public float minTraining;

        /// <summary>未命中 terrainOverrides 时生效的基础加成（加算到本层合计，正=增益）。</summary>
        public float powerBonus;

        public float speedBonus;

        /// <summary>补给消耗变化（正=消耗更多，负=更省补给）。</summary>
        public float supplyConsumptionDelta;

        /// <summary>按地形覆盖基础三项（命中时替换基础值，不叠加基础值）。</summary>
        public List<ArmyModifierTerrainEntry> terrainOverrides = new List<ArmyModifierTerrainEntry>();
    }

    /// <summary>
    /// D263：解析后的军务修正定义（纯核心，不依赖 Unity）。
    /// - 地形域（Terrain &gt;= 0）：按当前地形类别解析，基础三项 + 地形覆盖；
    /// - 情境域（Context = Fortified，Terrain = -1）：只在设防/攻城情境生效，野外不生效也不给“离场惩罚”。
    /// </summary>
    public sealed class ArmyModifierDef
    {
        public string ModifierId { get; private set; }

        public string DisplayName { get; private set; }

        public bool Permanent { get; private set; }

        /// <summary>专精：长期、占用对应专精槽（地形专精或攻坚专精）。</summary>
        public bool IsSpecialization { get; private set; }

        /// <summary>偏好地形 int（-1 = 非地形专属）。</summary>
        public int Terrain { get; private set; }

        /// <summary>作战情境 int（0=Field，1=Fortified）；与 Terrain 互斥。</summary>
        public int Context { get; private set; }

        public int DefaultDurationDays { get; private set; }

        public float TreasuryCost { get; private set; }

        public float MinTraining { get; private set; }

        public float PowerBonus { get; private set; }

        public float SpeedBonus { get; private set; }

        public float SupplyConsumptionDelta { get; private set; }

        public bool IsTerrainSpecific { get { return Terrain >= 0; } }

        public bool IsFortifiedContext { get { return Context == (int)GameEnums.ArmyModifierContext.Fortified; } }

        public bool IsContextSpecific { get { return IsFortifiedContext; } }

        public bool IsTerrainSpecialization { get { return Permanent && IsSpecialization && Terrain >= 0; } }

        public bool IsFortificationSpecialization { get { return Permanent && IsSpecialization && IsFortifiedContext; } }

        public bool IsTerrainAdaptation { get { return !Permanent && Terrain >= 0; } }

        public bool IsContextAdaptation { get { return !Permanent && IsFortifiedContext; } }

        private readonly Dictionary<int, ArmyModifierTerrainEntry> _terrainOverrides;

        public ArmyModifierDef(string modifierId, string displayName, bool permanent, bool isSpecialization, int terrain, int context, int defaultDurationDays,
            float treasuryCost, float minTraining, float powerBonus, float speedBonus, float supplyConsumptionDelta,
            IEnumerable<ArmyModifierTerrainEntry> terrainOverrides)
        {
            ModifierId = modifierId ?? "";
            DisplayName = displayName ?? "";
            Permanent = permanent;
            Terrain = terrain;
            Context = context;
            IsSpecialization = permanent && isSpecialization && (terrain >= 0 || IsFortifiedContext);
            DefaultDurationDays = permanent ? 0 : Math.Max(0, defaultDurationDays);
            TreasuryCost = Math.Max(0f, treasuryCost);
            MinTraining = Math.Max(0f, minTraining);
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

        /// <summary>按当前地形类别与作战情境解析实际生效的三项加成。</summary>
        public void Resolve(GameEnums.TerrainCategory terrain, GameEnums.ArmyModifierContext context,
            out float powerBonus, out float speedBonus, out float supplyConsumptionDelta)
        {
            if (IsContextSpecific)
            {
                if (context == (GameEnums.ArmyModifierContext)Context)
                {
                    powerBonus = PowerBonus;
                    speedBonus = SpeedBonus;
                    supplyConsumptionDelta = SupplyConsumptionDelta;
                }
                else
                {
                    powerBonus = 0f;
                    speedBonus = 0f;
                    supplyConsumptionDelta = 0f;
                }
                return;
            }
            ResolveTerrain(terrain, out powerBonus, out speedBonus, out supplyConsumptionDelta);
        }

        /// <summary>仅按野战情境解析（兼容旧调用；情境类修正不生效）。</summary>
        public void Resolve(GameEnums.TerrainCategory terrain, out float powerBonus, out float speedBonus, out float supplyConsumptionDelta)
        {
            Resolve(terrain, GameEnums.ArmyModifierContext.Field, out powerBonus, out speedBonus, out supplyConsumptionDelta);
        }

        private void ResolveTerrain(GameEnums.TerrainCategory terrain, out float powerBonus, out float speedBonus, out float supplyConsumptionDelta)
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
    /// D263：军务修正内容目录。内置默认表（与 Base/Unit/ArmyModifiers.json 一致）作为兜底，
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
                _defs[row.modifierId] = new ArmyModifierDef(row.modifierId, row.displayName, row.permanent, row.isSpecialization, row.terrain, row.context,
                    row.defaultDurationDays, row.treasuryCost, row.minTraining, row.powerBonus, row.speedBonus, row.supplyConsumptionDelta,
                    row.terrainOverrides);
            }
        }

        private static void Add(Dictionary<string, ArmyModifierDef> defs, string id, string name, bool permanent, bool specialization,
            int terrain, int days, float cost, float minTraining, float power, float speed, float supply,
            params ArmyModifierTerrainEntry[] terrainOverrides)
        {
            Add(defs, id, name, permanent, specialization, terrain, 0, days, cost, minTraining, power, speed, supply, terrainOverrides);
        }

        private static void Add(Dictionary<string, ArmyModifierDef> defs, string id, string name, bool permanent, bool specialization,
            int terrain, int context, int days, float cost, float minTraining, float power, float speed, float supply,
            params ArmyModifierTerrainEntry[] terrainOverrides)
        {
            defs[id] = new ArmyModifierDef(id, name, permanent, specialization, terrain, context, days, cost, minTraining,
                power, speed, supply, terrainOverrides);
        }

        private static ArmyModifierTerrainEntry Terrain(GameEnums.TerrainCategory terrain, float power, float speed, float supply)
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
            // —— 地形专精（长期教范，isSpecialization=true，terrain=偏好地形，context=Field）——
            Add(defs, "plain_specialist", "平原战专精", true, true, 0, 0, 120.0f, 40.0f, -0.08f, -0.05f, 0.05f, Terrain(GameEnums.TerrainCategory.Plain, 0.2f, 0.15f, -0.1f));
            Add(defs, "forest_specialist", "森林战专精", true, true, 1, 0, 120.0f, 40.0f, -0.1f, -0.05f, 0.05f, Terrain(GameEnums.TerrainCategory.Forest, 0.2f, 0.1f, -0.15f));
            Add(defs, "mountain_specialist", "山地战专精", true, true, 2, 0, 120.0f, 40.0f, -0.1f, -0.05f, 0.05f, Terrain(GameEnums.TerrainCategory.Mountain, 0.25f, 0.15f, -0.2f));
            Add(defs, "river_specialist", "渡河战专精", true, true, 3, 0, 120.0f, 40.0f, -0.1f, -0.05f, 0.05f, Terrain(GameEnums.TerrainCategory.River, 0.25f, 0.15f, -0.15f));
            Add(defs, "wetland_specialist", "沼泽战专精", true, true, 4, 0, 120.0f, 40.0f, -0.1f, -0.05f, 0.05f, Terrain(GameEnums.TerrainCategory.Wetland, 0.2f, 0.1f, -0.1f));
            Add(defs, "desert_specialist", "沙漠战专精", true, true, 5, 0, 120.0f, 40.0f, -0.1f, -0.05f, 0.05f, Terrain(GameEnums.TerrainCategory.Desert, 0.25f, 0.15f, -0.2f));
            Add(defs, "hill_specialist", "丘陵战专精", true, true, 6, 0, 120.0f, 40.0f, -0.08f, -0.08f, 0.05f, Terrain(GameEnums.TerrainCategory.Hill, 0.22f, 0.12f, -0.12f));
            Add(defs, "cold_specialist", "寒地战专精", true, true, 7, 0, 120.0f, 40.0f, -0.08f, -0.08f, 0.05f, Terrain(GameEnums.TerrainCategory.Cold, 0.2f, 0.1f, -0.12f));
            Add(defs, "coast_specialist", "海岸战专精", true, true, 8, 0, 120.0f, 40.0f, -0.08f, -0.05f, 0.05f, Terrain(GameEnums.TerrainCategory.Coast, 0.2f, 0.1f, -0.1f));
            // —— 通用教范（长期，非地形专属；4 选 2 与地形专精构成 3 个教范槽的取舍）——
            Add(defs, "combined_arms_doctrine", "协同战法", true, false, -1, 0, 80.0f, 30.0f, 0.05f, 0.0f, 0.0f);
            Add(defs, "logistics_doctrine", "辎重教范", true, false, -1, 0, 80.0f, 30.0f, 0.0f, -0.05f, -0.12f);
            Add(defs, "foraging_doctrine", "就粮教范", true, false, -1, 0, 80.0f, 30.0f, -0.04f, 0.0f, -0.1f);
            Add(defs, "rapid_march_doctrine", "疾行教范", true, false, -1, 0, 80.0f, 30.0f, -0.03f, 0.1f, 0.08f);
            // —— 设防/攻城情境专精（长期教范，terrain=-1，context=Fortified；只在设防情境生效，不占地形专精槽）——
            Add(defs, "siege_specialist", "攻坚专精", true, true, -1, (int)GameEnums.ArmyModifierContext.Fortified, 0, 120.0f, 40.0f, 0.3f, 0.0f, -0.1f);
            // —— 地形适应（临时军况，terrain=偏好地形；只占 1 个地形适应槽，其他地形无效果也无额外惩罚）——
            Add(defs, "plain_adaptation", "平原适应", false, false, 0, 14, 30.0f, 0.0f, 0.0f, 0.0f, 0.0f, Terrain(GameEnums.TerrainCategory.Plain, 0.1f, 0.1f, -0.05f));
            Add(defs, "forest_adaptation", "森林适应", false, false, 1, 14, 30.0f, 0.0f, 0.0f, 0.0f, 0.0f, Terrain(GameEnums.TerrainCategory.Forest, 0.1f, 0.06f, -0.06f));
            Add(defs, "mountain_adaptation", "山地适应", false, false, 2, 14, 30.0f, 0.0f, 0.0f, 0.0f, 0.0f, Terrain(GameEnums.TerrainCategory.Mountain, 0.1f, 0.08f, -0.1f));
            Add(defs, "river_adaptation", "渡河适应", false, false, 3, 14, 30.0f, 0.0f, 0.0f, 0.0f, 0.0f, Terrain(GameEnums.TerrainCategory.River, 0.1f, 0.08f, -0.06f));
            Add(defs, "wetland_adaptation", "沼泽适应", false, false, 4, 14, 30.0f, 0.0f, 0.0f, 0.0f, 0.0f, Terrain(GameEnums.TerrainCategory.Wetland, 0.1f, 0.06f, -0.05f));
            Add(defs, "desert_adaptation", "沙漠适应", false, false, 5, 14, 30.0f, 0.0f, 0.0f, 0.0f, 0.0f, Terrain(GameEnums.TerrainCategory.Desert, 0.1f, 0.08f, -0.1f));
            Add(defs, "hill_adaptation", "丘陵适应", false, false, 6, 14, 30.0f, 0.0f, 0.0f, 0.0f, 0.0f, Terrain(GameEnums.TerrainCategory.Hill, 0.08f, 0.08f, -0.06f));
            Add(defs, "cold_adaptation", "寒地适应", false, false, 7, 14, 30.0f, 0.0f, 0.0f, 0.0f, 0.0f, Terrain(GameEnums.TerrainCategory.Cold, 0.08f, 0.06f, -0.08f));
            Add(defs, "coast_adaptation", "海岸适应", false, false, 8, 14, 30.0f, 0.0f, 0.0f, 0.0f, 0.0f, Terrain(GameEnums.TerrainCategory.Coast, 0.08f, 0.08f, -0.06f));
            // —— 通用军况（临时，非地形专属；camp_fever 成本 0，只能由事件/战斗施加）——
            Add(defs, "forced_march", "强行军", false, false, -1, 20, 15.0f, 0.0f, -0.1f, 0.2f, 0.25f);
            Add(defs, "victory_fervor", "士气高涨", false, false, -1, 15, 20.0f, 0.0f, 0.1f, 0.0f, 0.0f);
            Add(defs, "camp_fever", "营中疫病", false, false, -1, 30, 0.0f, 0.0f, -0.15f, -0.1f, 0.05f);
            // —— 攻坚准备（临时军况，terrain=-1，context=Fortified；只在设防情境生效）——
            Add(defs, "siege_adaptation", "攻坚准备", false, false, -1, (int)GameEnums.ArmyModifierContext.Fortified, 14, 30.0f, 0.0f, 0.1f, 0.0f, -0.08f);
            return defs;
        }
    }
}
