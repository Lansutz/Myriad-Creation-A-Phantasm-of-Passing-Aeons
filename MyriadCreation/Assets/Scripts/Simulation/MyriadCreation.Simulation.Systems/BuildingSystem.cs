using System;
using System.Collections.Generic;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Core.Events;
using MyriadCreation.Simulation.State;
using UnityEngine;
using MyriadCreation.Content.Definitions;
using MyriadCreation.World.Settlement;
using MyriadCreation.Simulation.WorldState;

namespace MyriadCreation.Simulation.Systems
{
[Serializable]
public class BuildingSystem
{
	public const int WaterMillBuildingId = 103;
	public const int WaterMillingInnovationId = 106;

	private readonly TileData[] _tiles;

	private readonly Dictionary<int, BuildingDef> _buildingDefs = new Dictionary<int, BuildingDef>();

	private readonly Dictionary<int, List<ActiveBuilding>> _tileBuildings = new Dictionary<int, List<ActiveBuilding>>();

	private readonly SimulationEventBus _events;

	/// <summary>真实世界宿主；为空时保留旧单元测试的纯地块建造行为。</summary>
	private readonly GameWorld _world;

	public InnovationTree Innovations { get; set; }

	public BuildingSystem(TileData[] tiles, SimulationEventBus events = null, GameWorld world = null)
	{
		_tiles = tiles;
		_events = events;
		_world = world;
		InitializeBuildingDefs();
	}

	private void InitializeBuildingDefs()
	{
		if (BuildingCatalog.IsLoaded)
		{
			foreach (KeyValuePair<int, BuildingDef> pair in BuildingCatalog.All)
			{
				_buildingDefs[pair.Key] = pair.Value;
			}
			return;
		}
		AddBuildingDef(100, "农田", BuildingCategory.Agriculture, 1, 100f, new Dictionary<int, float> { { 30, 20f } });
		AddBuildingDef(101, "灌溉渠", BuildingCategory.Agriculture, 2, 200f, new Dictionary<int, float>
		{
			{ 30, 30f },
			{ 40, 10f }
		});
		AddBuildingDef(102, "粮仓", BuildingCategory.Agriculture, 2, 300f, new Dictionary<int, float>
		{
			{ 30, 10f },
			{ 40, 20f }
		});
		AddBuildingDef(WaterMillBuildingId, "磨坊", BuildingCategory.Agriculture, 3, 500f, new Dictionary<int, float> { { 31, 20f } });
		BuildingDef waterMill = _buildingDefs[WaterMillBuildingId];
		waterMill.requiredInnovation = WaterMillingInnovationId;
		_buildingDefs[WaterMillBuildingId] = waterMill;
		ConfigureStorage(102, StorageKind.Food, 2500f);
		AddBuildingDef(104, "大型粮仓", BuildingCategory.Agriculture, 3, 600f, new Dictionary<int, float> { { 30, 30f }, { 40, 30f } });
		ConfigureStorage(104, StorageKind.Food, 2500f, 102, new Dictionary<int, float> { { 30, 20f }, { 40, 20f } }, 30);
		AddBuildingDef(105, "盐仓", BuildingCategory.Agriculture, 1, 180f, new Dictionary<int, float> { { 30, 15f }, { 40, 5f } });
		ConfigureStorage(105, StorageKind.Salt, 1000f);
		AddBuildingDef(106, "盐库", BuildingCategory.Agriculture, 2, 360f, new Dictionary<int, float> { { 30, 25f }, { 40, 15f } });
		ConfigureStorage(106, StorageKind.Salt, 1000f, 105, new Dictionary<int, float> { { 30, 15f }, { 40, 10f } }, 20);
		AddBuildingDef(LivestockProduction.PastureBuildingId, "牧场", BuildingCategory.Agriculture, 1, 120f, new Dictionary<int, float> { { 30, 20f } });
		BuildingDef pasture = _buildingDefs[LivestockProduction.PastureBuildingId];
		pasture.requiredInnovation = LivestockProduction.PastureManagementInnovationId;
		pasture.buildDays = 15;
		_buildingDefs[LivestockProduction.PastureBuildingId] = pasture;
		AddBuildingDef(200, "铁匠铺", BuildingCategory.Craft, 1, 200f, new Dictionary<int, float>
		{
			{ 50, 10f },
			{ 70, 5f }
		});
		AddBuildingDef(201, "木工坊", BuildingCategory.Craft, 1, 150f, new Dictionary<int, float> { { 30, 10f } });
		AddBuildingDef(202, "纺织坊", BuildingCategory.Craft, 2, 300f, new Dictionary<int, float> { { 11, 10f } });
		AddBuildingDef(203, "窑炉", BuildingCategory.Craft, 2, 400f, new Dictionary<int, float> { { 40, 15f } });
		AddBuildingDef(204, "造船厂", BuildingCategory.Craft, 3, 800f, new Dictionary<int, float>
		{
			{ 30, 50f },
			{ 70, 20f }
		});
		AddBuildingDef(300, "土路", BuildingCategory.Road, 1, 50f, new Dictionary<int, float> { { 40, 5f } });
		AddBuildingDef(301, "石砌路", BuildingCategory.Road, 2, 200f, new Dictionary<int, float> { { 40, 20f } });
		AddBuildingDef(302, "帝国大道", BuildingCategory.Road, 3, 500f, new Dictionary<int, float> { { 40, 50f } });
		AddBuildingDef(303, "桥梁", BuildingCategory.Road, 2, 300f, new Dictionary<int, float> { { 40, 30f } });
		AddBuildingDef(400, "木栅栏", BuildingCategory.Defense, 1, 100f, new Dictionary<int, float> { { 30, 20f } });
		AddBuildingDef(401, "石墙", BuildingCategory.Defense, 2, 400f, new Dictionary<int, float> { { 40, 50f } });
		AddBuildingDef(402, "箭塔", BuildingCategory.Defense, 2, 300f, new Dictionary<int, float>
		{
			{ 40, 20f },
			{ 70, 10f }
		});
		AddBuildingDef(403, "城堡", BuildingCategory.Defense, 3, 1000f, new Dictionary<int, float>
		{
			{ 40, 100f },
			{ 70, 30f }
		});
		AddBuildingDef(404, "要塞", BuildingCategory.Defense, 4, 2000f, new Dictionary<int, float>
		{
			{ 40, 200f },
			{ 70, 50f }
		});
		AddBuildingDef(500, "集市", BuildingCategory.Market, 1, 150f, new Dictionary<int, float> { { 30, 10f } });
		AddBuildingDef(501, "市场大厅", BuildingCategory.Market, 2, 400f, new Dictionary<int, float> { { 30, 30f } });
		AddBuildingDef(502, "商会会馆", BuildingCategory.Market, 3, 800f, new Dictionary<int, float> { { 30, 50f } });
		AddBuildingDef(503, "银行", BuildingCategory.Market, 4, 1500f, new Dictionary<int, float> { { 60, 100f } });
		AddBuildingDef(504, "海关", BuildingCategory.Market, 2, 300f, new Dictionary<int, float> { { 30, 20f } });
		AddBuildingDef(505, "货栈", BuildingCategory.Market, 1, 220f, new Dictionary<int, float> { { 30, 20f }, { 40, 5f } });
		ConfigureStorage(505, StorageKind.Goods, 2000f);
		AddBuildingDef(506, "货仓", BuildingCategory.Market, 2, 450f, new Dictionary<int, float> { { 30, 35f }, { 40, 15f } });
		ConfigureStorage(506, StorageKind.Goods, 2000f, 505, new Dictionary<int, float> { { 30, 20f }, { 40, 10f } }, 20);
		AddBuildingDef(600, "村社公所", BuildingCategory.Admin, 1, 100f, new Dictionary<int, float> { { 30, 10f } });
		AddBuildingDef(601, "城镇厅", BuildingCategory.Admin, 2, 300f, new Dictionary<int, float> { { 40, 30f } });
		AddBuildingDef(602, "总督府", BuildingCategory.Admin, 3, 700f, new Dictionary<int, float> { { 40, 80f } });
		AddBuildingDef(603, "王宫", BuildingCategory.Admin, 4, 2000f, new Dictionary<int, float>
		{
			{ 40, 200f },
			{ 60, 100f }
		});
		AddBuildingDef(604, "法院", BuildingCategory.Admin, 2, 400f, new Dictionary<int, float> { { 40, 30f } });
		AddBuildingDef(605, "档案馆", BuildingCategory.Admin, 2, 300f, new Dictionary<int, float> { { 40, 20f } });
		AddBuildingDef(606, "金库", BuildingCategory.Admin, 1, 350f, new Dictionary<int, float> { { 30, 10f }, { 40, 25f } });
		ConfigureStorage(606, StorageKind.Treasury, 5000f);
		AddBuildingDef(607, "国库金库", BuildingCategory.Admin, 2, 700f, new Dictionary<int, float> { { 40, 50f }, { 60, 5f } });
		ConfigureStorage(607, StorageKind.Treasury, 5000f, 606, new Dictionary<int, float> { { 40, 30f }, { 60, 2f } }, 20);
	}

	private void AddBuildingDef(int id, string name, BuildingCategory category, int tier, float cost, Dictionary<int, float> materials)
	{
		_buildingDefs[id] = new BuildingDef
		{
			buildingId = id,
			buildingName = name,
			category = category,
			tier = tier,
			buildCost = cost,
			materialCost = materials,
			buildDays = tier * 10
		};
	}

	private void ConfigureStorage(int buildingId, StorageKind kind, float capacityPerTier,
		int upgradeFrom = 0, Dictionary<int, float> upgradeMaterials = null, int upgradeDays = 0)
	{
		if (!_buildingDefs.TryGetValue(buildingId, out BuildingDef def)) return;
		def.storageKind = kind;
		def.capacityPerTier = capacityPerTier;
		def.upgradeFrom = upgradeFrom;
		def.upgradeMaterials = upgradeMaterials;
		def.upgradeDays = upgradeDays;
		_buildingDefs[buildingId] = def;
	}

	public static bool CanSupportWaterMill(TileData tile)
	{
		return tile.exists && tile.isLand && tile.isRiver;
	}

	public bool CanBuildBuilding(int tileIndex, int buildingId, int realmId, RealmData realm)
	{
		if (realm == null || _tiles == null || tileIndex < 0 || tileIndex >= _tiles.Length)
			return false;
		if (!_buildingDefs.TryGetValue(buildingId, out BuildingDef def)) return false;
		if (_tiles[tileIndex].ownerRealmId != realmId || realm.realmId != realmId) return false;
		if (buildingId == AgricultureYield.IrrigationBuildingId
			&& !AgricultureProductionFactors.CanSupportIrrigation(_tiles[tileIndex])) return false;
		if (buildingId == WaterMillBuildingId && !CanSupportWaterMill(_tiles[tileIndex])) return false;
		if (buildingId == LivestockProduction.PastureBuildingId
			&& !LivestockProduction.CanSupportPasture(_tiles[tileIndex])) return false;
		if (!HasInnovationGate(realmId, def)) return false;
		float treasuryCost = Mathf.Max(0f, def.buildCost);
		if (realm.treasury + 0.0001f < treasuryCost) return false;
		if (_tileBuildings.TryGetValue(tileIndex, out List<ActiveBuilding> existing) && existing.Count >= 5)
			return false;
		if (!TryPrepareStorageConstruction(tileIndex, def, out _, out _)) return false;
		if (_world != null)
		{
			TradeCenter inventory = GetRegionalInventory(tileIndex);
			if (!HasMaterials(inventory, ResolveMaterialCost(def))) return false;
		}
		return true;
	}

	/// <summary>直接掌握门槛，或掌握任何 unlockRefs 指向该建筑的革新；未被引用的无门槛建筑可直接建造。</summary>
	private bool HasInnovationGate(int realmId, BuildingDef def)
	{
		if (Innovations == null) return true;
		if (def.requiredInnovation > 0)
		{
			return Innovations.HasInnovation(realmId, def.requiredInnovation)
				|| Innovations.IsUnlockGranted(realmId, InnovationUnlockKind.Building, def.buildingId);
		}
		return !Innovations.IsUnlockReferenced(InnovationUnlockKind.Building, def.buildingId)
			|| Innovations.IsUnlockGranted(realmId, InnovationUnlockKind.Building, def.buildingId);
	}

	public int GetConstructionDays(BuildingDef def)
	{
		return Mathf.Max(1, def.upgradeFrom > 0 && def.upgradeDays > 0 ? def.upgradeDays : def.buildDays);
	}

	private static Dictionary<int, float> ResolveMaterialCost(BuildingDef def)
	{
		return def.upgradeFrom > 0 && def.upgradeMaterials != null && def.upgradeMaterials.Count > 0
			? def.upgradeMaterials : def.materialCost;
	}

	private TradeCenter GetRegionalInventory(int tileIndex)
	{
		if (_world?.tradeCenters == null || _tiles == null || tileIndex < 0 || tileIndex >= _tiles.Length)
			return null;
		int regionId = _tiles[tileIndex].regionId;
		return _world.tradeCenters.GetValueOrDefault(regionId);
	}

	private static bool HasMaterials(TradeCenter inventory, Dictionary<int, float> materials)
	{
		if (materials == null || materials.Count == 0) return true;
		if (inventory?.inventory == null) return false;
		foreach (KeyValuePair<int, float> material in materials)
		{
			if (material.Key < 0 || material.Value < 0f) return false;
			if (material.Value <= 0f) continue;
			if (inventory.inventory.GetValueOrDefault(material.Key, 0f) + 0.0001f < material.Value)
				return false;
		}
		return true;
	}

	private SettlementData FindSettlementAtTile(int tileIndex)
	{
		if (_world?.settlements == null) return null;
		foreach (SettlementData settlement in _world.settlements.Values)
			if (settlement != null && settlement.tileIndex == tileIndex) return settlement;
		return null;
	}

	private static bool IsActiveWarehouseFacility(SettlementData settlement, SettlementBlock block)
	{
		if (settlement?.facilities == null || block == null || !block.enabled) return false;
		for (int i = 0; i < settlement.facilities.Count; i++)
		{
			FacilityData facility = settlement.facilities[i];
			if (facility != null && facility.facilityType == FacilityType.Warehouse
				&& facility.constructionState == ConstructionState.Complete
				&& facility.damageState != FacilityDamageState.Disabled
				&& facility.damageState != FacilityDamageState.Destroyed
				&& string.Equals(facility.hostBlockId, block.blockId, StringComparison.Ordinal))
				return true;
		}
		return false;
	}

	private SettlementBlock FindUpgradeTarget(SettlementData settlement, BuildingDef def)
	{
		if (settlement == null) return null;
		foreach (SettlementBlock block in settlement.GetBlocks(SettlementBlockKind.Warehouse))
		{
			if (block == null || block.buildingDefId != def.upgradeFrom || !IsActiveWarehouseFacility(settlement, block))
				continue;
			bool alreadyUpgrading = false;
			foreach (KeyValuePair<int, List<ActiveBuilding>> pair in _tileBuildings)
			{
				for (int i = 0; i < pair.Value.Count; i++)
				{
					ActiveBuilding active = pair.Value[i];
					if (!active.isComplete && string.Equals(active.upgradeTargetBlockId, block.blockId, StringComparison.Ordinal))
					{
						alreadyUpgrading = true;
						break;
					}
				}
				if (alreadyUpgrading) break;
			}
			if (!alreadyUpgrading) return block;
		}
		return null;
	}

	private int CountPendingNewStorage(int tileIndex)
	{
		if (!_tileBuildings.TryGetValue(tileIndex, out List<ActiveBuilding> buildings)) return 0;
		int count = 0;
		for (int i = 0; i < buildings.Count; i++)
		{
			ActiveBuilding active = buildings[i];
			if (!active.isComplete && active.upgradeFromBuildingId <= 0
				&& _buildingDefs.TryGetValue(active.buildingId, out BuildingDef def)
				&& def.storageKind != StorageKind.None) count++;
		}
		return count;
	}

	/// <summary>仓储必须落在真实聚落；升级锁定既有节点，新建同时预留建筑与设施容量。</summary>
	private bool TryPrepareStorageConstruction(int tileIndex, BuildingDef def,
		out SettlementData settlement, out SettlementBlock upgradeTarget)
	{
		settlement = null;
		upgradeTarget = null;
		if (def.storageKind == StorageKind.None || _world == null) return true;
		settlement = FindSettlementAtTile(tileIndex);
		if (settlement == null || settlement.IsRuined) return false;
		if (def.upgradeFrom > 0)
		{
			upgradeTarget = FindUpgradeTarget(settlement, def);
			return upgradeTarget != null;
		}
		WorldRuleSettings rules = WorldRuleSettings.NormalizeOrDefault(_world.WorldRules);
		if (!SettlementStructureCapacity.CanAddBlock(settlement, SettlementBlockKind.Warehouse,
			null, rules, out _)) return false;
		if (!SettlementStructureCapacity.CanAddFacility(settlement, settlement, string.Empty, rules, out _))
			return false;
		int pending = CountPendingNewStorage(tileIndex);
		if (SettlementStructureCapacity.CountBuildings(settlement) + pending >= rules.settlementBuildingLimit)
			return false;
		if (SettlementStructureCapacity.CountFacilities(settlement) + pending >= rules.settlementFacilityLimit)
			return false;
		return true;
	}

	public bool BuildBuilding(int tileIndex, int buildingId, int realmId, RealmData realm)
	{
		if (!CanBuildBuilding(tileIndex, buildingId, realmId, realm))
		{
			return false;
		}
		return StartBuildingInternal(tileIndex, buildingId, realmId, realm, -1, -1, -1);
	}

	public bool StartPlannedBuilding(int tileIndex, int buildingId, int realmId, RealmData realm, int constructionPlanId, int builderCharacterId = -1, int innovationId = -1)
	{
		if (!CanBuildBuilding(tileIndex, buildingId, realmId, realm))
		{
			return false;
		}
		return StartBuildingInternal(tileIndex, buildingId, realmId, realm, constructionPlanId, builderCharacterId, innovationId);
	}

	private bool StartBuildingInternal(int tileIndex, int buildingId, int realmId, RealmData realm, int constructionPlanId, int builderCharacterId, int innovationId)
	{
		if (!_buildingDefs.TryGetValue(buildingId, out BuildingDef def) || !HasInnovationGate(realmId, def))
			return false;
		if (!TryPrepareStorageConstruction(tileIndex, def, out _, out SettlementBlock upgradeTarget))
			return false;
		TradeCenter inventory = _world != null ? GetRegionalInventory(tileIndex) : null;
		Dictionary<int, float> materials = ResolveMaterialCost(def);
		float treasuryCost = Mathf.Max(0f, def.buildCost);
		if (realm.treasury + 0.0001f < treasuryCost || (_world != null && !HasMaterials(inventory, materials)))
			return false;

		// 先扣真实材料，最后扣国库；任何意外失败都按原库存直接回补，不受当前剩余容量影响。
		List<KeyValuePair<int, float>> removed = new List<KeyValuePair<int, float>>();
		if (_world != null && materials != null)
		{
			foreach (KeyValuePair<int, float> material in materials)
			{
				if (material.Value <= 0f) continue;
				if (!inventory.RemoveGoods(material.Key, material.Value))
				{
					RestoreMaterials(inventory, removed);
					return false;
				}
				removed.Add(material);
			}
		}
		if (!RealmTreasury.TrySpend(realm, treasuryCost))
		{
			RestoreMaterials(inventory, removed);
			return false;
		}

		int constructionDays = GetConstructionDays(def);
		ActiveBuilding item = new ActiveBuilding
		{
			buildingId = buildingId,
			tileIndex = tileIndex,
			realmId = realmId,
			constructionDays = constructionDays,
			remainingDays = constructionDays,
			isComplete = false,
			constructionPlanId = constructionPlanId,
			builderCharacterId = builderCharacterId,
			innovationId = innovationId,
			upgradeFromBuildingId = def.upgradeFrom,
			upgradeTargetBlockId = upgradeTarget?.blockId ?? string.Empty
		};
		if (!_tileBuildings.TryGetValue(tileIndex, out List<ActiveBuilding> buildings))
		{
			buildings = new List<ActiveBuilding>();
			_tileBuildings[tileIndex] = buildings;
		}
		buildings.Add(item);
		if (Innovations != null)
		{
			Innovations.AddPractice(realmId, InnovationField.Construction, Mathf.Max(1, def.tier) * 2f);
			InnovationDef gate = Innovations.GetInnovation(def.requiredInnovation);
			if (gate != null && gate.field != InnovationField.Construction)
				Innovations.AddPractice(realmId, gate.field, Mathf.Max(1, def.tier));
		}
		return true;
	}

	private static void RestoreMaterials(TradeCenter inventory, List<KeyValuePair<int, float>> removed)
	{
		if (inventory?.inventory == null || removed == null) return;
		for (int i = 0; i < removed.Count; i++)
		{
			KeyValuePair<int, float> material = removed[i];
			inventory.inventory[material.Key] = inventory.inventory.GetValueOrDefault(material.Key, 0f) + material.Value;
		}
	}

	public void DailyTick()
	{
		foreach (KeyValuePair<int, List<ActiveBuilding>> tileBuilding in _tileBuildings)
		{
			for (int num = tileBuilding.Value.Count - 1; num >= 0; num--)
			{
				ActiveBuilding activeBuilding = tileBuilding.Value[num];
				if (!activeBuilding.isComplete && !activeBuilding.ManagedByPlan)
				{
					AdvanceBuildingOneDay(activeBuilding);
				}
			}
		}
	}

	public float AdvancePlannedConstruction(int constructionPlanId, float deltaDays)
	{
		if (deltaDays <= 0f)
		{
			return 0f;
		}
		ActiveBuilding activeBuilding = null;
		foreach (KeyValuePair<int, List<ActiveBuilding>> tileBuilding in _tileBuildings)
		{
			for (int i = 0; i < tileBuilding.Value.Count; i++)
			{
				ActiveBuilding activeBuilding2 = tileBuilding.Value[i];
				if (!activeBuilding2.isComplete && activeBuilding2.constructionPlanId == constructionPlanId)
				{
					activeBuilding = activeBuilding2;
					break;
				}
			}
			if (activeBuilding != null)
			{
				break;
			}
		}
		if (activeBuilding == null)
		{
			// 施工记录缺失不能伪造完工；旧档中的孤儿计划会明确失败。
			return -1f;
		}
		_ = activeBuilding.remainingDays;
		activeBuilding.remainingDays = Mathf.Max(0, activeBuilding.remainingDays - Mathf.RoundToInt(deltaDays));
		if (activeBuilding.builderCharacterId >= 0 && activeBuilding.innovationId >= 0)
		{
			float amount = Mathf.Max(0.1f, deltaDays);
			_events?.Publish(new PracticeRecordedEvent(activeBuilding.builderCharacterId, activeBuilding.innovationId, amount));
		}
		if ((float)activeBuilding.remainingDays <= 0f)
		{
			if (!OnBuildingComplete(activeBuilding))
			{
				RemoveActiveBuilding(activeBuilding);
				return -1f;
			}
			activeBuilding.isComplete = true;
		}
		return 1f - (float)activeBuilding.remainingDays / Mathf.Max(1f, (float)activeBuilding.constructionDays);
	}

	private void AdvanceBuildingOneDay(ActiveBuilding building)
	{
		building.remainingDays = Mathf.Max(0, building.remainingDays - 1);
		if (building.builderCharacterId >= 0 && building.innovationId >= 0)
			_events?.Publish(new PracticeRecordedEvent(building.builderCharacterId, building.innovationId, 1f));
		if ((float)building.remainingDays <= 0f)
		{
			if (!OnBuildingComplete(building)) RemoveActiveBuilding(building);
			else building.isComplete = true;
		}
	}

	private bool OnBuildingComplete(ActiveBuilding building)
	{
		if (!_buildingDefs.TryGetValue(building.buildingId, out BuildingDef def)) return false;
		if (def.storageKind != StorageKind.None && _world != null && !CompleteStorageEntity(building, def))
		{
			Debug.LogWarning((object)$"[Building] {def.buildingName} 完工失败：真实聚落建筑／设施承载不可用，地块 {building.tileIndex}");
			return false;
		}
		if (building.upgradeFromBuildingId > 0
			&& _buildingDefs.TryGetValue(building.upgradeFromBuildingId, out BuildingDef previous))
			ApplyBuildingEffects(building.tileIndex, previous, apply: false);
		int category = (int)def.category;
		if (_tiles[building.tileIndex].buildingLevels[category] < def.tier)
			_tiles[building.tileIndex].buildingLevels[category] = def.tier;
		ApplyBuildingEffects(building.tileIndex, def, apply: true);
		if (def.storageKind != StorageKind.None) _world?.GetEconomyManager()?.UpdateStorageCapacities();
		if (def.category == BuildingCategory.Agriculture)
			_world?.GetEconomyManager()?.InvalidateCropYieldCache();
		Debug.Log((object)$"[Building] {def.buildingName} 建造完成，地块 {building.tileIndex}");
		return true;
	}

	private bool CompleteStorageEntity(ActiveBuilding building, BuildingDef def)
	{
		SettlementData settlement = FindSettlementAtTile(building.tileIndex);
		if (settlement == null || settlement.IsRuined) return false;
		if (building.upgradeFromBuildingId > 0)
		{
			SettlementBlock target = settlement.FindBlock(building.upgradeTargetBlockId);
			if (target == null || target.buildingDefId != building.upgradeFromBuildingId
				|| !IsActiveWarehouseFacility(settlement, target)) return false;
			target.buildingDefId = def.buildingId;
			target.level = Mathf.Max(1, def.tier);
			target.displayName = def.buildingName;
			building.completedBlockId = target.blockId;
			return true;
		}

		WorldRuleSettings rules = WorldRuleSettings.NormalizeOrDefault(_world.WorldRules);
		SettlementBlock block = SettlementStructureCapacity.AddBlock(settlement, SettlementBlockKind.Warehouse,
			null, rules, out string reason);
		if (block == null)
		{
			Debug.LogWarning((object)$"[Building] 仓储建筑节点创建失败：{reason}");
			return false;
		}
		block.buildingDefId = def.buildingId;
		block.level = Mathf.Max(1, def.tier);
		block.displayName = def.buildingName;
		block.builderCharacterId = building.builderCharacterId;
		FacilityData facility = SettlementStructureCapacity.AddFacility(settlement, settlement,
			FacilityType.Warehouse, block.blockId, string.Empty, rules, out reason);
		if (facility == null)
		{
			settlement.blocks.Remove(block);
			Debug.LogWarning((object)$"[Building] 仓储设施创建失败，已回滚建筑节点：{reason}");
			return false;
		}
		building.completedBlockId = block.blockId;
		return true;
	}

	private void RemoveActiveBuilding(ActiveBuilding building)
	{
		if (building == null) return;
		foreach (KeyValuePair<int, List<ActiveBuilding>> pair in _tileBuildings)
		{
			if (pair.Value.Remove(building)) return;
		}
	}

	private void ApplyBuildingEffects(int tileIndex, BuildingDef def, bool apply)
	{
		// 仓储的真实效果是分类容量；粮仓不再凭空增加肥力，货栈／金库也不套用市场发展或行政秩序加成。
		if (def.storageKind != StorageKind.None) return;
		ref TileData reference = ref _tiles[tileIndex];
		float num = (apply ? 1f : (-1f));
		switch (def.category)
		{
		case BuildingCategory.Agriculture:
			reference.fertility = Mathf.Clamp(reference.fertility + (float)def.tier * 0.05f * num, 0f, 1f);
			break;
		case BuildingCategory.Road:
			reference.roadLevel = (GameEnums.RoadLevel)Mathf.Min(3, (int)(reference.roadLevel + (apply ? 1 : (-1))));
			break;
		case BuildingCategory.Defense:
			reference.stability = Mathf.Clamp(reference.stability + (float)def.tier * 2f * num, 0f, 100f);
			break;
		case BuildingCategory.Market:
			reference.development = Mathf.Clamp(reference.development + (float)def.tier * 0.02f * num, 0f, 1f);
			break;
		case BuildingCategory.Admin:
			reference.order = Mathf.Clamp(reference.order + (float)def.tier * 3f * num, 0f, 100f);
			break;
		case BuildingCategory.Craft:
			break;
		}
	}

	public bool DemolishBuilding(int tileIndex, int buildingId)
	{
		if (!_tileBuildings.TryGetValue(tileIndex, out List<ActiveBuilding> buildings)) return false;
		ActiveBuilding active = buildings.Find(b => b.buildingId == buildingId);
		if (active == null) return false;
		if (active.isComplete && _buildingDefs.TryGetValue(buildingId, out BuildingDef def))
		{
			if (def.storageKind != StorageKind.None && _world != null
				&& !RemoveStorageEntity(active)) return false;
			ApplyBuildingEffects(tileIndex, def, apply: false);
		}
		buildings.Remove(active);
		if (active.isComplete && _buildingDefs.TryGetValue(buildingId, out BuildingDef completed))
		{
			RecalculateBuildingLevel(tileIndex, (int)completed.category);
			if (completed.storageKind != StorageKind.None)
				_world?.GetEconomyManager()?.UpdateStorageCapacities();
			if (completed.category == BuildingCategory.Agriculture)
				_world?.GetEconomyManager()?.InvalidateCropYieldCache();
		}
		return true;
	}

	private void RecalculateBuildingLevel(int tileIndex, int category)
	{
		if (tileIndex < 0 || tileIndex >= _tiles.Length || category < 0) return;
		int[] levels = _tiles[tileIndex].buildingLevels;
		if (levels == null || category >= levels.Length) return;
		int highest = 0;
		if (_tileBuildings.TryGetValue(tileIndex, out List<ActiveBuilding> remaining))
		{
			foreach (ActiveBuilding candidate in remaining)
			{
				if (candidate == null || !candidate.isComplete
					|| !_buildingDefs.TryGetValue(candidate.buildingId, out BuildingDef def)
					|| (int)def.category != category) continue;
				if (def.storageKind != StorageKind.None && _world != null)
				{
					SettlementData settlement = FindSettlementAtTile(tileIndex);
					string blockId = !string.IsNullOrEmpty(candidate.completedBlockId)
						? candidate.completedBlockId : candidate.upgradeTargetBlockId;
					SettlementBlock host = settlement?.FindBlock(blockId);
					// 升级前置记录仍保留用于身份保护，但不能让已拆除实体的旧等级复活。
					if (host == null || host.buildingDefId != candidate.buildingId
						|| !IsActiveWarehouseFacility(settlement, host)) continue;
				}
				highest = Mathf.Max(highest, def.tier);
			}
		}
		levels[category] = highest;
	}

	private bool RemoveStorageEntity(ActiveBuilding active)
	{
		SettlementData settlement = FindSettlementAtTile(active.tileIndex);
		string blockId = !string.IsNullOrEmpty(active.completedBlockId)
			? active.completedBlockId : active.upgradeTargetBlockId;
		SettlementBlock block = settlement?.FindBlock(blockId);
		// 升级会保留 blockId；旧前置施工记录不得凭同一节点 id 拆除当前新建筑。
		if (settlement == null || block == null || block.kind != SettlementBlockKind.Warehouse
			|| block.buildingDefId != active.buildingId) return false;
		if (settlement.facilities != null)
			settlement.facilities.RemoveAll(f => f != null && f.facilityType == FacilityType.Warehouse
				&& string.Equals(f.hostBlockId, block.blockId, StringComparison.Ordinal));
		return RemoveBlockReference(settlement.blocks, block);
	}

	private static bool RemoveBlockReference(List<SettlementBlock> blocks, SettlementBlock target)
	{
		if (blocks == null || target == null) return false;
		if (blocks.Remove(target)) return true;
		for (int i = 0; i < blocks.Count; i++)
			if (blocks[i] != null && RemoveBlockReference(blocks[i].children, target)) return true;
		return false;
	}

	public List<ActiveBuilding> CaptureBuildings()
	{
		List<ActiveBuilding> result = new List<ActiveBuilding>();
		foreach (KeyValuePair<int, List<ActiveBuilding>> pair in _tileBuildings)
			for (int i = 0; i < pair.Value.Count; i++)
				if (pair.Value[i] != null) result.Add(pair.Value[i]);
		return result;
	}

	public void RestoreBuildings(IEnumerable<ActiveBuilding> saved)
	{
		_tileBuildings.Clear();
		if (saved == null || _tiles == null) return;
		foreach (ActiveBuilding active in saved)
		{
			if (active == null || active.tileIndex < 0 || active.tileIndex >= _tiles.Length) continue;
			if (!_tileBuildings.TryGetValue(active.tileIndex, out List<ActiveBuilding> buildings))
			{
				buildings = new List<ActiveBuilding>();
				_tileBuildings[active.tileIndex] = buildings;
			}
			buildings.Add(active);
		}
	}

	public BuildingDef? GetBuildingDef(int id)
	{
		if (!_buildingDefs.TryGetValue(id, out var value))
		{
			return null;
		}
		return value;
	}

	public List<ActiveBuilding> GetBuildingsAtTile(int tileIndex)
	{
		if (!_tileBuildings.TryGetValue(tileIndex, out var value))
		{
			return new List<ActiveBuilding>();
		}
		return value;
	}

	public IReadOnlyDictionary<int, BuildingDef> GetAllBuildingDefs()
	{
		return _buildingDefs;
	}
}
}
