using System;
using System.Collections.Generic;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.Units;
using MyriadCreation.World.Biome;
using MyriadCreation.World.Terrain;
using UnityEngine;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Simulation.LawHost;
using Random = UnityEngine.Random;

namespace MyriadCreation.Simulation.State
{
public class Army
{
	public int armyId;

	public string armyName;

	public int ownerRealmId;

	public int commanderId;

	[NonSerialized]
	public TransportUnit transport;

	public int currentTileIndex;

	[NonSerialized]
	public Dictionary<int, float> unitCounts = new Dictionary<int, float>();

	public const int ManpowerPerBlock = 100;

	public const float ReinforceBatchRatio = 0.1f;

	public const float TrainingOrgLossReductionMax = 0.5f;

	public const float IneffectiveOrgThreshold = 20f;

	public const float IneffectiveTotalCasualtyThreshold = 0.5f;

	public const float InstantCasualtyOrgShockThreshold = 0.2f;

	public const float BattleEndManpowerRatio = 0.3f;

	public const float InstantCasualtyOrgShock = 15f;

	public GameEnums.CombatState state;

	public float organization = 100f;

	public float morale = 100f;

	public float supply = 100f;

	public float training = 50f;

	/// <summary>
	/// D260：兵员质量等级（由 training 派生，不单独存档）。精锐是编制层质量档，不是兵种类型。
	/// </summary>
	public GameEnums.UnitQualityGrade QualityGrade
	{
		get { return UnitQualityRules.GradeFromTraining(training); }
	}

	/// <summary>D262：常设教范 id 列表（长期；至多 1 个地形专精 + 通用教范），不随日流逝。</summary>
	public List<string> doctrineIds = new List<string>();

	/// <summary>D262：临时军况（带剩余天数，每日 -1，到期移除；至多 1 个地形适应）。</summary>
	public List<ArmyModifierState> conditions = new List<ArmyModifierState>();

	public bool AddDoctrine(string modifierId, out string reason)
	{
		if (doctrineIds == null)
		{
			doctrineIds = new List<string>();
		}
		return ArmyModifierRules.AddDoctrine(doctrineIds, modifierId, out reason);
	}

	public bool RemoveDoctrine(string modifierId)
	{
		return ArmyModifierRules.RemoveDoctrine(doctrineIds, modifierId);
	}

	/// <summary>D262：以国库成本与训练门槛主动采用常设教范；事件可直接用 AddDoctrine 绕过门槛。</summary>
	public bool TryAcquireDoctrine(RealmData realm, string modifierId, out string reason)
	{
		if (doctrineIds == null)
		{
			doctrineIds = new List<string>();
		}
		if (!ArmyModifierRules.CanAcquireDoctrine(doctrineIds, training, modifierId, out reason))
		{
			return false;
		}
		ArmyModifierCatalog.TryGet(modifierId, out ArmyModifierDef def);
		float cost = def != null ? def.TreasuryCost : 0f;
		if (cost > 0f && (realm == null || realm.treasury + 0.0001f < cost))
		{
			reason = "国库不足";
			return false;
		}
		if (!ArmyModifierRules.AddDoctrine(doctrineIds, modifierId, out reason))
		{
			return false;
		}
		if (cost > 0f)
		{
			RealmTreasury.TrySpend(realm, cost);
		}
		return true;
	}

	public bool ApplyCondition(string modifierId, int durationDays, out string reason)
	{
		if (conditions == null)
		{
			conditions = new List<ArmyModifierState>();
		}
		return ArmyModifierRules.ApplyCondition(conditions, modifierId, durationDays, out reason);
	}

	/// <summary>D262：以国库成本主动施加临时军况（不可采购的如营中疫病会被拒绝）。</summary>
	public bool TryAcquireCondition(RealmData realm, string modifierId, int durationDays, out string reason)
	{
		if (conditions == null)
		{
			conditions = new List<ArmyModifierState>();
		}
		float treasury = realm != null ? realm.treasury : 0f;
		if (!ArmyModifierRules.CanAcquireCondition(conditions, treasury, modifierId, out reason))
		{
			return false;
		}
		ArmyModifierCatalog.TryGet(modifierId, out ArmyModifierDef def);
		if (!ArmyModifierRules.ApplyCondition(conditions, modifierId, durationDays, out reason))
		{
			return false;
		}
		if (def != null && def.TreasuryCost > 0f)
		{
			RealmTreasury.TrySpend(realm, def.TreasuryCost);
		}
		return true;
	}

	public bool RemoveCondition(string modifierId)
	{
		return ArmyModifierRules.RemoveCondition(conditions, modifierId);
	}

	/// <summary>每日结算由 DailyTick 调用；返回本日到期数量。</summary>
	public int TickConditions()
	{
		return ArmyModifierRules.TickConditions(conditions);
	}

	public float GetArmyModifierPowerMultiplier(GameEnums.TerrainCategory terrain, GameEnums.ArmyModifierContext context = GameEnums.ArmyModifierContext.Field)
	{
		return ArmyModifierRules.GetPowerMultiplier(doctrineIds, conditions, terrain, context);
	}

	public float GetArmyModifierSpeedMultiplier(GameEnums.TerrainCategory terrain, GameEnums.ArmyModifierContext context = GameEnums.ArmyModifierContext.Field)
	{
		return ArmyModifierRules.GetSpeedMultiplier(doctrineIds, conditions, terrain, context);
	}

	public float GetArmyModifierSupplyMultiplier(GameEnums.TerrainCategory terrain, GameEnums.ArmyModifierContext context = GameEnums.ArmyModifierContext.Field)
	{
		return ArmyModifierRules.GetSupplyMultiplier(doctrineIds, conditions, terrain, context);
	}

	/// <summary>斥候可达范围（地块，切比雪夫距离）；每日按兵力构成/状态/地形重算，D37。</summary>
	public int scoutRange = 1;

	/// <summary>P11.2：斥候是否已从主军分遣出去（需将领专精 scout_detach）。</summary>
	public bool scoutDetached;

	/// <summary>分遣斥候所在的地块（P11.2）；未分遣为 -1，观测原点随之前移。</summary>
	public int scoutTileIndex = -1;

	[NonSerialized]
	public float originalManpower;

	[NonSerialized]
	public float totalCasualtyRate;

	[NonSerialized]
	public float instantCasualtyRate;

	[NonSerialized]
	public bool isCombatIneffective;

	[NonSerialized]
	public float pursuitBonus;

	public List<int> movePath = new List<int>();

	public int moveTargetTile = -1;

	public float moveProgress;

	public float GetTotalManpower(Dictionary<int, UnitDef> unitDefs)
	{
		// unitDefs 在场景/测试/读档早期可能还没初始化：宁可返回 0，也不要在每日结算里 NRE。
		if (unitDefs == null)
		{
			return 0f;
		}
		float num = 0f;
		foreach (KeyValuePair<int, float> unitCount in unitCounts)
		{
			if (unitDefs.TryGetValue(unitCount.Key, out var value))
			{
				num += unitCount.Value * value.manpowerCost;
			}
		}
		return num;
	}

	/// <summary>D258：无对手预览战力（兼容旧调用）。有实际对手时 CombatManager 改用 CalculateCombatPowerAgainst。</summary>
	public float CalculateCombatPower(Dictionary<int, UnitDef> unitDefs, TileData tile, int raceId = -1, UnitCultureProfile culture = null)
	{
		return CalculateCombatPowerAgainst(unitDefs, tile, null, culture);
	}

	/// <summary>
	/// D258/D259：按 UnitCombatRules 计算战力——地形×克制×破甲×冲击×混编协同×文化传统/气质乘区，
	/// 再乘组织/士气/训练/补给等军队级状态修正。enemy 为空时退化为无克制无装甲预览。
	/// </summary>
	public float CalculateCombatPowerAgainst(Dictionary<int, UnitDef> unitDefs, TileData tile, Army enemy, UnitCultureProfile culture = null)
	{
		if (unitDefs == null)
		{
			return 0f;
		}
		GameEnums.TerrainCategory terrain = GetTerrainCategory(tile);
		GameEnums.ArmyModifierContext context = GetTerrainContext(tile);
		Dictionary<int, float> enemyCounts = enemy != null ? enemy.unitCounts : null;
		// 敌方若在不同地块，其平均装甲/结阵仍按敌军兵种构成统计；地形修正只取本方所在战场。
		float num = UnitCombatRules.EvaluatePower(unitCounts, enemyCounts, unitDefs, terrain, culture);
		float num3 = UnitQualityRules.PowerMultiplier(training);
		// D263：军务修正层（常设教范+临时军况）按地形类别 + 作战情境分开结算；攻坚类只在设防情境生效，野外零效果。
		float armyModifier = ArmyModifierRules.GetPowerMultiplier(doctrineIds, conditions, terrain, context);
		num *= (0.5f + organization / 200f) * (0.5f + morale / 200f) * num3 * armyModifier;
		if (supply < 30f)
		{
			num *= 0.5f + supply / 60f;
		}
		return num;
	}

	public void DailyTick(Dictionary<int, UnitDef> unitDefs, TileData[] tiles, SeaLandGenerator seaLand, UnitCultureProfile culture = null)
	{
		if (unitDefs == null)
		{
			return;
		}
		GameEnums.TerrainCategory currentTerrain = GetCurrentTerrain(tiles);
		GameEnums.ArmyModifierContext currentContext = GetCurrentContext(tiles);
		float num = 0f;
		foreach (KeyValuePair<int, float> unitCount in unitCounts)
		{
			if (unitDefs.TryGetValue(unitCount.Key, out var value))
			{
				num += unitCount.Value * value.supplyConsumption;
			}
		}
		// D263：军务修正的补给消耗乘区（按当前地形类别 + 设防情境；攻坚准备在设防时更省补给）。
		num *= ArmyModifierRules.GetSupplyMultiplier(doctrineIds, conditions, currentTerrain, currentContext);
		supply = Mathf.Max(0f, supply - num);
		if (supply <= 0f)
		{
			float num2 = 1f - training / 100f * 0.5f;
			organization = Mathf.Max(0f, organization - 5f * num2);
			morale = Mathf.Max(0f, morale - 10f);
			if (tiles[currentTileIndex].ownerRealmId != ownerRealmId)
			{
				tiles[currentTileIndex].stability = Mathf.Max(0f, tiles[currentTileIndex].stability - 3f);
				tiles[currentTileIndex].development = Mathf.Max(0f, tiles[currentTileIndex].development - 0.01f);
			}
		}
		if (state == GameEnums.CombatState.Marching && movePath.Count > 0)
		{
			MoveTick(unitDefs, tiles, seaLand, culture);
		}
		if (state == GameEnums.CombatState.Idle && supply > 30f)
		{
			training = Mathf.Min(100f, training + 0.1f);
		}
		// D262：临时军况按日倒计时，到期自动移除（在当日效果结算之后）。
		ArmyModifierRules.TickConditions(conditions);
	}

	/// <summary>
	/// 补员；manpowerMultiplier 为法律/法令人力乘子（LawEffectRuntime.GetManpowerMultiplier），
	/// 默认 1 保持旧行为，只放大"可用补员人力"，不改变单位成本。
	/// </summary>
	public int ReinforceUnit(int unitId, float targetCount, int availableManpower, Dictionary<int, UnitDef> unitDefs, float manpowerMultiplier = 1f)
	{
		if (!unitCounts.ContainsKey(unitId))
		{
			return 0;
		}
		if (!unitDefs.TryGetValue(unitId, out var value))
		{
			return 0;
		}
		float num = unitCounts[unitId];
		if (num >= targetCount)
		{
			return 0;
		}
		float num2 = Mathf.Min(targetCount * 0.1f, targetCount - num);
		int num3 = Mathf.CeilToInt(num2 * value.manpowerCost);
		// 法律/法令人力乘子：按乘子放大可用补员人力（不改单位成本；乘子=1 时与旧行为一致）。
		int usableManpower = Mathf.Max(0, Mathf.FloorToInt((float)availableManpower * Mathf.Max(0f, manpowerMultiplier)));
		if (num3 > usableManpower)
		{
			num2 = ((value.manpowerCost > 0f) ? ((float)usableManpower / value.manpowerCost) : 0f);
			num3 = usableManpower;
		}
		unitCounts[unitId] = num + num2;
		float totalManpower = GetTotalManpower(unitDefs);
		if (totalManpower > 0f)
		{
			float num4 = num2 * value.manpowerCost / totalManpower;
			training = Mathf.Max(0f, training - num4 * 20f);
		}
		return num3;
	}

	public string GetTrainingLevel()
	{
		return UnitQualityRules.GetGradeName(training);
	}

	public void RecordBattleStartManpower(Dictionary<int, UnitDef> unitDefs)
	{
		originalManpower = GetTotalManpower(unitDefs);
		totalCasualtyRate = 0f;
		instantCasualtyRate = 0f;
		isCombatIneffective = false;
		pursuitBonus = 0f;
	}

	public void UpdateCasualtyRates(Dictionary<int, UnitDef> unitDefs, float lossesThisPhase)
	{
		if (!(originalManpower <= 0f))
		{
			float totalManpower = GetTotalManpower(unitDefs);
			totalCasualtyRate = Mathf.Clamp01(1f - totalManpower / originalManpower);
			instantCasualtyRate = Mathf.Clamp01(lossesThisPhase / originalManpower);
		}
	}

	public bool CheckCombatIneffective()
	{
		isCombatIneffective = organization <= 20f || totalCasualtyRate >= 0.5f;
		return isCombatIneffective;
	}

	public void ApplyInstantCasualtyOrgShock()
	{
		if (instantCasualtyRate >= 0.2f)
		{
			float num = 15f * (instantCasualtyRate / 0.2f);
			organization = Mathf.Max(0f, organization - num);
		}
	}

	public bool CheckBattleEnd(Dictionary<int, UnitDef> unitDefs)
	{
		if (originalManpower <= 0f)
		{
			return true;
		}
		return GetTotalManpower(unitDefs) / originalManpower <= 0.3f;
	}

	public bool ShouldRetreat(float commanderAbility = 50f)
	{
		return ShouldRetreat(commanderAbility, Random.value);
	}

	/// <summary>D258：确定性溃退判定入口——由 CombatManager 传入 (seed,day,双方 id) 派生的 roll01，保证同输入同结果。</summary>
	public bool ShouldRetreat(float commanderAbility, float roll01)
	{
		float num = 0.5f;
		num += (50f - morale) / 100f * 0.4f;
		num += UnitQualityRules.RetreatModifier(training);
		float num2 = 1f - Mathf.Abs(commanderAbility - 50f) / 50f;
		num *= 0.6f + num2 * 0.4f;
		if (organization <= 5f)
		{
			num = 1f;
		}
		return roll01 < Mathf.Clamp01(num);
	}

	public float CalculatePursuitEfficiency(Army enemy)
	{
		if (enemy == null || !enemy.isCombatIneffective)
		{
			return 1f;
		}
		float num = 1f + (20f - enemy.organization) / 20f * 0.5f;
		float num2 = UnitQualityRules.PursuitEfficiencyMultiplier(training);
		return num * num2;
	}

	private void MoveTick(Dictionary<int, UnitDef> unitDefs, TileData[] tiles, SeaLandGenerator seaLand, UnitCultureProfile culture = null)
	{
		if (movePath.Count == 0)
		{
			return;
		}
		float num = float.MaxValue;
		foreach (KeyValuePair<int, float> unitCount in unitCounts)
		{
			if (unitDefs.TryGetValue(unitCount.Key, out var value))
			{
				// D259：mobility（迁徙/游牧习俗）为行军速度提供有上限的乘区。
				num = Mathf.Min(num, value.speed * (culture != null ? culture.GetSpeedMultiplier(value) : 1f));
			}
		}
		if (num == float.MaxValue)
		{
			num = 1f;
		}
		float num2 = 1f - tiles[currentTileIndex].slopeDegree / 90f * 0.5f;
		if (tiles[currentTileIndex].roadLevel == GameEnums.RoadLevel.None)
		{
			num2 *= 0.7f;
		}
		float num3 = ((transport != null) ? transport.MoveSpeedMultiplier(TerrainConditions.FromTile(tiles[currentTileIndex])) : 1f);
		// D263：军队特质/修正的行军速度乘区（按地形类别 + 设防情境；山地战专精在山地更快、出山稍慢；强行军临时提速）。
		float armySpeed = ArmyModifierRules.GetSpeedMultiplier(doctrineIds, conditions, GetCurrentTerrain(tiles), GetCurrentContext(tiles));
		moveProgress += num * num2 * num3 * armySpeed;
		if (moveProgress >= 1f)
		{
			moveProgress = 0f;
			currentTileIndex = movePath[0];
			movePath.RemoveAt(0);
			if (movePath.Count == 0)
			{
				state = GameEnums.CombatState.Idle;
			}
		}
	}

	public void SetMoveTarget(int targetTile, TileData[] tiles, SeaLandGenerator seaLand, int mapWidth)
	{
		movePath = FindPath(currentTileIndex, targetTile, tiles, seaLand, mapWidth);
		moveTargetTile = targetTile;
		state = GameEnums.CombatState.Marching;
		moveProgress = 0f;
	}

	private List<int> FindPath(int start, int end, TileData[] tiles, SeaLandGenerator seaLand, int mapWidth)
	{
		List<int> list = new List<int>();
		List<int> list2 = new List<int>();
		Dictionary<int, int> dictionary = new Dictionary<int, int>();
		Dictionary<int, float> dictionary2 = new Dictionary<int, float>();
		Dictionary<int, float> dictionary3 = new Dictionary<int, float>();
		list2.Add(start);
		dictionary2[start] = 0f;
		dictionary3[start] = Heuristic(start, end, mapWidth);
		while (list2.Count > 0)
		{
			int num = list2[0];
			float num2 = dictionary3.GetValueOrDefault(num, float.MaxValue);
			for (int i = 1; i < list2.Count; i++)
			{
				float valueOrDefault = dictionary3.GetValueOrDefault(list2[i], float.MaxValue);
				if (valueOrDefault < num2)
				{
					num2 = valueOrDefault;
					num = list2[i];
				}
			}
			list2.Remove(num);
			if (num == end)
			{
				while (dictionary.ContainsKey(num))
				{
					list.Insert(0, num);
					num = dictionary[num];
				}
				return list;
			}
			foreach (int neighbourIndex in seaLand.GetNeighbourIndices(num))
			{
				if (!tiles[neighbourIndex].isLand && tiles[neighbourIndex].oceanTier == GameEnums.OceanTier.DeepSea)
				{
					continue;
				}
				float num3 = 1f + tiles[neighbourIndex].slopeDegree / 45f;
				float num4 = dictionary2.GetValueOrDefault(num, float.MaxValue) + num3;
				if (num4 < dictionary2.GetValueOrDefault(neighbourIndex, float.MaxValue))
				{
					dictionary[neighbourIndex] = num;
					dictionary2[neighbourIndex] = num4;
					dictionary3[neighbourIndex] = num4 + Heuristic(neighbourIndex, end, mapWidth);
					if (!list2.Contains(neighbourIndex))
					{
						list2.Add(neighbourIndex);
					}
				}
			}
		}
		return list;
	}

	private float Heuristic(int a, int b, int mapWidth)
	{
		int num = a % mapWidth;
		int num2 = a / mapWidth;
		int num3 = b % mapWidth;
		int num4 = b / mapWidth;
		return Mathf.Abs(num - num3) + Mathf.Abs(num2 - num4);
	}

	private GameEnums.TerrainCategory GetCurrentTerrain(TileData[] tiles)
	{
		if (tiles != null && currentTileIndex >= 0 && currentTileIndex < tiles.Length)
		{
			return GetTerrainCategory(tiles[currentTileIndex]);
		}
		return GameEnums.TerrainCategory.Plain;
	}

	private GameEnums.ArmyModifierContext GetCurrentContext(TileData[] tiles)
	{
		if (tiles != null && currentTileIndex >= 0 && currentTileIndex < tiles.Length)
		{
			return GetTerrainContext(tiles[currentTileIndex]);
		}
		return GameEnums.ArmyModifierContext.Field;
	}

	/// <summary>D263：地形类别来自 92 群系→9 类别的显式映射 + 河流/水域覆盖；设防不再是地形。</summary>
	private GameEnums.TerrainCategory GetTerrainCategory(TileData tile)
	{
		int overrideCategory = BiomeRegistry.GetTerrainCategory((int)tile.biome);
		return TerrainCategoryRules.Classify(tile.exists, tile.isLand, tile.isRiver, tile.biome, overrideCategory);
	}

	private GameEnums.ArmyModifierContext GetTerrainContext(TileData tile)
	{
		return TerrainCategoryRules.GetContext(TerrainCategoryRules.IsFortified(tile.buildingLevels));
	}
}
}
