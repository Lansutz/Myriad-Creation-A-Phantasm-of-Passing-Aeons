using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.Units;

namespace ArmyDoctrineCheck
{
    internal static class Program
    {
        private static int _assertions;
        private static string _root;

        private static void Check(bool condition, string message)
        {
            _assertions++;
            if (!condition)
            {
                Console.Error.WriteLine("FAIL: " + message);
                Environment.Exit(1);
            }
        }

        private static void Near(float expected, float actual, float tolerance, string message)
        {
            Check(Math.Abs(expected - actual) <= tolerance, message + " (expected " + expected + ", got " + actual + ")");
        }

        private static string ReadSource(string relativePath)
        {
            string path = Path.Combine(_root, relativePath);
            Check(File.Exists(path), "缺少源码: " + relativePath);
            return File.ReadAllText(path);
        }

        private static ArmyModifierState Active(string id, int days)
        {
            return new ArmyModifierState { modifierId = id, remainingDays = days };
        }

        private sealed class JsonTerrain
        {
            public int terrain { get; set; }
            public float powerBonus { get; set; }
            public float speedBonus { get; set; }
            public float supplyConsumptionDelta { get; set; }
        }

        private sealed class JsonDef
        {
            public string modifierId { get; set; }
            public string displayName { get; set; }
            public bool permanent { get; set; }
            public bool isSpecialization { get; set; }
            public int terrain { get; set; }
            public int context { get; set; }
            public int defaultDurationDays { get; set; }
            public float treasuryCost { get; set; }
            public float minTraining { get; set; }
            public float powerBonus { get; set; }
            public float speedBonus { get; set; }
            public float supplyConsumptionDelta { get; set; }
            public List<JsonTerrain> terrainOverrides { get; set; }
        }

        private sealed class JsonWrapper
        {
            public List<JsonDef> modifiers { get; set; }
        }

        private static JsonWrapper LoadJsonRows()
        {
            string path = Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Unit/ArmyModifiers.json");
            Check(File.Exists(path), "缺少 ArmyModifiers.json");
            var wrapper = JsonSerializer.Deserialize<JsonWrapper>(File.ReadAllText(path));
            Check(wrapper != null && wrapper.modifiers != null, "ArmyModifiers.json 解析失败");
            return wrapper;
        }

        private static void ValidateJsonAndCatalog()
        {
            JsonWrapper wrapper = LoadJsonRows();
            Check(wrapper.modifiers.Count == 27, "ArmyModifiers.json 应有 27 条，实际 " + wrapper.modifiers.Count);
            ArmyModifierCatalog.ResetContent();
            Check(ArmyModifierCatalog.All.Count == 27, "目录默认应有 27 条，实际 " + ArmyModifierCatalog.All.Count);
            var seen = new HashSet<string>();
            int specimens = 0, adaptations = 0, generals = 0, conditions = 0, fortSpecs = 0, contextAdaptations = 0;
            foreach (JsonDef row in wrapper.modifiers)
            {
                Check(!string.IsNullOrEmpty(row.modifierId) && seen.Add(row.modifierId), "modifierId 为空或重复: " + row.modifierId);
                Check(!string.IsNullOrEmpty(row.displayName), "displayName 为空: " + row.modifierId);
                Check(ArmyModifierCatalog.TryGet(row.modifierId, out ArmyModifierDef def), "目录缺少: " + row.modifierId);
                Check(def.Permanent == row.permanent && def.IsSpecialization == row.isSpecialization && def.Terrain == row.terrain && def.Context == row.context && def.DefaultDurationDays == row.defaultDurationDays, "基础字段不一致: " + row.modifierId);
                Near(row.treasuryCost, def.TreasuryCost, 0.0001f, "成本不一致: " + row.modifierId);
                Near(row.minTraining, def.MinTraining, 0.0001f, "训练门槛不一致: " + row.modifierId);
                Near(row.powerBonus, def.PowerBonus, 0.0001f, "基础战力不一致: " + row.modifierId);
                Near(row.speedBonus, def.SpeedBonus, 0.0001f, "基础速度不一致: " + row.modifierId);
                Near(row.supplyConsumptionDelta, def.SupplyConsumptionDelta, 0.0001f, "基础补给不一致: " + row.modifierId);
                Check(row.terrain >= -1 && row.terrain <= 8, "偏好地形越界: " + row.modifierId);
                Check(row.context != 1 || row.terrain < 0, "地形与设防情境互斥: " + row.modifierId);
                Check(row.context == 0 || row.context == 1, "情境越界: " + row.modifierId);
                Check(row.terrainOverrides != null, "terrainOverrides 不可为 null: " + row.modifierId);
                if (row.permanent)
                {
                    Check(row.defaultDurationDays == 0, "长期教范持续应为 0: " + row.modifierId);
                    if (row.isSpecialization)
                    {
                        if (row.terrain >= 0)
                        {
                            specimens++;
                            Check(row.context == 0 && row.terrainOverrides.Count == 1 && row.terrainOverrides[0].terrain == row.terrain, "地形专精应有且仅有偏好地形覆盖: " + row.modifierId);
                            Near(120f, row.treasuryCost, 0.001f, "地形专精成本应为 120: " + row.modifierId);
                            Near(40f, row.minTraining, 0.001f, "地形专精训练门槛应为 40: " + row.modifierId);
                            Check(row.terrainOverrides[0].powerBonus > 0f && row.terrainOverrides[0].supplyConsumptionDelta < 0f, "地形专精覆盖应为正面战力/省补给: " + row.modifierId);
                            Check(row.powerBonus < 0f, "地形专精基础应有出地形代价: " + row.modifierId);
                        }
                        else
                        {
                            fortSpecs++;
                            Check(row.context == 1 && row.terrainOverrides.Count == 0, "攻坚专精应是 Fortified 情境且无地形覆盖: " + row.modifierId);
                            Near(120f, row.treasuryCost, 0.001f, "攻坚专精成本应为 120: " + row.modifierId);
                            Near(40f, row.minTraining, 0.001f, "攻坚专精训练门槛应为 40: " + row.modifierId);
                            Check(row.powerBonus > 0f, "攻坚专精基础战力应为正（只在设防情境生效）: " + row.modifierId);
                        }
                    }
                    else
                    {
                        generals++;
                        Check(row.terrain == -1 && row.context == 0 && row.terrainOverrides.Count == 0, "通用教范不应绑定地形/情境: " + row.modifierId);
                        Near(80f, row.treasuryCost, 0.001f, "通用教范成本应为 80: " + row.modifierId);
                        Near(30f, row.minTraining, 0.001f, "通用教范训练门槛应为 30: " + row.modifierId);
                    }
                }
                else if (row.terrain >= 0)
                {
                    adaptations++;
                    Check(!row.isSpecialization && row.context == 0 && row.terrainOverrides.Count == 1 && row.terrainOverrides[0].terrain == row.terrain, "地形适应应有且仅有偏好地形覆盖: " + row.modifierId);
                    Check(row.defaultDurationDays == 14, "地形适应默认应为 14 天: " + row.modifierId);
                    Near(30f, row.treasuryCost, 0.001f, "地形适应成本应为 30: " + row.modifierId);
                    Check(row.powerBonus == 0f && row.speedBonus == 0f && row.supplyConsumptionDelta == 0f, "地形适应基础三项应为 0（离地形无效果/无惩罚）: " + row.modifierId);
                    Check(row.terrainOverrides[0].powerBonus > 0f && row.terrainOverrides[0].supplyConsumptionDelta <= 0f, "地形适应覆盖应为正面战力/不增补给: " + row.modifierId);
                }
                else if (row.context == 1)
                {
                    contextAdaptations++;
                    Check(!row.isSpecialization && row.terrainOverrides.Count == 0 && row.defaultDurationDays == 14 && row.treasuryCost == 30f, "攻坚准备应是 14 天/30 金的 Fortified 情境军况: " + row.modifierId);
                    Check(row.powerBonus > 0f, "攻坚准备基础战力应为正（只在设防情境生效）: " + row.modifierId);
                }
                else
                {
                    conditions++;
                    Check(!row.isSpecialization, "短期军况不能是地形专精: " + row.modifierId);
                    Check(row.defaultDurationDays > 0, "短期军况必须有默认天数: " + row.modifierId);
                }
                foreach (JsonTerrain t in row.terrainOverrides)
                {
                    Check(Enum.IsDefined(typeof(GameEnums.TerrainCategory), t.terrain), "非法地形 id: " + t.terrain);
                    Check(t.powerBonus >= -0.5f && t.powerBonus <= 0.5f && t.speedBonus >= -0.5f && t.speedBonus <= 0.5f && t.supplyConsumptionDelta >= -0.5f && t.supplyConsumptionDelta <= 0.5f, "地形覆盖数值超界: " + row.modifierId);
                }
                Check(row.powerBonus >= -0.35f && row.powerBonus <= 0.35f && row.speedBonus >= -0.35f && row.speedBonus <= 0.35f && row.supplyConsumptionDelta >= -0.35f && row.supplyConsumptionDelta <= 0.35f, "基础数值超界: " + row.modifierId);
            }
            Check(specimens == 9 && adaptations == 9 && generals == 4 && conditions == 3 && fortSpecs == 1 && contextAdaptations == 1, "分类计数不符: " + specimens + "/" + adaptations + "/" + generals + "/" + conditions + "/" + fortSpecs + "/" + contextAdaptations);
            Check(seen.Contains("mountain_specialist") && seen.Contains("combined_arms_doctrine") && seen.Contains("forced_march") && seen.Contains("victory_fervor") && seen.Contains("camp_fever") && seen.Contains("siege_specialist") && seen.Contains("siege_adaptation") && seen.Contains("hill_specialist") && seen.Contains("cold_adaptation") && seen.Contains("coast_specialist"), "缺少示例");
            Check(!seen.Contains("fortress_specialist") && !seen.Contains("fortress_adaptation") && !seen.Contains("amphibious_specialist") && !seen.Contains("amphibious_adaptation"), "旧要塞/两栖地形 id 应已删除");
            // 8 个地形两两配对
            foreach (GameEnums.TerrainCategory terrain in Enum.GetValues(typeof(GameEnums.TerrainCategory)))
            {
                string spec = ArmyModifierRules.GetTerrainSpecializationId(terrain);
                string adapt = ArmyModifierRules.GetTerrainAdaptationId(terrain);
                string key = terrain.ToString().ToLowerInvariant();
                Check(spec == key + "_specialist", "地形专精 id 规律: " + terrain + " -> " + spec);
                Check(adapt == key + "_adaptation", "地形适应 id 规律: " + terrain + " -> " + adapt);
                Check(spec != adapt && seen.Contains(spec) && seen.Contains(adapt), "地形对缺失: " + terrain);
            }
            Check(ArmyModifierCatalog.All["mountain_specialist"].IsTerrainSpecialization, "mountain_specialist 应为地形专精");
            Check(ArmyModifierCatalog.All["mountain_adaptation"].IsTerrainAdaptation, "mountain_adaptation 应为地形适应");
            Check(!ArmyModifierCatalog.All["combined_arms_doctrine"].IsSpecialization, "combined_arms_doctrine 应是通用教范");
        }

        private static void ValidateDoctrineRules()
        {
            var docs = new List<string>();
            Check(ArmyModifierRules.AddDoctrine(docs, "mountain_specialist", out string reason) && reason == "", "可加入山地专精");
            Check(!ArmyModifierRules.AddDoctrine(docs, "mountain_specialist", out reason) && reason == "已拥有该教范", "重复加入应被拒绝");
            Check(!ArmyModifierRules.AddDoctrine(docs, "forced_march", out reason) && reason == "不是常设教范", "临时军况不可当教范");
            Check(!ArmyModifierRules.AddDoctrine(docs, "not_exists", out reason), "未知 id 应被拒绝");
            Check(ArmyModifierRules.AddDoctrine(docs, "combined_arms_doctrine", out reason), "可加入协同战法");
            Check(ArmyModifierRules.AddDoctrine(docs, "logistics_doctrine", out reason), "可加入辎重教范");
            Check(!ArmyModifierRules.AddDoctrine(docs, "rapid_march_doctrine", out reason) && reason == "教范槽已满", "第 4 个教范应被拒绝");
            Check(ArmyModifierRules.RemoveDoctrine(docs, "logistics_doctrine"), "可移除教范");
            Check(!ArmyModifierRules.RemoveDoctrine(docs, "logistics_doctrine"), "重复移除返回 false");
            Check(!ArmyModifierRules.AddDoctrine(docs, "plain_specialist", out reason) && reason == "地形专精槽已满", "第二个地形专精应被拒绝");
            Check(ArmyModifierRules.AddDoctrine(docs, "rapid_march_doctrine", out reason), "移除普通教范后可补入");
            Check(!ArmyModifierRules.AddDoctrine(docs, "siege_specialist", out reason) && reason == "教范槽已满", "攻坚专精也占 3 个教范槽之一");
            var siegeDocs = new List<string>();
            Check(ArmyModifierRules.AddDoctrine(siegeDocs, "hill_specialist", out reason), "可加入丘陵专精");
            Check(ArmyModifierRules.AddDoctrine(siegeDocs, "siege_specialist", out reason), "攻坚专精与地形专精分槽，可同时加入");
            Check(ArmyModifierRules.AddDoctrine(siegeDocs, "combined_arms_doctrine", out reason), "第 3 槽可加入通用教范");
            Check(!ArmyModifierRules.AddDoctrine(siegeDocs, "logistics_doctrine", out reason) && reason == "教范槽已满", "第 4 个教范应被拒绝");
            ArmyModifierCatalog.LoadFromContent(new List<ArmyModifierContentDef>
            {
                new ArmyModifierContentDef { modifierId = "siege_alt", displayName = "攻坚专精·测试", permanent = true, isSpecialization = true, terrain = -1, context = 1, powerBonus = 0.2f }
            });
            Check(!ArmyModifierRules.CanAddDoctrine(new List<string> { "siege_specialist" }, "siege_alt", out reason) && reason == "攻坚专精槽已满", "第二个攻坚专精应被拒绝");
            ArmyModifierCatalog.ResetContent();

            Check(!ArmyModifierRules.CanAcquireDoctrine(new List<string>(), 39.9f, "mountain_specialist", out reason) && reason == "军队训练不足（需 40）", "训练 39.9 不足以采用地形专精");
            Check(ArmyModifierRules.CanAcquireDoctrine(new List<string>(), 40f, "mountain_specialist", out reason), "训练 40 可达到地形专精门槛");
            Check(!ArmyModifierRules.CanAcquireDoctrine(new List<string>(), 29.9f, "combined_arms_doctrine", out reason) && reason == "军队训练不足（需 30）", "训练 29.9 不足以采用通用教范");
            Check(ArmyModifierRules.CanAcquireDoctrine(new List<string>(), 30f, "combined_arms_doctrine", out reason), "训练 30 可达到通用教范门槛");
        }

        private static void ValidateConditionRules()
        {
            var active = new List<ArmyModifierState>();
            Check(ArmyModifierRules.ApplyCondition(active, "mountain_adaptation", 0, out string reason) && active.Count == 1 && active[0].remainingDays == 14, "默认 14 天");
            Check(!ArmyModifierRules.ApplyCondition(active, "desert_adaptation", 0, out reason) && reason == "地形适应槽已满", "只能有 1 个地形适应");
            Check(ArmyModifierRules.ApplyCondition(active, "mountain_adaptation", 5, out reason) && active[0].remainingDays == 14, "刷新较短不缩短");
            Check(ArmyModifierRules.ApplyCondition(active, "mountain_adaptation", 30, out reason) && active[0].remainingDays == 30, "刷新可延长");
            Check(!ArmyModifierRules.ApplyCondition(active, "mountain_specialist", 0, out reason) && reason == "不是临时军况", "常设教范不可当军况");
            Check(!ArmyModifierRules.ApplyCondition(active, "not_exists", 0, out reason), "未知军况应拒绝");
            Check(ArmyModifierRules.ApplyCondition(active, "forced_march", 0, out reason) && active[1].remainingDays == 20, "强行军默认 20 天");
            Check(ArmyModifierRules.ApplyCondition(active, "victory_fervor", 0, out reason) && active[2].remainingDays == 15, "士气高涨默认 15 天");
            Check(ArmyModifierRules.ApplyCondition(active, "camp_fever", 0, out reason) && active[3].remainingDays == 30, "营中疫病默认 30 天");
            var contextMix = new List<ArmyModifierState>();
            Check(ArmyModifierRules.ApplyCondition(contextMix, "mountain_adaptation", 0, out reason), "可加地形适应");
            Check(ArmyModifierRules.ApplyCondition(contextMix, "siege_adaptation", 0, out reason), "攻坚准备不占地形适应槽，可并存");
            Check(contextMix.Count == 2, "地形适应+攻坚准备应共存");
            // 填充非地形军况到 8 槽（当前 4 个，需要 4 个新 id）
            var extras = new List<ArmyModifierContentDef>
            {
                new ArmyModifierContentDef { modifierId = "test_c1", displayName = "测试军况1", permanent = false, defaultDurationDays = 5 },
                new ArmyModifierContentDef { modifierId = "test_c2", displayName = "测试军况2", permanent = false, defaultDurationDays = 5 },
                new ArmyModifierContentDef { modifierId = "test_c3", displayName = "测试军况3", permanent = false, defaultDurationDays = 5 },
                new ArmyModifierContentDef { modifierId = "test_c4", displayName = "测试军况4", permanent = false, defaultDurationDays = 5 },
                new ArmyModifierContentDef { modifierId = "test_c5", displayName = "测试军况5", permanent = false, defaultDurationDays = 5, powerBonus = 0.30f, speedBonus = 0.30f, supplyConsumptionDelta = 0.30f },
                new ArmyModifierContentDef { modifierId = "test_c6", displayName = "测试军况6", permanent = false, defaultDurationDays = 5, powerBonus = -0.40f, speedBonus = -0.40f, supplyConsumptionDelta = -0.40f }
            };
            ArmyModifierCatalog.LoadFromContent(extras);
            foreach (string id in new[] { "test_c1", "test_c2", "test_c3", "test_c4" })
            {
                Check(ArmyModifierRules.ApplyCondition(active, id, 0, out reason), "可加入军况: " + id + " / " + reason);
            }
            Check(active.Count == 8, "军况槽应到 8，实际 " + active.Count);
            Check(!ArmyModifierRules.ApplyCondition(active, "test_c5", 0, out reason) && reason == "军况槽已满", "第 9 个新军况应拒绝");
            Check(ArmyModifierRules.CanAddCondition(active, "forced_march", out reason) && reason == "", "满槽时刷新已有项应允许");
            Check(ArmyModifierRules.ApplyCondition(active, "forced_march", 40, out reason) && active[1].remainingDays == 40 && active.Count == 8, "满槽刷新可延长");
            // 日结倒计时
            var ticking = new List<ArmyModifierState> { Active("victory_fervor", 2), Active("forced_march", 1), Active("mountain_adaptation", 14) };
            Check(ArmyModifierRules.TickConditions(ticking) == 1 && ticking.Count == 2, "第 1 日应到期 1 个");
            Check(ticking[0].modifierId == "victory_fervor" && ticking[0].remainingDays == 1 && ticking[1].remainingDays == 13, "第 1 日后剩余正确");
            Check(ArmyModifierRules.TickConditions(ticking) == 1 && ticking.Count == 1 && ticking[0].modifierId == "mountain_adaptation" && ticking[0].remainingDays == 12, "第 2 日到期后仅剩余地形适应");
            Check(ArmyModifierRules.TickConditions(null) == 0, "null 安全");
            Check(ArmyModifierRules.TickConditions(new List<ArmyModifierState>()) == 0, "空列表安全");
            // 采购规则
            Check(!ArmyModifierRules.CanAcquireCondition(new List<ArmyModifierState>(), 29f, "mountain_adaptation", out reason) && reason == "国库不足", "国库 29 不足 30");
            Check(ArmyModifierRules.CanAcquireCondition(new List<ArmyModifierState>(), 30f, "mountain_adaptation", out reason), "国库 30 可采购");
            Check(!ArmyModifierRules.CanAcquireCondition(new List<ArmyModifierState>(), 1000f, "camp_fever", out reason) && reason == "该军况不可主动采购", "疫病不可采购");
            Check(!ArmyModifierRules.CanAcquireCondition(new List<ArmyModifierState>(), 1000f, "mountain_specialist", out reason) && reason == "不是临时军况", "教范不可当军况采购");
            Check(!ArmyModifierRules.CanAcquireCondition(new List<ArmyModifierState>(), 1000f, "not_exists", out reason) && reason == "未知军务修正", "未知 id 采购拒绝");
            ArmyModifierCatalog.ResetContent();
            Check(ArmyModifierCatalog.All.Count == 27, "ResetContent 恢复 27 条");
        }

        private static void ValidateTerrainEffectsAndCaps()
        {
            foreach (GameEnums.TerrainCategory terrain in Enum.GetValues(typeof(GameEnums.TerrainCategory)))
            {
                string specId = ArmyModifierRules.GetTerrainSpecializationId(terrain);
                string adaptId = ArmyModifierRules.GetTerrainAdaptationId(terrain);
                ArmyModifierCatalog.TryGet(specId, out ArmyModifierDef spec);
                ArmyModifierCatalog.TryGet(adaptId, out ArmyModifierDef adapt);
                spec.Resolve(terrain, out float sp, out float ss, out float sc);
                adapt.Resolve(terrain, out float ap, out float as_, out float ac);
                Check(sp > 0f && ap > 0f && sc < 0f && ac <= 0f, "偏好地形正向下加成: " + terrain);
                GameEnums.TerrainCategory other = (GameEnums.TerrainCategory)(((int)terrain + 1) % 9);
                spec.Resolve(other, out float op, out float os, out float oc);
                adapt.Resolve(other, out float oap, out float oas, out float oac);
                Check(op < 0f && oc > 0f, "专精离开偏好地形应有战力/补给我们代价: " + terrain);
                Check(oap == 0f && oas == 0f && oac == 0f, "地形适应离开偏好地形应为零: " + terrain);
                var docs = new List<string> { specId };
                var conds = new List<ArmyModifierState> { Active(adaptId, 14) };
                ArmyModifierRules.ResolveBonuses(docs, conds, terrain, out float p, out float s, out float c);
                Near(Clamp(sp + ap), p, 0.0001f, "专精+适应战力合计: " + terrain);
                Near(Clamp(ss + as_), s, 0.0001f, "专精+适应速度合计: " + terrain);
                Near(Clamp(sc + ac), c, 0.0001f, "专精+适应补给合计: " + terrain);
                Check(p <= 0.40f + 0.0001f && s <= 0.40f + 0.0001f && c <= 0.40f + 0.0001f, "合计不得超 +40%: " + terrain);
            }
            // 具体数值抽查
            Near(1.25f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "mountain_specialist" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Mountain), 0.0001f, "山地专精 Mountain 战力 +25%");
            Near(1.15f, ArmyModifierRules.GetSpeedMultiplier(new List<string> { "mountain_specialist" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Mountain), 0.0001f, "山地专精 Mountain 速度 +15%");
            Near(0.80f, ArmyModifierRules.GetSupplyMultiplier(new List<string> { "mountain_specialist" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Mountain), 0.0001f, "山地专精 Mountain 补给 -20%");
            Near(0.90f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "mountain_specialist" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Plain), 0.0001f, "山地专精 Plain 战力 -10%");
            Near(1.35f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "mountain_specialist" }, new List<ArmyModifierState> { Active("mountain_adaptation", 14) }, GameEnums.TerrainCategory.Mountain), 0.0001f, "山地专精+山地适应 Mountain = +35%");
            Near(0.90f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "mountain_specialist" }, new List<ArmyModifierState> { Active("mountain_adaptation", 14) }, GameEnums.TerrainCategory.Plain), 0.0001f, "山地适应在 Plain 无效果，仅剩专精 -10%");
            Near(1.30f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "siege_specialist" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Plain, GameEnums.ArmyModifierContext.Fortified), 0.0001f, "攻坚专精在设防情境 +30%");
            Near(1.00f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "siege_specialist" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Plain, GameEnums.ArmyModifierContext.Field), 0.0001f, "攻坚专精在野战情境零效果");
            Near(1.40f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "siege_specialist" }, new List<ArmyModifierState> { Active("siege_adaptation", 14) }, GameEnums.TerrainCategory.Plain, GameEnums.ArmyModifierContext.Fortified), 0.0001f, "攻坚专精+攻坚准备设防 = +40% 封顶");
            Near(1.00f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "siege_specialist" }, new List<ArmyModifierState> { Active("siege_adaptation", 14) }, GameEnums.TerrainCategory.Plain, GameEnums.ArmyModifierContext.Field), 0.0001f, "攻坚类在野战整体零效果");
            Near(1.40f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "mountain_specialist", "siege_specialist" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Mountain, GameEnums.ArmyModifierContext.Fortified), 0.0001f, "山地专精+攻坚专精设防 +40% 封顶");
            Near(1.20f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "mountain_specialist", "siege_specialist" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Plain, GameEnums.ArmyModifierContext.Fortified), 0.0001f, "平原设防：山地专精-10% + 攻坚+30% = +20%（封顶前）");
            Near(1.30f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "mountain_specialist", "combined_arms_doctrine" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Mountain), 0.0001f, "专精+协同战法 = +30%");
            Near(0.95f, ArmyModifierRules.GetSpeedMultiplier(new List<string> { "logistics_doctrine" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Plain), 0.0001f, "辎重教范速度 -5%");
            Near(0.88f, ArmyModifierRules.GetSupplyMultiplier(new List<string> { "logistics_doctrine" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Plain), 0.0001f, "辎重教范补给 -12%");
            Near(0.96f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "foraging_doctrine" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Plain), 0.0001f, "就粮教范战力 -4%");
            Near(1.10f, ArmyModifierRules.GetSpeedMultiplier(new List<string> { "rapid_march_doctrine" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Plain), 0.0001f, "疾行教范速度 +10%");
            Near(1.08f, ArmyModifierRules.GetSupplyMultiplier(new List<string> { "rapid_march_doctrine" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Plain), 0.0001f, "疾行教范补给 +8%");
            // 通用军况
            Near(1.20f, ArmyModifierRules.GetSpeedMultiplier(new List<string>(), new List<ArmyModifierState> { Active("forced_march", 20) }, GameEnums.TerrainCategory.Plain), 0.0001f, "强行军速度 +20%");
            Near(1.10f, ArmyModifierRules.GetPowerMultiplier(new List<string>(), new List<ArmyModifierState> { Active("victory_fervor", 15) }, GameEnums.TerrainCategory.Plain), 0.0001f, "士气高涨 +10%");
            Near(0.85f, ArmyModifierRules.GetPowerMultiplier(new List<string>(), new List<ArmyModifierState> { Active("camp_fever", 30) }, GameEnums.TerrainCategory.Plain), 0.0001f, "营中疫病 -15%");
            // 过期/未知忽略
            var expired = new List<ArmyModifierState> { Active("forced_march", 0), Active("victory_fervor", -3), Active("unknown", 10) };
            Near(0.90f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "mountain_specialist" }, expired, GameEnums.TerrainCategory.Plain), 0.0001f, "过期/未知不生效");
            // 封顶与负向钳制
            var capRows = new List<ArmyModifierContentDef>
            {
                new ArmyModifierContentDef { modifierId = "cap_pos", displayName = "上限测试+", permanent = true, powerBonus = 0.30f, speedBonus = 0.30f, supplyConsumptionDelta = 0.30f },
                new ArmyModifierContentDef { modifierId = "cap_neg", displayName = "上限测试-", permanent = false, defaultDurationDays = 5, powerBonus = -0.60f, speedBonus = -0.60f, supplyConsumptionDelta = -0.60f }
            };
            ArmyModifierCatalog.LoadFromContent(capRows);
            Near(1.40f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "mountain_specialist", "cap_pos" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Mountain), 0.0001f, "战力封顶 +40%");
            Near(1.40f, ArmyModifierRules.GetSpeedMultiplier(new List<string> { "mountain_specialist", "cap_pos" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Mountain), 0.0001f, "速度封顶 +40%");
            Near(1.10f, ArmyModifierRules.GetSupplyMultiplier(new List<string> { "mountain_specialist", "cap_pos" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Mountain), 0.0001f, "补给 -20%+30%=+10% 未触顶");
            var negConds = new List<ArmyModifierState> { Active("camp_fever", 5), Active("forced_march", 5), Active("cap_neg", 5) };
            ArmyModifierRules.ResolveBonuses(new List<string>(), negConds, GameEnums.TerrainCategory.Plain, out float np, out float ns, out float nc);
            Near(-0.40f, np, 0.0001f, "负向战力封顶 -40%");
            Near(-0.40f, ns, 0.0001f, "负向速度封顶 -40%");
            Near(-0.30f, nc, 0.0001f, "负向补给 -30%");
            // cap_pos 作为临时不可，因为它是永久；负向永久注入测试
            ArmyModifierCatalog.LoadFromContent(new List<ArmyModifierContentDef>
            {
                new ArmyModifierContentDef { modifierId = "cap_neg_perm", displayName = "永久负向", permanent = true, powerBonus = -0.60f }
            });
            Near(0.60f, ArmyModifierRules.GetPowerMultiplier(new List<string> { "cap_neg_perm" }, new List<ArmyModifierState>(), GameEnums.TerrainCategory.Plain), 0.0001f, "永久负向钳到 0.60");
            ArmyModifierCatalog.ResetContent();
            Check(ArmyModifierCatalog.All.Count == 27, "ResetContent 恢复 27 条");
        }

        private static float Clamp(float v)
        {
            if (v < -0.40f) return -0.40f;
            if (v > 0.40f) return 0.40f;
            return v;
        }

        private static void ValidateAdvisorHelpers()
        {
            foreach (GameEnums.TerrainCategory terrain in Enum.GetValues(typeof(GameEnums.TerrainCategory)))
            {
                string specId = ArmyModifierRules.GetTerrainSpecializationId(terrain);
                string adaptId = ArmyModifierRules.GetTerrainAdaptationId(terrain);
                Check(ArmyModifierRules.RecommendDoctrine(terrain, 100f, new List<string>()) == specId, "地形专精推荐: " + terrain);
                Check(ArmyModifierRules.RecommendCondition(terrain, new List<ArmyModifierState>(), 1000f) == adaptId, "地形适应推荐: " + terrain);
                string next = ArmyModifierRules.RecommendDoctrine(terrain, 100f, new List<string> { specId });
                Check(!string.IsNullOrEmpty(next) && next != specId, "已拥有地形专精后应推荐次优教范: " + terrain);
                Check(ArmyModifierRules.RecommendCondition(terrain, new List<ArmyModifierState>(), 0f) == "", "国库为 0 时无军况可推荐: " + terrain);
            }
            Check(ArmyModifierRules.RecommendDoctrine(GameEnums.TerrainCategory.Mountain, 20f, new List<string>()) == "", "训练 20 无教范可推荐");
            Check(ArmyModifierRules.RecommendDoctrine(GameEnums.TerrainCategory.Mountain, 100f, new List<string> { "mountain_specialist" }, GameEnums.ArmyModifierContext.Fortified) == "siege_specialist", "设防情境推荐攻坚专精");
            Check(ArmyModifierRules.RecommendCondition(GameEnums.TerrainCategory.Mountain, new List<ArmyModifierState> { Active("plain_adaptation", 14) }, 1000f, GameEnums.ArmyModifierContext.Fortified) == "siege_adaptation", "地形适应槽满时设防情境推荐攻坚准备");
            ArmyModifierCatalog.TryGet("mountain_specialist", out ArmyModifierDef mountain);
            Check(ArmyModifierRules.ScoreModifier(mountain, GameEnums.TerrainCategory.Mountain) > ArmyModifierRules.ScoreModifier(mountain, GameEnums.TerrainCategory.Plain), "评分随地形变化");
            string desc = ArmyModifierRules.Describe(mountain, GameEnums.TerrainCategory.Mountain);
            Check(desc.Contains("山地战专精（常设教范·地形专精）") && desc.Contains("战力+25%") && desc.Contains("速度+15%") && desc.Contains("补给消耗-20%"), "Describe 内容: " + desc);
            ArmyModifierCatalog.TryGet("mountain_adaptation", out ArmyModifierDef adapt);
            Check(ArmyModifierRules.Describe(adapt, GameEnums.TerrainCategory.Mountain).Contains("临时军况·地形适应"), "Describe 地形适应类型");
            ArmyModifierCatalog.TryGet("siege_specialist", out ArmyModifierDef siege);
            string siegeDesc = ArmyModifierRules.Describe(siege, GameEnums.TerrainCategory.Plain, GameEnums.ArmyModifierContext.Fortified);
            Check(siegeDesc.Contains("攻坚专精（常设教范·攻坚专精）") && siegeDesc.Contains("仅设防/攻城情境生效") && siegeDesc.Contains("战力+30%"), "Describe 攻坚专精: " + siegeDesc);
            Check(ArmyModifierRules.Describe(siege, GameEnums.TerrainCategory.Plain, GameEnums.ArmyModifierContext.Field).Contains("战力+0%"), "攻坚专精野外描述为 0");
        }

        private static void ValidateCultureLayer()
        {
            LoadUnits();
            UnitCultureProfile laethis = ProfileOf(new[] { "trad_agrarian_rites", "trad_craft_guild", "trad_ancestor_cult", "trad_valley_elite" }, "ethos_scholarly");
            var roster = new Dictionary<int, float> { { 101, 10f } };
            GameEnums.TerrainCategory mountain = GameEnums.TerrainCategory.Mountain;
            GameEnums.TerrainCategory plain = GameEnums.TerrainCategory.Plain;
            float baseMountain = UnitCombatRules.EvaluatePower(roster, null, UnitCatalog.All, mountain);
            float cultureMountain = UnitCombatRules.EvaluatePower(roster, null, UnitCatalog.All, mountain, laethis);
            Near(1.15f, cultureMountain / baseMountain, 0.001f, "文化传统 101 山地 +15%");
            Near(1.4375f, 1.15f * ArmyModifierRules.GetPowerMultiplier(new List<string> { "mountain_specialist" }, new List<ArmyModifierState>(), mountain), 0.001f, "文化 1.15 × 山地专精 1.25 = 1.4375");
            Near(1.035f, 1.15f * ArmyModifierRules.GetPowerMultiplier(new List<string> { "mountain_specialist" }, new List<ArmyModifierState>(), plain), 0.001f, "文化 1.15 × 山地专精平原 0.90 = 1.035");
            Near(1.5525f, 1.15f * ArmyModifierRules.GetPowerMultiplier(new List<string> { "mountain_specialist" }, new List<ArmyModifierState> { Active("mountain_adaptation", 14) }, mountain), 0.001f, "文化 × (专精+适应) = 1.15 × 1.35 = 1.5525");
            var steel = new Dictionary<int, float> { { 102, 10f } };
            float steelBase = UnitCombatRules.EvaluatePower(steel, null, UnitCatalog.All, mountain);
            float steelCulture = UnitCombatRules.EvaluatePower(steel, null, UnitCatalog.All, mountain, laethis);
            Near(1.15f, steelCulture / steelBase, 0.001f, "文化传统对 102 同样 +15%");
        }

        private static void ValidateSources()
        {
            string army = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/Army.cs");
            Check(army.Contains("List<string> doctrineIds") && army.Contains("List<ArmyModifierState> conditions"), "Army 应存常设教范与临时军况");
            Check(!army.Contains("traitIds") && !army.Contains("temporaryModifiers"), "Army 不应残留 D261 旧命名");
            Check(army.Contains("ArmyModifierRules.GetPowerMultiplier(doctrineIds, conditions, terrain, context)"), "Army 战力按地形+情境接入军务修正");
            Check(army.Contains("ArmyModifierRules.GetSupplyMultiplier(doctrineIds, conditions, currentTerrain, currentContext)"), "Army 补给按地形+情境接入军务修正");
            Check(army.Contains("ArmyModifierRules.GetSpeedMultiplier(doctrineIds, conditions, GetCurrentTerrain(tiles), GetCurrentContext(tiles))"), "Army 行军按地形+情境接入军务修正");
            Check(army.Contains("TerrainCategoryRules.Classify") && army.Contains("TerrainCategoryRules.IsFortified"), "Army 地形来自 92 群系映射，设防是独立情境");
            Check(!army.Contains("TerrainTacticType") && !army.Contains("buildingLevels[3] > 0"), "Army 不应再用旧地形枚举/把要塞当地形");
            Check(army.Contains("ArmyModifierRules.TickConditions(conditions)"), "Army 日结倒计时军况");
            Check(army.Contains("TryAcquireDoctrine(RealmData realm") && army.Contains("TryAcquireCondition(RealmData realm"), "Army 应提供采购入口");
            Check(army.Contains("RealmTreasury.TrySpend(realm, cost)") && army.Contains("RealmTreasury.TrySpend(realm, def.TreasuryCost)"), "采购应经 RealmTreasury 扣款");
            Check(!army.Contains("Amphibious") && !army.Contains("Fortress"), "Army 不应保留旧两栖/要塞地形");
            Check(!army.Contains("Regiment") && !army.Contains("Battalion"), "不引入团/营级编制（保持人口块）");
            string save = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/ArmySaveData.cs");
            Check(save.Contains("public string[] doctrineIds") && save.Contains("public string[] conditionIds") && save.Contains("public int[] conditionDays"), "ArmySaveData 应写 D262 新字段");
            Check(save.Contains("public string[] traitIds") && save.Contains("temporaryModifierIds") && save.Contains("temporaryModifierDays"), "ArmySaveData 保留 D261 旧字段用于旧档兼容");
            Check(save.Contains("army.doctrineIds") && save.Contains("army.conditions") && save.Contains("PickLegacy(doctrineIds, traitIds)"), "ArmySaveData 应映射新字段并回退旧字段");
            Check(save.Contains("conditionIds != null && conditionIds.Length > 0 ? conditionIds : temporaryModifierIds"), "军况读取应回退旧字段");
            string index = ReadSource("MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/ContentDefinitionIndex.cs");
            Check(index.Contains("Unit/ArmyModifiers.json") && index.Contains("ArmyModifierCatalog.LoadFromContent(parsed)") && index.Contains("ArmyModifierCatalog.ResetContent()"), "ContentDefinitionIndex 加载 ArmyModifiers.json");
            string rules = ReadSource("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/ArmyModifierRules.cs");
            Check(rules.Contains("MaxDoctrines = 3") && rules.Contains("MaxSpecializations = 1") && rules.Contains("MaxFortificationSpecializations = 1") && rules.Contains("MaxConditions = 8") && rules.Contains("MaxTerrainAdaptations = 1"), "规则常量缺失");
            Check(rules.Contains("PowerBonusCap = 0.40f") && rules.Contains("SpeedBonusCap = 0.40f") && rules.Contains("SupplyDeltaCap = 0.40f"), "封顶常量缺失");
            Check(rules.Contains("RecommendDoctrine") && rules.Contains("RecommendCondition") && rules.Contains("ScoreModifier") && rules.Contains("Describe"), "缺少 AI/UI 助手");
            string json = File.ReadAllText(Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Unit/ArmyModifiers.json"));
            foreach (string suffix in new[] { "_specialist", "_adaptation" })
            {
                foreach (string t in new[] { "plain", "forest", "mountain", "river", "wetland", "desert", "hill", "cold", "coast" })
                {
                    Check(json.Contains("\"" + t + suffix + "\""), "JSON 缺少: " + t + suffix);
                }
            }
        }

        private static UnitCultureProfile ProfileOf(string[] traditions, string ethos)
        {
            var effects = new List<KeyValuePair<string, float>>();
            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Tradition/Traditions.json"))))
            {
                foreach (JsonElement item in doc.RootElement.GetProperty("traditions").EnumerateArray())
                {
                    string id = item.GetProperty("traditionId").GetString();
                    if (Array.IndexOf(traditions, id) < 0) continue;
                    foreach (JsonElement e in item.GetProperty("effects").EnumerateArray())
                        effects.Add(new KeyValuePair<string, float>(e.GetProperty("key").GetString(), e.GetProperty("value").GetSingle()));
                }
            }
            if (!string.IsNullOrEmpty(ethos))
            {
                using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Ethos/Ethos.json"))))
                {
                    foreach (JsonElement item in doc.RootElement.GetProperty("ethos").EnumerateArray())
                    {
                        if (item.GetProperty("ethosId").GetString() != ethos) continue;
                        foreach (JsonElement e in item.GetProperty("effects").EnumerateArray())
                            effects.Add(new KeyValuePair<string, float>(e.GetProperty("key").GetString(), e.GetProperty("value").GetSingle()));
                    }
                }
            }
            return UnitCultureProfile.FromEffects(effects);
        }

        private static void LoadUnits()
        {
            string path = Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Unit/Units.json");
            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path)))
            {
                var list = new List<UnitContentDef>();
                foreach (JsonElement e in doc.RootElement.GetProperty("units").EnumerateArray())
                {
                    list.Add(new UnitContentDef
                    {
                        unitId = e.GetProperty("unitId").GetInt32(),
                        unitName = e.GetProperty("unitName").GetString(),
                        category = e.GetProperty("category").GetInt32(),
                        tier = e.GetProperty("tier").GetInt32(),
                        tacticalRole = e.GetProperty("tacticalRole").GetInt32(),
                        countersRole = e.GetProperty("countersRole").GetInt32(),
                        counterStrength = e.GetProperty("counterStrength").GetSingle(),
                        armor = e.GetProperty("armor").GetSingle(),
                        armorPenetration = e.GetProperty("armorPenetration").GetSingle(),
                        shock = e.GetProperty("shock").GetSingle(),
                        brace = e.GetProperty("brace").GetSingle(),
                        cargoCapacity = e.GetProperty("cargoCapacity").GetSingle(),
                        meleeAttack = e.GetProperty("meleeAttack").GetSingle(),
                        rangedAttack = e.GetProperty("rangedAttack").GetSingle(),
                        defense = e.GetProperty("defense").GetSingle(),
                        morale = e.GetProperty("morale").GetSingle(),
                        speed = e.GetProperty("speed").GetSingle(),
                        supplyConsumption = e.GetProperty("supplyConsumption").GetSingle(),
                        manpowerCost = e.GetProperty("manpowerCost").GetSingle()
                    });
                }
                UnitCatalog.ResetContent();
                UnitCatalog.LoadFromContent(list);
            }
        }

        private static int Main()
        {
            _root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
            if (string.IsNullOrEmpty(_root)) _root = Directory.GetCurrentDirectory();
            ValidateJsonAndCatalog();
            ValidateDoctrineRules();
            ValidateConditionRules();
            ValidateTerrainEffectsAndCaps();
            ValidateAdvisorHelpers();
            ValidateCultureLayer();
            ValidateSources();
            Console.WriteLine("ARMY_DOCTRINE_CHECK_OK assertions=" + _assertions);
            return 0;
        }
    }
}
