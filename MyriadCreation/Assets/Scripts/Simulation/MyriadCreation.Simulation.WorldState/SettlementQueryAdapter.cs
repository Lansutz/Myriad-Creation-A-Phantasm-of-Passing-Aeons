using System;
using System.Collections.Generic;
using MyriadCreation.Core.Contracts;
using MyriadCreation.Core.Data;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.World.Settlement;

namespace MyriadCreation.Simulation.WorldState
{
/// <summary>
/// UI 4b 第一批：ISettlementQuery 的 Simulation host 适配器。
/// SettlementData 在 World.Settlement；本适配器只把它/GameWorld 转成 Core DTO，空世界/越界安全。
/// </summary>
public sealed class SettlementQueryAdapter : ISettlementQuery
{
	private const string FacilityPrefix = "facility:";
	private readonly GameWorld _world;

	public SettlementQueryAdapter(GameWorld world)
	{
		_world = world;
	}

	public SettlementSnapshotDto GetSettlement(int anchorId)
	{
		if (_world?.settlements == null
			|| !_world.settlements.TryGetValue(anchorId, out SettlementData settlement)
			|| settlement == null)
		{
			return null;
		}
		return ToDto(settlement);
	}

	public IReadOnlyList<SettlementBlockRowDto> GetSettlementBlocks(int anchorId)
	{
		List<SettlementBlockRowDto> list = new List<SettlementBlockRowDto>();
		if (_world?.settlements == null
			|| !_world.settlements.TryGetValue(anchorId, out SettlementData settlement)
			|| settlement?.blocks == null)
		{
			return list;
		}
		foreach (SettlementBlock block in settlement.blocks)
		{
			if (block == null) continue;
			list.Add(new SettlementBlockRowDto
			{
				blockId = block.blockId ?? "",
				areaRatio = block.areaRatio,
				districtType = (int)block.districtType,
				kind = (int)block.kind,
				isWall = block.kind == SettlementBlockKind.Wall,
				wallLayerCount = block.wallLayerCount,
				enabled = block.enabled
			});
		}
		return list;
	}

	public IReadOnlyList<SettlementDistrictRowDto> GetSettlementDistricts(int anchorId)
	{
		var rows = new List<SettlementDistrictRowDto>();
		if (!TryGetSettlement(anchorId, out SettlementData settlement))
		{
			return rows;
		}

		var matchedBlocks = new HashSet<SettlementBlock>();
		if (settlement.districts != null)
		{
			for (int i = 0; i < settlement.districts.Count; i++)
			{
				CityDistrict district = settlement.districts[i];
				if (district == null)
				{
					continue;
				}
				SettlementBlock block = FindUnusedDistrictBlock(settlement, district.districtType, matchedBlocks);
				string id = block != null && !string.IsNullOrEmpty(block.blockId)
					? block.blockId
					: "district:" + i.ToString() + ":" + ((int)district.districtType).ToString();
				if (block != null)
				{
					matchedBlocks.Add(block);
				}
				rows.Add(new SettlementDistrictRowDto
				{
					districtId = id,
					districtName = !string.IsNullOrEmpty(district.districtName)
						? district.districtName
						: DistrictTypeLabel(district.districtType),
					districtType = (int)district.districtType,
					development = district.development
				});
			}
		}

		if (settlement.blocks != null)
		{
			foreach (SettlementBlock block in settlement.blocks)
			{
				if (block == null || block.kind != SettlementBlockKind.District
					|| matchedBlocks.Contains(block) || string.IsNullOrEmpty(block.blockId))
				{
					continue;
				}
				rows.Add(new SettlementDistrictRowDto
				{
					districtId = block.blockId,
					districtName = !string.IsNullOrEmpty(block.displayName)
						? block.displayName
						: DistrictTypeLabel(block.districtType),
					districtType = (int)block.districtType,
					development = block.development
				});
			}
		}

		if (rows.Count == 0 || HasCommonStructures(settlement))
		{
			rows.Add(new SettlementDistrictRowDto
			{
				districtId = SettlementDistrictRowDto.CommonDistrictId,
				districtName = rows.Count == 0 ? "聚落设施" : "聚落公共设施",
				districtType = (int)CityDistrictType.None,
				isCommon = true
			});
		}
		return rows;
	}

	public IReadOnlyList<SettlementStructureRowDto> GetSettlementStructures(int anchorId, string districtId)
	{
		var rows = new List<SettlementStructureRowDto>();
		if (!TryGetSettlement(anchorId, out SettlementData settlement) || string.IsNullOrEmpty(districtId))
		{
			return rows;
		}

		var blocks = new List<SettlementBlock>();
		bool common = districtId == SettlementDistrictRowDto.CommonDistrictId;
		if (common)
		{
			if (settlement.blocks != null)
			{
				foreach (SettlementBlock block in settlement.blocks)
				{
					if (block != null && block.kind != SettlementBlockKind.District)
					{
						CollectBlockTree(block, blocks);
					}
				}
			}
		}
		else
		{
			SettlementBlock district = FindDistrictBlockById(settlement, districtId);
			if (district?.children != null)
			{
				foreach (SettlementBlock child in district.children)
				{
					if (child != null)
					{
						CollectBlockTree(child, blocks);
					}
				}
			}
		}

		Dictionary<string, int> occupantCounts = CountOccupantsByBlock(anchorId);
		foreach (SettlementBlock block in blocks)
		{
			if (block == null || block.kind == SettlementBlockKind.District
				|| string.IsNullOrEmpty(block.blockId))
			{
				continue;
			}
			occupantCounts.TryGetValue(block.blockId, out int count);
			OrganizationData organization = FindOrganizationForBlock(settlement, block.blockId);
			rows.Add(new SettlementStructureRowDto
			{
				structureId = block.blockId,
				districtId = districtId,
				displayName = BlockDisplayName(block),
				kindLabel = BlockKindLabel(block.kind),
				statusLabel = block.enabled ? "" : "停用",
				enabled = block.enabled,
				supportsOccupants = block.containmentKind != ContainmentKind.None || count > 0,
				occupantCount = count,
				containmentCapacity = block.containmentCapacity,
				organizationName = organization?.displayName ?? "",
				organizationIsActive = organization?.isActive == true
			});
		}

		if (settlement.facilities != null)
		{
			foreach (FacilityData facility in settlement.facilities)
			{
				if (facility == null || string.IsNullOrEmpty(facility.facilityId))
				{
					continue;
				}
				// 有宿主建筑的设施由建筑行代表，避免公共区出现两份同一实体。
				if (!string.IsNullOrEmpty(facility.hostBlockId)
					&& settlement.FindBlock(facility.hostBlockId) != null) continue;
				// 独立旧式设施按其 districtBlockId 归入区划；无区划的进入公共区。
				if (common ? !string.IsNullOrEmpty(facility.districtBlockId)
					: !string.Equals(facility.districtBlockId, districtId, StringComparison.Ordinal)) continue;
				OrganizationData organization = FindOrganizationForFacility(settlement, facility.facilityId);
				rows.Add(new SettlementStructureRowDto
				{
					structureId = FacilityPrefix + facility.facilityId,
					districtId = districtId,
					displayName = FacilityTypeLabel(facility.facilityType),
					kindLabel = "设施",
					statusLabel = FacilityStatusLabel(facility),
					isFacility = true,
					enabled = facility.constructionState != ConstructionState.Ruined
						&& facility.damageState != FacilityDamageState.Destroyed,
					supportsOccupants = false,
					containmentCapacity = 0,
					organizationName = organization?.displayName ?? "",
					organizationIsActive = organization?.isActive == true
				});
			}
		}
		rows.Sort(CompareStructures);
		return rows;
	}

	public SettlementStructureOccupantsDto GetSettlementStructureOccupants(
		int anchorId, string structureId, int maxRows)
	{
		if (!TryGetSettlement(anchorId, out SettlementData settlement) || string.IsNullOrEmpty(structureId))
		{
			return null;
		}
		if (structureId.StartsWith(FacilityPrefix, StringComparison.Ordinal))
		{
			FacilityData facility = FindFacility(settlement, structureId.Substring(FacilityPrefix.Length));
			OrganizationData organization = facility == null
				? null : FindOrganizationForFacility(settlement, facility.facilityId);
			return facility == null ? null : new SettlementStructureOccupantsDto
			{
				structureId = structureId,
				displayName = FacilityTypeLabel(facility.facilityType),
				supportsOccupants = false,
				organizationName = organization?.displayName ?? "",
				organizationIsActive = organization?.isActive == true
			};
		}

		SettlementBlock block = FindBlockById(settlement, structureId);
		if (block == null)
		{
			return null;
		}
		OrganizationData organization = FindOrganizationForBlock(settlement, block.blockId);
		var result = new SettlementStructureOccupantsDto
		{
			structureId = structureId,
			displayName = BlockDisplayName(block),
			supportsOccupants = block.containmentKind != ContainmentKind.None,
			organizationName = organization?.displayName ?? "",
			organizationIsActive = organization?.isActive == true
		};
		CharacterManager manager = _world.GetCharacterManager();
		if (manager == null)
		{
			return result;
		}

		var occupants = new List<CharacterData>();
		foreach (CharacterData character in manager.GetAllCharacters().Values)
		{
			if (character != null && character.isAlive
				&& character.currentSettlementAnchorId == anchorId
				&& string.Equals(character.currentBlockId, structureId, StringComparison.Ordinal))
			{
				occupants.Add(character);
			}
		}
		occupants.Sort((a, b) => a.characterId.CompareTo(b.characterId));
		result.totalCount = occupants.Count;
		result.supportsOccupants |= result.totalCount > 0;
		int rowCount = Math.Min(Math.Max(0, maxRows), occupants.Count);
		var characterQuery = new CharacterQueryAdapter(_world);
		for (int i = 0; i < rowCount; i++)
		{
			CharacterRowDto dto = characterQuery.GetCharacter(occupants[i].characterId);
			if (dto != null)
			{
				result.characters.Add(dto);
			}
		}
		return result;
	}

	public IReadOnlyList<SettlementSnapshotDto> GetSettlementsInRealm(int realmId)
	{
		List<SettlementSnapshotDto> list = new List<SettlementSnapshotDto>();
		if (_world?.settlements != null)
		{
			foreach (SettlementData settlement in _world.settlements.Values)
			{
				if (settlement == null)
				{
					continue;
				}
				SettlementSnapshotDto dto = ToDto(settlement);
				if (dto != null && dto.realmId == realmId)
				{
					list.Add(dto);
				}
			}
		}
		list.Sort((a, b) => a.anchorId.CompareTo(b.anchorId));
		return list;
	}

	public IReadOnlyList<SettlementSnapshotDto> GetSettlementsNearTile(int tileIndex, int radius)
	{
		List<SettlementSnapshotDto> list = new List<SettlementSnapshotDto>();
		if (_world?.settlements == null || _world.mapWidth <= 0 || _world.mapHeight <= 0
			|| tileIndex < 0 || tileIndex >= _world.mapWidth * _world.mapHeight || radius < 0)
		{
			return list;
		}
		int tx = tileIndex % _world.mapWidth;
		int ty = tileIndex / _world.mapWidth;
		foreach (SettlementData settlement in _world.settlements.Values)
		{
			if (settlement == null)
			{
				continue;
			}
			int settlementTile = settlement.tileIndex;
			if (settlementTile < 0 || settlementTile >= _world.mapWidth * _world.mapHeight)
			{
				continue;
			}
			int sx = settlementTile % _world.mapWidth;
			int sy = settlementTile / _world.mapWidth;
			if (Math.Abs(sx - tx) + Math.Abs(sy - ty) <= radius)
			{
				list.Add(ToDto(settlement));
			}
		}
		list.Sort((a, b) => a.anchorId.CompareTo(b.anchorId));
		return list;
	}

	private bool TryGetSettlement(int anchorId, out SettlementData settlement)
	{
		settlement = null;
		return _world?.settlements != null
			&& _world.settlements.TryGetValue(anchorId, out settlement)
			&& settlement != null;
	}

	private static SettlementBlock FindUnusedDistrictBlock(
		SettlementData settlement, CityDistrictType type, HashSet<SettlementBlock> used)
	{
		if (settlement.blocks == null)
		{
			return null;
		}
		foreach (SettlementBlock block in settlement.blocks)
		{
			if (block != null && block.kind == SettlementBlockKind.District
				&& block.districtType == type && !used.Contains(block))
			{
				return block;
			}
		}
		return null;
	}

	private static SettlementBlock FindDistrictBlockById(SettlementData settlement, string districtId)
	{
		if (settlement.blocks == null)
		{
			return null;
		}
		foreach (SettlementBlock block in settlement.blocks)
		{
			if (block != null && block.kind == SettlementBlockKind.District
				&& string.Equals(block.blockId, districtId, StringComparison.Ordinal))
			{
				return block;
			}
		}
		return null;
	}

	private static bool HasCommonStructures(SettlementData settlement)
	{
		if (settlement.blocks != null)
		{
			foreach (SettlementBlock block in settlement.blocks)
			{
				if (block != null && block.kind != SettlementBlockKind.District
					&& !string.IsNullOrEmpty(block.blockId))
				{
					return true;
				}
			}
		}
		if (settlement.facilities != null)
		{
			foreach (FacilityData facility in settlement.facilities)
			{
				if (facility != null && !string.IsNullOrEmpty(facility.facilityId))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static void CollectBlockTree(SettlementBlock root, List<SettlementBlock> output)
	{
		var pending = new Stack<SettlementBlock>();
		var visited = new HashSet<SettlementBlock>();
		pending.Push(root);
		while (pending.Count > 0)
		{
			SettlementBlock block = pending.Pop();
			if (block == null || !visited.Add(block))
			{
				continue;
			}
			output.Add(block);
			if (block.children == null)
			{
				continue;
			}
			for (int i = block.children.Count - 1; i >= 0; i--)
			{
				pending.Push(block.children[i]);
			}
		}
	}

	private Dictionary<string, int> CountOccupantsByBlock(int anchorId)
	{
		var counts = new Dictionary<string, int>(StringComparer.Ordinal);
		CharacterManager manager = _world?.GetCharacterManager();
		var characters = manager?.GetAllCharacters();
		if (characters == null)
		{
			return counts;
		}
		foreach (CharacterData character in characters.Values)
		{
			if (character == null || !character.isAlive
				|| character.currentSettlementAnchorId != anchorId
				|| string.IsNullOrEmpty(character.currentBlockId))
			{
				continue;
			}
			counts.TryGetValue(character.currentBlockId, out int count);
			counts[character.currentBlockId] = count + 1;
		}
		return counts;
	}

	private static SettlementBlock FindBlockById(SettlementData settlement, string blockId)
	{
		if (settlement.blocks == null)
		{
			return null;
		}
		var all = new List<SettlementBlock>();
		foreach (SettlementBlock root in settlement.blocks)
		{
			if (root != null)
			{
				CollectBlockTree(root, all);
			}
		}
		foreach (SettlementBlock block in all)
		{
			if (block.kind != SettlementBlockKind.District
				&& string.Equals(block.blockId, blockId, StringComparison.Ordinal))
			{
				return block;
			}
		}
		return null;
	}

	private OrganizationData FindOrganizationForBlock(SettlementData settlement, string blockId)
	{
		if (_world?.Organizations == null || settlement == null || string.IsNullOrEmpty(blockId)) return null;
		foreach (OrganizationData organization in _world.Organizations)
		{
			if (organization != null
				&& string.Equals(organization.settlementSiteId, settlement.siteId, StringComparison.Ordinal)
				&& string.Equals(organization.hostBlockId, blockId, StringComparison.Ordinal)) return organization;
		}
		return null;
	}

	private OrganizationData FindOrganizationForFacility(SettlementData settlement, string facilityId)
	{
		if (_world?.Organizations == null || settlement == null || string.IsNullOrEmpty(facilityId)) return null;
		foreach (OrganizationData organization in _world.Organizations)
		{
			if (organization != null
				&& string.Equals(organization.settlementSiteId, settlement.siteId, StringComparison.Ordinal)
				&& string.Equals(organization.hostFacilityId, facilityId, StringComparison.Ordinal)) return organization;
		}
		return null;
	}

	private static FacilityData FindFacility(SettlementData settlement, string facilityId)
	{
		if (settlement.facilities == null)
		{
			return null;
		}
		foreach (FacilityData facility in settlement.facilities)
		{
			if (facility != null && string.Equals(facility.facilityId, facilityId, StringComparison.Ordinal))
			{
				return facility;
			}
		}
		return null;
	}

	private static int CompareStructures(SettlementStructureRowDto a, SettlementStructureRowDto b)
	{
		int byName = string.CompareOrdinal(a.displayName, b.displayName);
		return byName != 0 ? byName : string.CompareOrdinal(a.structureId, b.structureId);
	}

	private static string BlockDisplayName(SettlementBlock block)
	{
		return !string.IsNullOrEmpty(block.displayName) ? block.displayName : BlockKindLabel(block.kind);
	}

	private static string BlockKindLabel(SettlementBlockKind kind)
	{
		switch (kind)
		{
			case SettlementBlockKind.District: return "区划";
			case SettlementBlockKind.Market: return "市场";
			case SettlementBlockKind.Warehouse: return "仓库";
			case SettlementBlockKind.Workshop: return "工坊";
			case SettlementBlockKind.Wall: return "城墙";
			case SettlementBlockKind.RoadNetwork: return "道路";
			case SettlementBlockKind.Port: return "港口";
			case SettlementBlockKind.Temple: return "神庙";
			case SettlementBlockKind.University: return "学府";
			case SettlementBlockKind.Barracks: return "军营";
			case SettlementBlockKind.Field: return "田地";
			case SettlementBlockKind.Mine: return "矿场";
			case SettlementBlockKind.Waterworks: return "水利设施";
			case SettlementBlockKind.Palace: return "府邸";
			case SettlementBlockKind.Administration: return "行政建筑";
			case SettlementBlockKind.Building: return "建筑";
			case SettlementBlockKind.GuildHall: return "行会馆";
			case SettlementBlockKind.Farm: return "农场";
			case SettlementBlockKind.Manor: return "庄园";
			default: return "其他设施";
		}
	}

	private static string DistrictTypeLabel(CityDistrictType type)
	{
		switch (type)
		{
			case CityDistrictType.Commercial: return "商业区";
			case CityDistrictType.Artisanal: return "手工业区";
			case CityDistrictType.Military: return "军事区";
			case CityDistrictType.Noble: return "贵族区";
			case CityDistrictType.Administrative: return "行政区";
			case CityDistrictType.Religious: return "宗教区";
			case CityDistrictType.Port: return "港区";
			case CityDistrictType.Slum: return "平民区";
			case CityDistrictType.Cultural: return "文化区";
			case CityDistrictType.Agricultural: return "农业区";
			default: return "区划";
		}
	}

	private static string FacilityTypeLabel(FacilityType type)
	{
		switch (type)
		{
			case FacilityType.Wall: return "墙体设施";
			case FacilityType.Gate: return "门";
			case FacilityType.Trench: return "壕沟";
			case FacilityType.Palisade: return "栅栏";
			case FacilityType.Earthwork: return "土工设施";
			case FacilityType.AssociationHall: return "组织会所";
			case FacilityType.GuildHall: return "行会馆";
			case FacilityType.Farm: return "农场";
			case FacilityType.Manor: return "庄园";
			case FacilityType.Warehouse: return "仓储设施";
			default: return "其他设施";
		}
	}

	private static string FacilityStatusLabel(FacilityData facility)
	{
		string construction;
		switch (facility.constructionState)
		{
			case ConstructionState.Planned: construction = "规划中"; break;
			case ConstructionState.UnderConstruction: construction = "施工中"; break;
			case ConstructionState.Complete: construction = "已完工"; break;
			default: construction = "已毁"; break;
		}
		switch (facility.damageState)
		{
			case FacilityDamageState.Damaged: return construction + " · 受损";
			case FacilityDamageState.Disabled: return construction + " · 失效";
			case FacilityDamageState.Destroyed: return construction + " · 已摧毁";
			default: return construction;
		}
	}

	private SettlementSnapshotDto ToDto(SettlementData settlement)
	{
		int tileIndex = settlement.tileIndex;
		int realmId = -1;
		int cultureId = -1;
		int faithId = -1;
		if (_world?.tiles != null && tileIndex >= 0 && tileIndex < _world.tiles.Length)
		{
			TileData tile = _world.tiles[tileIndex];
			realmId = tile.ownerRealmId;
			GetDominantCultureFaith(tile, out cultureId, out faithId);
		}

		// 地块人口构成缺失时，回退政权主文化/国教；仍无则 -1。
		if ((cultureId < 0 || faithId < 0) && realmId >= 0 && _world?.realms != null
			&& _world.realms.TryGetValue(realmId, out RealmData realm) && realm != null)
		{
			if (cultureId < 0) cultureId = realm.primaryCultureId;
			if (faithId < 0) faithId = realm.stateReligionId;
		}

		return new SettlementSnapshotDto
		{
			anchorId = settlement.anchorId,
			settlementName = settlement.settlementName ?? "",
			tileIndex = tileIndex,
			population = settlement.population,
			wealth = settlement.wealth,
			garrison = settlement.garrison,
			garrisonQuality = settlement.garrisonQuality,
			garrisonQuantity = settlement.garrisonQuantity,
			constructionTier = settlement.constructionTier,
			siteMode = (int)settlement.siteMode,
			settlementForm = (int)settlement.settlementForm,
			settlementLevel = (int)settlement.settlementLevel,
			isCapital = settlement.isCapital,
			isPort = settlement.isPort,
			isRuined = settlement.IsRuined,
			majorityCultureId = cultureId,
			stateReligionId = faithId,
			realmId = realmId
		};
	}

	private static void GetDominantCultureFaith(TileData tile, out int cultureId, out int faithId)
	{
		cultureId = -1;
		faithId = -1;
		if (tile.populationBlocks == null)
		{
			return;
		}
		Dictionary<int, float> cultureCounts = new Dictionary<int, float>();
		Dictionary<int, float> faithCounts = new Dictionary<int, float>();
		foreach (PopulationBlock block in tile.populationBlocks)
		{
			if (block.cultureId >= 0)
			{
				cultureCounts.TryGetValue(block.cultureId, out float c);
				cultureCounts[block.cultureId] = c + block.count;
			}
			if (block.faithId >= 0)
			{
				faithCounts.TryGetValue(block.faithId, out float f);
				faithCounts[block.faithId] = f + block.count;
			}
		}
		cultureId = GetTopId(cultureCounts);
		faithId = GetTopId(faithCounts);
	}

	private static int GetTopId(Dictionary<int, float> counts)
	{
		int topId = -1;
		float topCount = 0f;
		foreach (var pair in counts)
		{
			if (topId < 0 || pair.Value > topCount)
			{
				topId = pair.Key;
				topCount = pair.Value;
			}
		}
		return topId;
	}
}
}
