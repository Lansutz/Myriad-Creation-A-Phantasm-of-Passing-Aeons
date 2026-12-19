using System.Collections.Generic;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Units;
using UnityEngine;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Simulation.LawHost;
using MyriadCreation.World.Settlement;

namespace MyriadCreation.Simulation.Systems
{
public class EconomyManager
{
	/// <summary>肉类货号（P3.2 狩猎产出；与 Goods.json 的 1 号对齐，不新建货号）。</summary>
	private const int MeatGoodsId = 1;

	/// <summary>鱼类货号（P4.3 捕鱼产出；与 Goods.json 的 2 号对齐）。</summary>
	private const int FishGoodsId = 2;

	private readonly TileData[] _tiles;

	// 农业单产缓存：气候/肥力变化缓慢，按 30 天滚动刷新，避免每 tick 对全表重算。
	private float[] _cropYieldCache;
	private float[] _cropTransportCache;
	private int _cropYieldCursor;
	private bool _cropYieldPrimed;

	private readonly Dictionary<int, TradeCenter> _tradeCenters;

	/// <summary>可食货号缓存（构造时按内容表建一次）；每格每日只遍历这几项，不扫全部货物。</summary>
	private readonly List<int> _edibleGoods = new List<int>();

	private readonly Dictionary<int, GoodsDef> _goodsDefs;

	private readonly List<Caravan> _caravans = new List<Caravan>();

	private readonly CurrencySystem _currency;

	private readonly TaxSystem _taxSystem;

	/// <summary>政权表：税率唯一真源是 `realm.taxSystem`，全局 `_taxSystem` 只作旧测试/缺省兜底。</summary>
	private readonly Dictionary<int, RealmData> _realms;

	private readonly Dictionary<int, SettlementData> _settlements;

	private readonly int _mapWidth;

	private int _nextCaravanId = 1;

	private int _storageUpdateDay = -1;

	private const float TemporaryFoodCapacity = 1000f;
	private const float TemporaryGoodsCapacity = 2000f;

	/// <summary>真实建筑定义查询；由 GameWorld 的 BuildingSystem 注入，不在 FacilityData 复制第二份容量。</summary>
	public IReadOnlyDictionary<int, BuildingDef> BuildingDefs { get; set; }

	/// <summary>真实完工建筑查询；农业不得用类别最高 tier 猜测具体农田或灌溉建筑。</summary>
	public BuildingSystem Buildings { get; set; }

	private sealed class StorageCapacityAccumulator
	{
		public float food;
		public float salt;
		public float goods;
		public float treasury;
		public bool hasRegionalFacility;
		public bool hasTreasuryFacility;
	}

	private const int FoodGoodsId = 0;

	private const int SaltGoodsId = 3;

	private const float PersonFoodPerDay = 0.01f;

	private const float SaltPerPersonPerDay = 0.002f;

	private const float CargoEpsilon = 0.001f;

	/// <summary>同时存在的商队上限；达到上限后不再发车（滞留商队占满后贸易不应继续无界发车）。</summary>
	private const int MaxActiveCaravans = 20;

	/// <summary>铸币只补足基础支付需求，不把全部金属储备自动抽空。</summary>
	private const float CoinageTreasuryTarget = 100f;

	/// <summary>每个经济日步最多投入的金属单位数；批量天数与商队一样仍按 tick 近似。</summary>
	private const float MaxCoinageMetalPerStep = 10f;

	/// <summary>商队到达后连续多少天仍有货入不了库就退役并处置货物，避免容量不释放导致贸易永久停摆。</summary>
	private const int CaravanStuckRetireDays = 5;

	/// <summary>
	/// 发车前的目的地余量门槛：目的地可用容量低于计划发货量的 10%（或不足 1）就跳过该路线，
	/// 避免"发车 → 5 天滞留退役 → 货物退回"的周期空转，也不占用商队名额。
	/// </summary>
	private const float DispatchDestinationCapacityRatio = 0.1f;

	private const float DispatchDestinationMinCapacity = 1f;

	/// <summary>自动生成贸易路线的总上限；避免全图区域两两相连。</summary>
	private const int MaxTradeRoutes = 512;

	private int _tradeRouteCursor;

	/// <summary>目的地容量不足导致跳发车的 Warn 节流间隔（按 InitiateTrades 调用次数≈天数计）。</summary>
	private const int TradeCapacityWarnInterval = 30;

	/// <summary>
	/// 缺粮口径选择 (a)：人口惩罚归 GameWorld 的 Famine 事件（GameWorld.HandleFamine：人口 ×0.95、
	/// 满意度 −20、稳定度 −10），本系统只保留轻量的稳定度/秩序日罚，不再扣人口，避免同日双罚。
	/// 理由：EconomyManager 无法感知 Famine 事件是否已触发（其触发条件与本系统的缺粮判定同源），
	/// 方案 (b)"仅在未触发时施加"没有可靠的判定依据，故选 (a)。
	/// </summary>
	private const float FamineStabilityPenalty = 0.2f;

	private const float FamineOrderPenalty = 0.1f;

	/// <summary>商队 id → 到货后连续无法入库的天数（运行时状态，不入档）。</summary>
	private readonly Dictionary<int, int> _caravanStuckDays = new Dictionary<int, int>();

	/// <summary>InitiateTrades 的调用计数（≈已过天数），用于容量不足告警的节流。</summary>
	private int _tradeStepCount;

	private int _lastTradeCapacityWarnStep = -TradeCapacityWarnInterval;

	/// <summary>被节流抑制的容量不足跳发车次数，用于告警汇总。</summary>
	private int _suppressedTradeCapacitySkips;

	/// <summary>政权级社会实践池（由 GameWorld 注入）；为空时只结算经济、不记实践。</summary>
	public InnovationTree Innovations { get; set; }

	/// <summary>单位定义（船/车）；用于给水陆商队取真实载货与速度。</summary>
	public Dictionary<int, UnitDef> UnitDefs { get; set; }

	public EconomyManager(TileData[] tiles, Dictionary<int, TradeCenter> tradeCenters, Dictionary<int, GoodsDef> goodsDefs, CurrencySystem currency, TaxSystem taxSystem, Dictionary<int, RealmData> realms = null, int mapWidth = 128, Dictionary<int, SettlementData> settlements = null)
	{
		_tiles = tiles;
		_tradeCenters = tradeCenters;
		_goodsDefs = goodsDefs;
		RebuildEdibleGoods();
		_currency = currency;
		_taxSystem = taxSystem;
		_realms = realms;
		_mapWidth = mapWidth;
		_settlements = settlements;
	}

	public void UpdateStorageCapacities()
	{
		if (_tiles == null || _tradeCenters == null) return;
		Dictionary<int, StorageCapacityAccumulator> regions = new Dictionary<int, StorageCapacityAccumulator>();
		Dictionary<int, StorageCapacityAccumulator> realms = new Dictionary<int, StorageCapacityAccumulator>();
		CollectFacilityStorage(regions, realms);
		foreach (KeyValuePair<int, TradeCenter> pair in _tradeCenters)
		{
			TradeCenter center = pair.Value;
			if (center == null) continue;
			center.ConfigureEdibleGoods(_edibleGoods);
			regions.TryGetValue(center.regionId, out StorageCapacityAccumulator storage);
			if (center.useFacilityStorage || storage?.hasRegionalFacility == true)
			{
				center.useFacilityStorage = true;
				center.foodStorageCapacity = TemporaryFoodCapacity + (storage?.food ?? 0f);
				center.saltStorageCapacity = storage?.salt ?? 0f;
				center.goodsStorageCapacity = TemporaryGoodsCapacity + (storage?.goods ?? 0f);
				center.inventoryCapacity = center.foodStorageCapacity + center.saltStorageCapacity + center.goodsStorageCapacity;
				continue;
			}
			// 旧世界没有实体仓储时保留旧公式；出现第一座实体仓储后切换到分类容量，且不裁剪超装库存。
			int agricultureTier = 0;
			for (int i = 0; i < _tiles.Length; i++)
			{
				if (_tiles[i].regionId == center.regionId && _tiles[i].buildingLevels != null
					&& _tiles[i].buildingLevels.Length > 0)
					agricultureTier = Mathf.Max(agricultureTier, _tiles[i].buildingLevels[0]);
			}
			center.inventoryCapacity = 10000f * (1f + agricultureTier * 0.1f);
		}
		UpdateSettlementMarketCapacities();
		if (_realms == null) return;
		foreach (KeyValuePair<int, RealmData> pair in _realms)
		{
			if (pair.Value == null) continue;
			TreasuryVault vault = TreasuryLedger.NationalVault(pair.Value);
			if (vault == null) continue;
			// storageCapacity 只约束实物储备入库；抽象货币支付余额唯一真源仍是 realm.treasury。
			realms.TryGetValue(pair.Key, out StorageCapacityAccumulator storage);
			if (storage?.hasTreasuryFacility == true)
			{
				vault.useFacilityStorage = true;
				vault.storageCapacity = storage.treasury;
			}
			else if (vault.useFacilityStorage)
			{
				// 已切换的新模型在最后一座金库失效后容量归零，不回退成无限国库。
				vault.storageCapacity = 0f;
			}
		}
	}

	private void CollectFacilityStorage(Dictionary<int, StorageCapacityAccumulator> regions,
		Dictionary<int, StorageCapacityAccumulator> realms)
	{
		if (_settlements == null || BuildingDefs == null) return;
		foreach (SettlementData settlement in _settlements.Values)
		{
			if (settlement == null || settlement.IsRuined || settlement.facilities == null) continue;
			int tileIndex = settlement.tileIndex;
			if (tileIndex < 0 || tileIndex >= _tiles.Length) continue;
			int regionId = _tiles[tileIndex].regionId;
			int realmId = _tiles[tileIndex].ownerRealmId;
			for (int i = 0; i < settlement.facilities.Count; i++)
			{
				FacilityData facility = settlement.facilities[i];
				if (facility == null || facility.facilityType != FacilityType.Warehouse
					|| facility.constructionState != ConstructionState.Complete
					|| facility.damageState == FacilityDamageState.Disabled
					|| facility.damageState == FacilityDamageState.Destroyed) continue;
				SettlementBlock host = settlement.FindBlock(facility.hostBlockId);
				if (host == null || host.kind != SettlementBlockKind.Warehouse || !host.enabled
					|| !BuildingDefs.TryGetValue(host.buildingDefId, out BuildingDef def)
					|| def.storageKind == StorageKind.None || def.capacityPerTier <= 0f) continue;
				float capacity = def.capacityPerTier * Mathf.Max(1, host.level);
				if (def.storageKind == StorageKind.Treasury)
				{
					if (realmId < 0) continue;
					StorageCapacityAccumulator realmStorage = GetStorageAccumulator(realms, realmId);
					realmStorage.treasury += capacity;
					realmStorage.hasTreasuryFacility = true;
					continue;
				}
				StorageCapacityAccumulator regionStorage = GetStorageAccumulator(regions, regionId);
				switch (def.storageKind)
				{
					case StorageKind.Food: regionStorage.food += capacity; break;
					case StorageKind.Salt: regionStorage.salt += capacity; break;
					case StorageKind.Goods: regionStorage.goods += capacity; break;
					default: continue;
				}
				regionStorage.hasRegionalFacility = true;
			}
		}
	}

	private void UpdateSettlementMarketCapacities()
	{
		if (_settlements == null || BuildingDefs == null) return;
		foreach (SettlementData settlement in _settlements.Values)
		{
			if (settlement?.market == null) continue;
			// 只重算容量，不裁剪已有库存；本地实货库存不纳入国库金库。
			settlement.market.capacity = SettlementEconomy.GetWarehouseCapacity(
				settlement, ResolveSettlementStorageCapacity);
		}
	}

	/// <summary>按真实建筑定义提供聚落本地仓储容量；不增加 World 对 Simulation／Content 的依赖。</summary>
	public float ResolveSettlementStorageCapacity(SettlementBlock host)
	{
		if (host == null || BuildingDefs == null
			|| !BuildingDefs.TryGetValue(host.buildingDefId, out BuildingDef def)
			|| def.storageKind == StorageKind.None || def.storageKind == StorageKind.Treasury
			|| def.capacityPerTier <= 0f) return 0f;
		return def.capacityPerTier * Mathf.Max(1, host.level);
	}

	private static StorageCapacityAccumulator GetStorageAccumulator(
		Dictionary<int, StorageCapacityAccumulator> storages, int id)
	{
		if (!storages.TryGetValue(id, out StorageCapacityAccumulator storage))
		{
			storage = new StorageCapacityAccumulator();
			storages[id] = storage;
		}
		return storage;
	}

	/// <summary>国库不足时先以真实金银准备金发行纸币；锁定金属不可再被铸币或军需重复支出。</summary>
	public int ProcessPaperMoney(int absoluteDay = 0)
	{
		if (_realms == null || _goodsDefs == null
			|| !_goodsDefs.TryGetValue(CurrencySystem.GoldGoodsId, out GoodsDef goldDef)
			|| !_goodsDefs.TryGetValue(CurrencySystem.SilverGoodsId, out GoodsDef silverDef)) return 0;
		int issueOperations = 0;
		foreach (KeyValuePair<int, RealmData> pair in _realms)
		{
			RealmData realm = pair.Value;
			CurrencySystem currency = realm?.currencySystem;
			if (currency == null || currency.currentStage != GameEnums.CurrencyStage.PaperMoney) continue;
			float shortage = CoinageTreasuryTarget - RealmTreasury.Get(realm);
			if (shortage <= 0.0001f) continue;
			if (!currency.TryIssuePaperMoney(realm, shortage, goldDef, silverDef,
				out float faceValue, out _)) continue;
			issueOperations++;
			TreasuryLedger.Record(realm.realmId, absoluteDay, faceValue, "paper_issue");
		}
		return issueOperations;
	}

	/// <summary>
	/// 按实际支付需求把国家实物金库中的金属铸成货币。革新事件负责解锁阶段；
	/// 这里负责真实发行：vault 扣金属、treasury 增面值、流通量记账，三者必须同事务成功。
	/// </summary>
	public int ProcessCoinage(int absoluteDay = 0)
	{
		if (_realms == null || _goodsDefs == null) return 0;
		int mintOperations = 0;
		foreach (KeyValuePair<int, RealmData> pair in _realms)
		{
			RealmData realm = pair.Value;
			CurrencySystem currency = realm?.currencySystem;
			if (currency == null || currency.currentStage < GameEnums.CurrencyStage.MintedCoin) continue;
			float shortage = CoinageTreasuryTarget - RealmTreasury.Get(realm);
			if (shortage <= 0.0001f) continue;
			TreasuryVault vault = TreasuryLedger.NationalVault(realm);
			List<int> metalIds = new List<int>();
			foreach (KeyValuePair<int, GoodsDef> goods in _goodsDefs)
			{
				if (goods.Value.category == GameEnums.GoodsCategory.Metal
					&& goods.Value.baseValue > 0f && vault.Get(goods.Key) > 0.0001f)
				{
					metalIds.Add(goods.Key);
				}
			}
			// 同一实物预算优先补足支付需求：单位金属面值高者优先，goodsId 作为稳定次序。
			metalIds.Sort((a, b) =>
			{
				int byFaceValue = _goodsDefs[b].baseValue.CompareTo(_goodsDefs[a].baseValue);
				return byFaceValue != 0 ? byFaceValue : a.CompareTo(b);
			});
			float metalBudget = MaxCoinageMetalPerStep;
			foreach (int goodsId in metalIds)
			{
				shortage = CoinageTreasuryTarget - RealmTreasury.Get(realm);
				if (shortage <= 0.0001f || metalBudget <= 0.0001f) break;
				GoodsDef def = _goodsDefs[goodsId];
				float purity = Mathf.Max(0.1f, currency.coinPurity);
				float requiredMetal = shortage * purity / def.baseValue;
				float amount = Mathf.Min(requiredMetal, Mathf.Min(metalBudget, vault.Get(goodsId)));
				if (!currency.TryMintCoin(realm, goodsId, amount, def, out float faceValue, out _)) continue;
				metalBudget -= amount;
				mintOperations++;
				TreasuryLedger.Record(realm.realmId, absoluteDay, faceValue, "coinage");
			}
		}
		return mintOperations;
	}

	/// <summary>
	/// 经济日步。days 为该 tick 实际跨越的天数：长周期批处理时按天数缩放产粮/消费/损耗，
	/// 使一次调用等价于连续推进 days 天（贸易发车、商队移动与铸币仍按 tick 走，属已知近似）。
	/// </summary>
	public void DailyTick(int days = 1, int absoluteDay = 0)
	{
		float span = Mathf.Max(1, days);
		if (_storageUpdateDay < 0 || _storageUpdateDay >= 30)
		{
			UpdateStorageCapacities();
			_storageUpdateDay = 0;
		}
		else
		{
			_storageUpdateDay++;
		}
		ProduceResources(span);
		ProcessPaperMoney(absoluteDay);
		ProcessCoinage(absoluteDay);
		UpdateAllSupplyDemand();
		EnsureTradeRoutes();
		CalculateAllRouteEfficiency();
		InitiateTrades();
		MoveCaravans();
		// 到货货物随后只走区域库存损耗；仍在途的货物按同一实际天数单独衰减，避免同一 tick 双重腐烂。
		ProcessCaravanShelfLife(span);
		ProcessConsumption(span);
		// 人口先取口粮，牧场再使用同区剩余小麦；牲畜不享有隐蔽的口粮优先级。
		ProcessLivestock(span);
		_currency.DailyTick();
		ProcessShelfLife(span);
	}

	/// <summary>
	/// 地块自然资源产出：已发现/已开发资源按 EffectiveOutput 每日进入所属地区 TradeCenter。
	/// 这是库存唯一生产写入口；后续建筑/劳力只调整 EffectiveOutput，不另开库存。
	/// </summary>
	public int ProduceResources(float days = 1f)
	{
		if (_tiles == null || _tradeCenters == null) return 0;
		RefreshCropYieldCache();
		int produced = 0;
		foreach (KeyValuePair<int, TradeCenter> pair in _tradeCenters)
		{
			TradeCenter tradeCenter = pair.Value;
			if (tradeCenter == null || tradeCenter.inventory == null) continue;
			int regionStart = pair.Key * 16;
			int regionEnd = regionStart + 16;
			float toolStock = tradeCenter.inventory.GetValueOrDefault(
				AgricultureProductionFactors.FarmToolsGoodsId, 0f);
			float draftAnimalStock = AgricultureProductionFactors.DraftAnimalStock(tradeCenter.inventory);
			float fertilizerStock = tradeCenter.inventory.GetValueOrDefault(
				AgricultureProductionFactors.ChemicalFertilizerGoodsId, 0f);
			float regionalFarmers = 0f;
			float regionalFertilizerFarmers = 0f;
			if (days > 0f && (toolStock > 0f || draftAnimalStock > 0f || fertilizerStock > 0f))
			{
				for (int i = regionStart; i < regionEnd && i < _tiles.Length; i++)
				{
					float cachedYield = _cropYieldCache != null && i < _cropYieldCache.Length
						? _cropYieldCache[i] : 0f;
					float transport = _cropTransportCache != null && i < _cropTransportCache.Length
						? _cropTransportCache[i] : 0f;
					if (cachedYield > 0f && transport > 0f)
					{
						float farmers = AgricultureYield.AgriculturalLabor(_tiles[i]);
						regionalFarmers += farmers;
						if (HasChemicalFertilizerInnovation(_tiles[i])) regionalFertilizerFarmers += farmers;
					}
				}
			}
			float toolCoverage = AgricultureProductionFactors.ToolCoverage(regionalFarmers, toolStock);
			float draftAnimalCoverage = AgricultureProductionFactors.DraftAnimalCoverage(regionalFarmers, draftAnimalStock);
			float fertilizerCoverage = AgricultureProductionFactors.FertilizerCoverage(
				regionalFertilizerFarmers, fertilizerStock, days);
			float fertilizerUsed = 0f;
			float toolMultiplier = AgricultureProductionFactors.ToolMultiplier(toolCoverage);
			for (int i = regionStart; i < regionEnd && i < _tiles.Length; i++)
			{
				ref TileData tile = ref _tiles[i];
				if (!tile.exists || !tile.isLand) continue;
				if (tile.resources != null)
				{
					foreach (TileResource resource in tile.resources)
					{
						if (!resource.discovered || !resource.developed || resource.IsDepleted) continue;
						// 仓储优先保口粮：矿料/木材/盐等非食用货最多占 60% 容量，
						// 否则持续产出的矿石会把仓库塞满，粮食再也入不了库、只能靠损耗慢慢归零（P7 诊断）。
						if (!tradeCenter.useFacilityStorage && !IsEdibleGood(resource.goodsId)
							&& NonFoodStock(tradeCenter) >= tradeCenter.inventoryCapacity * NonFoodCapacityShare)
						{
							continue;
						}
						float accepted = tradeCenter.AddGoodsReturningAccepted(resource.goodsId, resource.EffectiveOutput * days);
						if (accepted > 0f)
						{
							produced++;
							Innovations?.AddPractice(tile.ownerRealmId, InnovationField.Mining, accepted * 0.02f);
						}
					}
				}
				float cropYield = _cropYieldCache != null && i < _cropYieldCache.Length ? _cropYieldCache[i] : 0f;
				float transport = _cropTransportCache != null && i < _cropTransportCache.Length
					? _cropTransportCache[i] : 0f;
				if (cropYield > 0f && transport > 0f)
				{
					float productionFactor = toolMultiplier * GetAgricultureInnovationMultiplier(
						tile, toolCoverage, draftAnimalCoverage) * transport;
					bool fertilized = fertilizerCoverage > 0f && HasChemicalFertilizerInnovation(tile);
					float fertilizerMultiplier = fertilized
						? AgricultureProductionFactors.FertilizerMultiplier(fertilizerCoverage) : 1f;
					float attemptedCropYield = cropYield * productionFactor * fertilizerMultiplier * days;
					float accepted = AddEdibleReturningAccepted(
						tradeCenter, AgricultureYield.FoodGoodsId, attemptedCropYield);
					if (accepted > 0f)
					{
						produced++;
						if (fertilized && attemptedCropYield > 0f)
						{
							float dose = AgricultureProductionFactors.FertilizerConsumption(
								AgricultureYield.AgriculturalLabor(tile), days, fertilizerCoverage,
								accepted / attemptedCropYield);
							fertilizerUsed = Mathf.Min(fertilizerStock, fertilizerUsed + dose);
						}
						Innovations?.AddPractice(tile.ownerRealmId, InnovationField.Agriculture, accepted * 0.02f);
					}
				}
				float meatYield = EcosystemSystem.Harvest(ref tile, days);
				if (meatYield > 0f)
				{
					float accepted = AddEdibleReturningAccepted(tradeCenter, MeatGoodsId, meatYield);
					if (accepted > 0f) produced++;
				}
				float fishYield = EcosystemSystem.HarvestFish(ref tile, days);
				if (fishYield > 0f)
				{
					float accepted = AddEdibleReturningAccepted(tradeCenter, FishGoodsId, fishYield);
					if (accepted > 0f) produced++;
				}
			}
			float toolWear = AgricultureProductionFactors.ToolWear(regionalFarmers, toolStock, days);
			if (toolWear > 0f)
				tradeCenter.RemoveGoods(AgricultureProductionFactors.FarmToolsGoodsId, toolWear);
			if (fertilizerUsed > 0f)
				tradeCenter.RemoveGoods(AgricultureProductionFactors.ChemicalFertilizerGoodsId, fertilizerUsed);
		}
		return produced;
	}

	private bool HasChemicalFertilizerInnovation(TileData tile)
	{
		return Innovations != null && tile.ownerRealmId >= 0
			&& Innovations.HasInnovation(tile.ownerRealmId,
				AgricultureProductionFactors.ChemicalFertilizerInnovationId);
	}

	/// <summary>人口消费之后结算合格牧场的牛羊；返回实际入库的新生总数。</summary>
	public float ProcessLivestock(float days = 1f)
	{
		if (_tradeCenters == null || days <= 0f || float.IsNaN(days) || float.IsInfinity(days)) return 0f;
		float bornTotal = 0f;
		foreach (KeyValuePair<int, TradeCenter> pair in _tradeCenters)
		{
			TradeCenter center = pair.Value;
			if (center?.inventory == null) continue;
			float cattleCapacity = LivestockProduction.ManagedCapacity(_tiles, Buildings, Innovations,
				pair.Key, LivestockProduction.CattleGoodsId);
			float sheepCapacity = LivestockProduction.ManagedCapacity(_tiles, Buildings, Innovations,
				pair.Key, LivestockProduction.SheepGoodsId);
			bornTotal += LivestockProduction.ProcessRegion(center, cattleCapacity, sheepCapacity,
				days, out _, out _);
		}
		return bornTotal;
	}

	/// <summary>当前政权的合格牧场承载牛羊屠宰；库存事务本身仍由 LivestockProduction 原子执行。</summary>
	public bool TrySlaughterLivestock(int regionId, int realmId, int livestockGoodsId,
		int count, out float meatProduced)
	{
		meatProduced = 0f;
		if (_tradeCenters == null || !_tradeCenters.TryGetValue(regionId, out TradeCenter center)
			|| realmId < 0 || LivestockProduction.ManagedCapacity(_tiles, Buildings, Innovations,
				regionId, livestockGoodsId, realmId) <= 0f) return false;
		return LivestockProduction.TrySlaughter(center, _goodsDefs, livestockGoodsId,
			count, out meatProduced);
	}

	private float GetAgricultureInnovationMultiplier(
		TileData tile, float toolCoverage, float draftAnimalCoverage)
	{
		if (Innovations == null || tile.ownerRealmId < 0) return 1f;
		return AgricultureProductionFactors.InnovationMultiplier(
			Innovations.HasInnovation(tile.ownerRealmId, AgricultureProductionFactors.CropRotationInnovationId),
			Innovations.HasInnovation(tile.ownerRealmId, AgricultureProductionFactors.PlowAgricultureInnovationId),
			Innovations.HasInnovation(tile.ownerRealmId, AgricultureProductionFactors.HeavyPlowInnovationId),
			toolCoverage,
			Innovations.HasInnovation(tile.ownerRealmId, AgricultureProductionFactors.ThreeFieldInnovationId),
			Innovations.HasInnovation(tile.ownerRealmId, AgricultureProductionFactors.HorseCollarInnovationId),
			draftAnimalCoverage);
	}

	/// <summary>
	/// 按供需差为尚无出向路线的区域创建一条就近路线。
	/// 仅从“本区有剩余、邻区有缺口”的方向建边；总量封顶，避免全图两两相连。
	/// </summary>
	public int EnsureTradeRoutes()
	{
		if (_tiles == null || _tradeCenters == null || _tradeCenters.Count == 0) return 0;
		RepairTradeRoutePaths();
		int created = 0;
		int checks = 0;
		int centerCount = _tradeCenters.Count;
		int[] deltas = { 1, -1, 2, -2, 4, -4, 8, -8 };
		while (created < MaxTradeRoutes && checks < centerCount)
		{
			int regionId = _tradeRouteCursor;
			_tradeRouteCursor = (_tradeRouteCursor + 1) % centerCount;
			checks++;
			if (!_tradeCenters.TryGetValue(regionId, out TradeCenter origin) || origin == null || origin.tradeRoutes.Count > 0)
				continue;

			TradeCenter target = null;
			List<int> path = null;
			MyriadCreation.World.Hydrology.TransportMode transportMode = MyriadCreation.World.Hydrology.TransportMode.Land;
			foreach (int delta in deltas)
			{
				int targetId = regionId + delta;
				if (targetId < 0 || targetId == regionId || !_tradeCenters.TryGetValue(targetId, out TradeCenter candidate) || candidate == null)
					continue;
				if (!HasTradeGradient(origin, candidate)) continue;
				// 不可达的近邻不能抢占路线，也不能只凭两个中心点跨越中间地形。
				if (!TradeRoutePathfinding.TryFindPath(_tiles, _mapWidth,
					origin.centerTileIndex, candidate.centerTileIndex, out path, out transportMode)) continue;
				target = candidate;
				break;
			}
			if (target == null) continue;

			origin.tradeRoutes.Add(new TradeRoute
			{
				fromRegionId = origin.regionId,
				toRegionId = target.regionId,
				nodeTileIndices = path,
				baseEfficiency = 1f,
				transportMode = transportMode
			});
			created++;
		}
		return created;
	}

	/// <summary>修复旧二节点及地形变化后失效的路线；不更换路线身份或在途货物。</summary>
	private void RepairTradeRoutePaths()
	{
		foreach (KeyValuePair<int, TradeCenter> pair in _tradeCenters)
		{
			TradeCenter origin = pair.Value;
			if (origin?.tradeRoutes == null) continue;
			foreach (TradeRoute route in origin.tradeRoutes)
			{
				if (route == null || route.isBlocked
					|| !_tradeCenters.TryGetValue(route.toRegionId, out TradeCenter target) || target == null) continue;
				if (TradeRoutePathfinding.IsUsablePath(_tiles, _mapWidth, route,
					origin.centerTileIndex, target.centerTileIndex)) continue;
				List<int> oldNodes = route.nodeTileIndices;
				if (TradeRoutePathfinding.TryFindPath(_tiles, _mapWidth,
					origin.centerTileIndex, target.centerTileIndex, out List<int> path,
					out MyriadCreation.World.Hydrology.TransportMode mode))
				{
					RemapCaravansOnRepairedRoute(route, oldNodes, path.Count);
					route.nodeTileIndices = path;
					route.transportMode = mode;
					route.CalculateEfficiency(_tiles);
				}
				else
				{
					// 空路径使 efficiency=0 且禁止移动；后续日步仍可重试，不能按已到达结算。
					route.nodeTileIndices = new List<int>();
					route.currentEfficiency = 0f;
				}
			}
		}
	}

	private void RemapCaravansOnRepairedRoute(TradeRoute route, List<int> oldNodes, int newCount)
	{
		if (newCount <= 0) return;
		foreach (Caravan caravan in _caravans)
		{
			if (caravan.fromRegionId != route.fromRegionId || caravan.toRegionId != route.toRegionId) continue;
			if (oldNodes != null && oldNodes.Count >= 2)
			{
				float progress = Mathf.Clamp01(caravan.currentNodeIndex / (float)(oldNodes.Count - 1));
				caravan.currentNodeIndex = Mathf.Clamp(Mathf.RoundToInt(progress * (newCount - 1)), 0, newCount - 1);
			}
			else
			{
				caravan.currentNodeIndex = Mathf.Clamp(caravan.currentNodeIndex, 0, newCount - 1);
			}
			// caravanId、cargo、toSettlementId 与 moveProgress 全部保留；路线端点也未改变。
		}
	}

	/// <summary>水运容量取船单位的载货量；陆运沿用商队基准 500。</summary>
	private float ResolveCargoCapacity(MyriadCreation.World.Hydrology.TransportMode mode)
	{
		if (mode == MyriadCreation.World.Hydrology.TransportMode.Land || UnitDefs == null) return 500f;
		int unitId = mode == MyriadCreation.World.Hydrology.TransportMode.Sea ? 303 : 300;
		return UnitDefs.TryGetValue(unitId, out UnitDef def) && def.cargoCapacity > 0f ? def.cargoCapacity : 500f;
	}

	/// <summary>水运速度取船单位速度；陆运沿用 1 节点/日。</summary>
	private float ResolveTransportSpeed(MyriadCreation.World.Hydrology.TransportMode mode)
	{
		if (mode == MyriadCreation.World.Hydrology.TransportMode.Land || UnitDefs == null) return 1f;
		int unitId = mode == MyriadCreation.World.Hydrology.TransportMode.Sea ? 303 : 300;
		return UnitDefs.TryGetValue(unitId, out UnitDef def) && def.speed > 0f ? def.speed : 1f;
	}

	private static bool HasTradeGradient(TradeCenter origin, TradeCenter target)
	{
		if (origin?.localSupply == null || origin.localDemand == null || target?.localSupply == null || target.localDemand == null)
			return false;
		foreach (KeyValuePair<int, float> supply in origin.localSupply)
		{
			if (supply.Value <= origin.localDemand.GetValueOrDefault(supply.Key) + 1f) continue;
			if (target.localDemand.GetValueOrDefault(supply.Key) > target.localSupply.GetValueOrDefault(supply.Key) + 1f)
				return true;
		}
		return false;
	}

	private void UpdateAllSupplyDemand()
	{
		int num = 16;
		foreach (KeyValuePair<int, TradeCenter> tradeCenter in _tradeCenters)
		{
			int num2 = tradeCenter.Key * num;
			int regionTileEnd = num2 + num;
			tradeCenter.Value.UpdateSupplyDemand(_tiles, _goodsDefs, num2, regionTileEnd);
		}
	}

	private void CalculateAllRouteEfficiency()
	{
		foreach (TradeCenter value in _tradeCenters.Values)
		{
			foreach (TradeRoute tradeRoute in value.tradeRoutes)
			{
				tradeRoute.CalculateEfficiency(_tiles);
			}
		}
	}

	/// <summary>发车步骤（DailyTick 子步骤，公开以便系统集成与测试单独驱动）。</summary>
	public void InitiateTrades()
	{
		_tradeStepCount++;
		if (_caravans.Count >= MaxActiveCaravans)
		{
			return;
		}
		foreach (TradeCenter value2 in _tradeCenters.Values)
		{
			float edibleBudget = Mathf.Max(0f, TotalEdibleStock(value2) - LocalEdibleReserve(value2.regionId));
			foreach (TradeRoute tradeRoute in value2.tradeRoutes)
			{
				// 发车循环内复查上限：滞留商队不应让贸易继续无界发车
				if (_caravans.Count >= MaxActiveCaravans)
				{
					return;
				}
				if (tradeRoute.isBlocked || tradeRoute.currentEfficiency < 0.1f || !_tradeCenters.TryGetValue(tradeRoute.toRegionId, out var value))
				{
					continue;
				}
				int num = -1;
				float num2 = 0f;
				foreach (KeyValuePair<int, float> item in value2.localSupply)
				{
					int key = item.Key;
					bool edible = _edibleGoods.Contains(key);
					if (edible && edibleBudget <= 1f) continue;
					float goodsPrice = value2.GetGoodsPrice(key, _goodsDefs);
					float num3 = (value.GetGoodsPrice(key, _goodsDefs) - goodsPrice) * tradeRoute.currentEfficiency;
					if (num3 > num2 && value2.inventory.GetValueOrDefault(key, 0f) > 10f)
					{
						num2 = num3;
						num = key;
					}
				}
				if (num >= 0 && num2 > 0.5f)
				{
					float num4 = Mathf.Min(100f, value2.inventory[num] * 0.3f);
					// 粮商不能把本地区最后的口粮卖光：先留够本地人口 30 天，再谈出口。
					// 没有这条，贸易路线会反复把产粮区抽到饥荒线以下，长跑里城市被自家商队饿死。
					bool edibleChosen = _edibleGoods.Contains(num);
					if (edibleChosen) num4 = Mathf.Min(num4, edibleBudget);
					if (num4 <= 0.01f) continue;
					float destinationCapacityLeft = value.GetCapacityLeftForGoods(num);
					// 发车前检查目的地可用容量：不足计划发货量的 10%（或不足 1）就跳过该路线，
					// 避免满仓目的地被反复发车（发车→滞留退役→退货的空转），且不占用商队名额
					if (destinationCapacityLeft < DispatchDestinationMinCapacity
						|| destinationCapacityLeft < num4 * DispatchDestinationCapacityRatio)
					{
						WarnTradeCapacitySkipped(num4, destinationCapacityLeft);
						continue;
					}
					if (value2.RemoveGoods(num, num4))
					{
						if (edibleChosen) edibleBudget -= num4;
						Caravan caravan = new Caravan
						{
							caravanId = _nextCaravanId++,
							fromRegionId = tradeRoute.fromRegionId,
							toRegionId = tradeRoute.toRegionId,
							toSettlementId = ResolveTradeDestinationSettlementId(tradeRoute, tradeRoute.toRegionId),
							currentNodeIndex = 0,
							isMoving = true,
							transportMode = tradeRoute.transportMode,
							capacity = ResolveCargoCapacity(tradeRoute.transportMode),
							speed = ResolveTransportSpeed(tradeRoute.transportMode)
						};
						caravan.cargo[num] = num4;
						_caravans.Add(caravan);
					}
				}
			}
		}
	}

	/// <summary>
	/// 口粮单独占一份仓储：非食用货不能把粮食挤出去。
	/// 共享容量时，矿料/木材会持续填满腾出的空间，粮食产量永远进不了库，只能被损耗吃空（P7 诊断：9996/10000 满仓、8330 粮食线性归零）。
	/// </summary>
	private float AddEdibleReturningAccepted(TradeCenter center, int goodsId, float amount)
	{
		if (center == null || amount <= 0f) return 0f;
		if (center.useFacilityStorage) return center.AddGoodsReturningAccepted(goodsId, amount);
		float edible = TotalEdibleStock(center);
		float room = Mathf.Max(0f, center.inventoryCapacity - edible);
		float accepted = Mathf.Min(amount, room);
		if (accepted <= 0f) return 0f;
		center.inventory[goodsId] = center.inventory.GetValueOrDefault(goodsId, 0f) + accepted;
		return accepted;
	}

	private const float NonFoodCapacityShare = 0.6f;

	private bool IsEdibleGood(int goodsId)
	{
		for (int i = 0; i < _edibleGoods.Count; i++)
		{
			if (_edibleGoods[i] == goodsId) return true;
		}
		return false;
	}

	private float NonFoodStock(TradeCenter center)
	{
		float total = 0f;
		foreach (KeyValuePair<int, float> pair in center.inventory)
		{
			if (pair.Value > 0f && !IsEdibleGood(pair.Key)) total += pair.Value;
		}
		return total;
	}

	/// <summary>本地区可食用货总量（按库存数量，不折算营养；用于出口前的本地口粮保护）。</summary>
	private float TotalEdibleStock(TradeCenter center)
	{
		float total = 0f;
		for (int i = 0; i < _edibleGoods.Count; i++)
		{
			total += center.inventory.GetValueOrDefault(_edibleGoods[i], 0f);
		}
		return total;
	}

	/// <summary>
	/// 本地人口 180 天口粮：贸易出口的下限。30 天只够“这一个季节”，会把产粮城抽到饥荒线；
	/// 180 天覆盖青黄不接 + 种子粮，与建国余粮门槛同一口径。
	/// </summary>
	private float LocalEdibleReserve(int regionId)
	{
		float population = 0f;
		int start = regionId * 16;
		int end = Mathf.Min(_tiles.Length, start + 16);
		for (int i = start; i < end; i++)
		{
			if (!_tiles[i].exists || !_tiles[i].isLand || _tiles[i].populationBlocks == null) continue;
			for (int b = 0; b < _tiles[i].populationBlocks.Count; b++)
			{
				population += Mathf.Max(0f, _tiles[i].populationBlocks[b].count);
			}
		}
		return population * PersonFoodPerDay * 180f;
	}

	/// <summary>目的地容量不足导致跳发车的 Warn（按 TradeCapacityWarnInterval 节流，避免每日刷屏）。</summary>
	private void WarnTradeCapacitySkipped(float plannedAmount, float destinationCapacityLeft)
	{
		_suppressedTradeCapacitySkips++;
		if (_tradeStepCount - _lastTradeCapacityWarnStep < TradeCapacityWarnInterval)
		{
			return;
		}
		_lastTradeCapacityWarnStep = _tradeStepCount;
		Debug.LogWarning((object)$"[EconomyManager] 目的地仓库余量不足，跳过发车 {_suppressedTradeCapacitySkips} 次（最近一次计划发货 {plannedAmount:F1}，目的地余量 {destinationCapacityLeft:F1}）");
		_suppressedTradeCapacitySkips = 0;
	}

	/// <summary>商队移动/到货结算步骤；DailyTick 在卸货后统一处理仍在途货物的实际天数保质期。</summary>
	public void MoveCaravans()
	{
		for (int num = _caravans.Count - 1; num >= 0; num--)
		{
			Caravan caravan = _caravans[num];
			if (SumCargo(caravan.cargo) <= CargoEpsilon)
			{
				_caravanStuckDays.Remove(caravan.caravanId);
				_caravans.RemoveAt(num);
				continue;
			}
			TradeCenter origin = _tradeCenters.GetValueOrDefault(caravan.fromRegionId);
			if (origin == null)
			{
				RetireCaravan(num, caravan, $"起点区域库 {caravan.fromRegionId} 不存在");
				continue;
			}
			TradeRoute tradeRoute = origin.tradeRoutes.Find((TradeRoute r) => r.toRegionId == caravan.toRegionId);
			if (tradeRoute == null)
			{
				RetireCaravan(num, caravan, $"到区域 {caravan.toRegionId} 的贸易路线不存在");
				continue;
			}
			if (caravan.toSettlementId < 0)
				caravan.toSettlementId = ResolveTradeDestinationSettlementId(tradeRoute, caravan.toRegionId);
			if (caravan.isMoving && !caravan.MoveTick(tradeRoute, _tiles))
			{
				continue;
			}
			TradeCenter destination = _tradeCenters.GetValueOrDefault(caravan.toRegionId);
			if (destination == null)
			{
				RetireCaravan(num, caravan, $"目的地区域库 {caravan.toRegionId} 不存在");
				continue;
			}
			DeliverOrRetireStuckCaravan(num, caravan, destination);
		}
	}

	/// <summary>
	/// 到货结算：能入多少入多少，剩余留在 cargo；同一商队连续 <see cref="CaravanStuckRetireDays"/> 天仍有货
	/// 入不了库就退役（退回区域库 / 装不下的记损失 + 日志），避免目的地容量不释放时商队永久占位、阻塞发车。
	/// </summary>
	private void DeliverOrRetireStuckCaravan(int index, Caravan caravan, TradeCenter destination)
	{
		float valueBefore = CargoValue(caravan.cargo);
		float accepted = DeliverCargo(destination, caravan.cargo);
		float valueAfter = CargoValue(caravan.cargo);
		CreditSettlementTrade(caravan, destination, valueBefore - valueAfter);
		float left = SumCargo(caravan.cargo);
		if (left <= CargoEpsilon)
		{
			_caravanStuckDays.Remove(caravan.caravanId);
			_caravans.RemoveAt(index);
			return;
		}
		int stuckDays = _caravanStuckDays.GetValueOrDefault(caravan.caravanId, 0) + 1;
		_caravanStuckDays[caravan.caravanId] = stuckDays;
		if (stuckDays >= CaravanStuckRetireDays)
		{
			Debug.LogWarning((object)$"[EconomyManager] 商队#{caravan.caravanId} 已连续 {stuckDays} 天无法入库（剩余 {left:F1}），退役并处置在途货物");
			RetireCaravan(index, caravan, $"连续 {stuckDays} 天无法入库");
		}
		else if (stuckDays == 1)
		{
			Debug.LogWarning((object)$"[EconomyManager] 商队#{caravan.caravanId} 到达区域 {caravan.toRegionId} 但仓库容量不足：本次入库 {accepted:F1}，剩余 {left:F1} 暂存商队等待入库（最多等待 {CaravanStuckRetireDays} 天，不蒸发）");
		}
	}

	/// <summary>登记一支商队到既有运行时列表；主 SaveSystem 通过显式 DTO 持久化该列表。</summary>
	public void RegisterCaravan(Caravan caravan)
	{
		if (caravan == null || _caravans.Contains(caravan))
		{
			return;
		}
		if (caravan.toSettlementId < 0) ResolveLegacyDestinationSettlement(caravan);
		_caravans.Add(caravan);
		if (caravan.caravanId >= _nextCaravanId) _nextCaravanId = caravan.caravanId + 1;
	}

	public int NextCaravanId => _nextCaravanId;

	/// <summary>捕获全部在途／滞留状态；不重建路线，不复制区域库存。</summary>
	public List<CaravanSaveData> CaptureCaravans()
	{
		List<CaravanSaveData> result = new List<CaravanSaveData>();
		foreach (Caravan caravan in _caravans)
		{
			if (caravan == null) continue;
			CaravanSaveData save = new CaravanSaveData
			{
				caravanId = caravan.caravanId,
				fromRegionId = caravan.fromRegionId,
				toRegionId = caravan.toRegionId,
				toSettlementId = caravan.toSettlementId,
				currentNodeIndex = caravan.currentNodeIndex,
				capacity = caravan.capacity,
				speed = caravan.speed,
				isMoving = caravan.isMoving,
				transportMode = caravan.transportMode,
				moveProgress = caravan.moveProgress,
				stuckDays = _caravanStuckDays.GetValueOrDefault(caravan.caravanId, 0)
			};
			if (caravan.cargo != null)
			{
				foreach (KeyValuePair<int, float> stack in caravan.cargo)
				{
					if (stack.Key < 0 || stack.Value <= 0f) continue;
					save.cargo.Add(new CaravanCargoSaveData { goodsId = stack.Key, amount = stack.Value });
				}
			}
			result.Add(save);
		}
		return result;
	}

	/// <summary>
	/// 读档恢复到当前 EconomyManager。旧档 null 表示没有在途商队；无效重复 id 只占位一次，
	/// 不丢弃其他有效商队。既有上限只约束之后的新发车，不删除恢复出来的实体。
	/// </summary>
	public void RestoreCaravans(List<CaravanSaveData> saved, int savedNextCaravanId = 1)
	{
		_caravans.Clear();
		_caravanStuckDays.Clear();
		_nextCaravanId = Mathf.Max(1, savedNextCaravanId);
		if (saved == null) return;
		HashSet<int> ids = new HashSet<int>();
		foreach (CaravanSaveData save in saved)
		{
			if (save == null || !ids.Add(save.caravanId)) continue;
			Caravan caravan = new Caravan
			{
				caravanId = save.caravanId,
				fromRegionId = save.fromRegionId,
				toRegionId = save.toRegionId,
				toSettlementId = save.toSettlementId,
				currentNodeIndex = Mathf.Max(0, save.currentNodeIndex),
				capacity = Mathf.Max(0f, save.capacity),
				speed = Mathf.Max(0f, save.speed),
				isMoving = save.isMoving,
				transportMode = save.transportMode,
				moveProgress = Mathf.Max(0f, save.moveProgress)
			};
			if (save.cargo != null)
			{
				foreach (CaravanCargoSaveData stack in save.cargo)
				{
					if (stack == null || stack.goodsId < 0 || stack.amount <= 0f) continue;
					// 同名货物条目合并，但不按 capacity 截断：容量约束新装货，读档不得静默销毁既有在途货物。
					caravan.cargo[stack.goodsId] = caravan.cargo.GetValueOrDefault(stack.goodsId, 0f) + stack.amount;
				}
			}
			if (caravan.toSettlementId < 0) ResolveLegacyDestinationSettlement(caravan);
			_caravans.Add(caravan);
			if (save.stuckDays > 0) _caravanStuckDays[caravan.caravanId] = save.stuckDays;
			if (caravan.caravanId >= _nextCaravanId) _nextCaravanId = caravan.caravanId + 1;
		}
	}

	/// <summary>商队货物的内容价值（baseValue 口径），用于把成交留成记到聚落财富。</summary>
	private float CargoValue(Dictionary<int, float> cargo)
	{
		if (cargo == null || _goodsDefs == null) return 0f;
		float value = 0f;
		foreach (KeyValuePair<int, float> pair in cargo)
		{
			if (pair.Value > 0f && _goodsDefs.TryGetValue(pair.Key, out GoodsDef def)) value += pair.Value * def.baseValue;
		}
		return value;
	}

	/// <summary>旧商队没有目的聚落字段时，按既有真实路线补绑定；新商队在发车时已直接绑定。</summary>
	private void ResolveLegacyDestinationSettlement(Caravan caravan)
	{
		if (caravan == null || caravan.toSettlementId >= 0) return;
		TradeCenter origin = _tradeCenters?.GetValueOrDefault(caravan.fromRegionId);
		TradeRoute route = origin?.tradeRoutes?.Find(r => r.toRegionId == caravan.toRegionId);
		caravan.toSettlementId = ResolveTradeDestinationSettlementId(route, caravan.toRegionId);
	}

	/// <summary>按路线真实终点选择目的聚落；距离并列以 anchorId 决胜，字典插入顺序不影响结果。</summary>
	private int ResolveTradeDestinationSettlementId(TradeRoute route, int toRegionId)
	{
		int endpoint = -1;
		if (route?.nodeTileIndices != null && route.nodeTileIndices.Count > 0)
			endpoint = route.nodeTileIndices[route.nodeTileIndices.Count - 1];
		else
		{
			TradeCenter destination = _tradeCenters?.GetValueOrDefault(toRegionId);
			if (destination != null) endpoint = destination.centerTileIndex;
		}
		if (_settlements == null) return -1;
		int bestId = -1;
		long bestDistance = long.MaxValue;
		int width = Mathf.Max(1, _mapWidth);
		int endpointX = endpoint >= 0 ? endpoint % width : 0;
		int endpointY = endpoint >= 0 ? endpoint / width : 0;
		foreach (System.Collections.Generic.KeyValuePair<int, SettlementData> pair in _settlements)
		{
			SettlementData settlement = pair.Value;
			if (!IsEligibleTradeDestination(settlement, toRegionId)) continue;
			int tileIndex = settlement.tileIndex;
			long dx = endpoint >= 0 ? tileIndex % width - endpointX : 0;
			long dy = endpoint >= 0 ? tileIndex / width - endpointY : 0;
			long distance = dx * dx + dy * dy;
			if (distance < bestDistance || (distance == bestDistance && (bestId < 0 || pair.Key < bestId)))
			{
				bestId = pair.Key;
				bestDistance = distance;
			}
		}
		return bestId;
	}

	private static bool IsEligibleTradeDestination(SettlementData settlement, int regionId)
	{
		if (settlement == null || settlement.IsRuined) return false;
		int regionStart = Mathf.Max(0, regionId) * 16;
		return settlement.tileIndex >= regionStart && settlement.tileIndex < regionStart + 16;
	}

	/// <summary>
	/// 成交留成只进入商队绑定的真实目的聚落；目标失效时不按字典顺序转记给同区其他聚落。
	/// 区域库存交付与聚落成交证据分离，没有合格聚落／没有实际成交就不加财富或市场。
	/// </summary>
	private void CreditSettlementTrade(Caravan caravan, TradeCenter destination, float deliveredValue)
	{
		const float TradeWealthShare = 0.05f;
		if (_settlements == null || caravan == null || destination == null || deliveredValue <= 0f) return;
		if (caravan.toSettlementId < 0) ResolveLegacyDestinationSettlement(caravan);
		if (caravan.toSettlementId < 0
			|| !_settlements.TryGetValue(caravan.toSettlementId, out SettlementData settlement)
			|| !IsEligibleTradeDestination(settlement, destination.regionId)) return;
		settlement.wealth += deliveredValue * TradeWealthShare;
		// D145：人口提供交换需求，实际入库货物提供交换事实；二者同时满足才形成固定市场。
		// 已有市场保留原库存；新市场与周期刷新都使用真实建筑定义容量。
		SettlementMarketEmergence.RecordExchange(settlement, deliveredValue);
		SettlementMarketEmergence.TryForm(settlement, deliveredValue, ResolveSettlementStorageCapacity);
	}

	/// <summary>到货结算：逐项把商队货物入目的地仓储，返回实际入库总量；未入账部分原样留在 cargo（不蒸发）。</summary>
	public static float DeliverCargo(TradeCenter destination, Dictionary<int, float> cargo)
	{
		if (destination == null || cargo == null || cargo.Count == 0)
		{
			return 0f;
		}
		float acceptedTotal = 0f;
		List<int> goodsIds = new List<int>(cargo.Keys);
		foreach (int goodsId in goodsIds)
		{
			float amount = cargo[goodsId];
			float accepted = destination.AddGoodsReturningAccepted(goodsId, amount);
			acceptedTotal += accepted;
			float left = amount - accepted;
			if (left <= CargoEpsilon)
			{
				cargo.Remove(goodsId);
			}
			else
			{
				cargo[goodsId] = left;
			}
		}
		return acceptedTotal;
	}

	/// <summary>
	/// 商队被移除时的在途货物处置：优先退回起点区域库，起点不存在时退回最近可用的区域库；
	/// 仓库仍然装不下的部分**明确记为损失并打日志**。返回损失量。
	/// </summary>
	public float ReturnCaravanCargo(Caravan caravan, string reason)
	{
		if (caravan == null || caravan.cargo == null || caravan.cargo.Count == 0)
		{
			return 0f;
		}
		float before = SumCargo(caravan.cargo);
		TradeCenter home = _tradeCenters.GetValueOrDefault(caravan.fromRegionId);
		if (home == null)
		{
			home = FindNearestTradeCenter(caravan.fromRegionId);
		}
		if (home != null)
		{
			DeliverCargo(home, caravan.cargo);
		}
		float lost = SumCargo(caravan.cargo);
		float returned = before - lost;
		if (lost > CargoEpsilon)
		{
			Debug.LogWarning((object)$"[EconomyManager] 商队#{caravan.caravanId} 被移除（{reason}）：在途货物 {before:F1}，退回区域库 {returned:F1}，损失 {lost:F1}");
		}
		else if (before > CargoEpsilon)
		{
			Debug.Log((object)$"[EconomyManager] 商队#{caravan.caravanId} 被移除（{reason}）：在途货物 {before:F1} 已全部退回区域库");
		}
		caravan.cargo.Clear();
		return lost;
	}

	private void RetireCaravan(int index, Caravan caravan, string reason)
	{
		ReturnCaravanCargo(caravan, reason);
		_caravanStuckDays.Remove(caravan.caravanId);
		_caravans.RemoveAt(index);
	}

	private TradeCenter FindNearestTradeCenter(int regionId)
	{
		TradeCenter nearest = null;
		int bestDistance = int.MaxValue;
		foreach (TradeCenter center in _tradeCenters.Values)
		{
			int distance = Mathf.Abs(center.regionId - regionId);
			if (distance < bestDistance)
			{
				bestDistance = distance;
				nearest = center;
			}
		}
		return nearest;
	}

	private static float SumCargo(Dictionary<int, float> cargo)
	{
		float total = 0f;
		if (cargo == null)
		{
			return total;
		}
		foreach (KeyValuePair<int, float> item in cargo)
		{
			total += item.Value;
		}
		return total;
	}

	private void RebuildEdibleGoods()
	{
		_edibleGoods.Clear();
		if (_goodsDefs == null) return;
		foreach (KeyValuePair<int, GoodsDef> pair in _goodsDefs)
		{
			if (pair.Value.edible) _edibleGoods.Add(pair.Key);
		}
		_edibleGoods.Sort();
	}

	/// <summary>
	/// 农业单产按 30 天滚动刷新：首次全表算一次，之后每 tick 只重算约 1/30 的地块。
	/// 单产随肥力/气候缓慢变化，日级精度足够；避免 30x 下每 tick 全表重算。
	/// </summary>
	/// <summary>统计该地块真实有效的农场／庄园设施与完工农田／灌溉建筑；不为独立聚落身份重复加成。</summary>
	public float GetAgricultureAssetMultiplier(int tileIndex)
	{
		if (_tiles == null || tileIndex < 0 || tileIndex >= _tiles.Length) return 1f;
		int farmFacilities = 0;
		int manorFacilities = 0;
		if (_settlements != null)
		{
			foreach (SettlementData settlement in _settlements.Values)
			{
				if (settlement == null || settlement.IsRuined || settlement.facilities == null
					|| settlement.tileIndex != tileIndex) continue;
				for (int i = 0; i < settlement.facilities.Count; i++)
				{
					FacilityData facility = settlement.facilities[i];
					if (facility == null || facility.constructionState != ConstructionState.Complete
						|| facility.damageState == FacilityDamageState.Disabled
						|| facility.damageState == FacilityDamageState.Destroyed) continue;
					SettlementBlock host = settlement.FindBlock(facility.hostBlockId);
					if (host == null || !host.enabled) continue;
					if (facility.facilityType == FacilityType.Farm && host.kind == SettlementBlockKind.Farm)
						farmFacilities++;
					else if (facility.facilityType == FacilityType.Manor && host.kind == SettlementBlockKind.Manor)
						manorFacilities++;
				}
			}
		}

		int farmBuildings = 0;
		int irrigationBuildings = 0;
		int terracedFarmBuildings = 0;
		TileData tile = _tiles[tileIndex];
		bool irrigationTerrain = AgricultureProductionFactors.CanSupportIrrigation(tile);
		bool irrigationUnlocked = Innovations == null || (tile.ownerRealmId >= 0
			&& Innovations.HasInnovation(tile.ownerRealmId, AgricultureProductionFactors.IrrigationCanalsInnovationId));
		bool terracingTerrain = AgricultureProductionFactors.CanSupportTerracing(tile);
		bool terracingUnlocked = Innovations != null && tile.ownerRealmId >= 0
			&& Innovations.HasInnovation(tile.ownerRealmId, AgricultureProductionFactors.TerracingInnovationId);
		if (Buildings != null)
		{
			foreach (ActiveBuilding building in Buildings.GetBuildingsAtTile(tileIndex))
			{
				if (building == null || !building.isComplete) continue;
				if (building.buildingId == AgricultureYield.FarmBuildingId)
				{
					farmBuildings++;
					if (terracingTerrain && terracingUnlocked) terracedFarmBuildings++;
				}
				else if (building.buildingId == AgricultureYield.IrrigationBuildingId
					&& irrigationTerrain && irrigationUnlocked) irrigationBuildings++;
			}
		}
		return AgricultureYield.AssetMultiplier(
			farmFacilities, manorFacilities, farmBuildings, irrigationBuildings, terracedFarmBuildings);
	}

	/// <summary>生产地块到所属区域真实中心的路径可达性；不读直线距离或抽象道路加成。</summary>
	public float GetAgricultureTransportMultiplier(int tileIndex)
	{
		if (_tiles == null || _tradeCenters == null || tileIndex < 0 || tileIndex >= _tiles.Length) return 0f;
		TileData tile = _tiles[tileIndex];
		if (!tile.exists || !tile.isLand || !_tradeCenters.TryGetValue(tile.regionId, out TradeCenter center)
			|| center == null) return 0f;
		if (tileIndex == center.centerTileIndex) return 1f;
		if (!TradeRoutePathfinding.TryFindPath(_tiles, _mapWidth, tileIndex, center.centerTileIndex,
			out List<int> path, out MyriadCreation.World.Hydrology.TransportMode mode)
			|| !TradeRoutePathfinding.TryCalculatePathCost(_tiles, _mapWidth, path, mode, out float cost)) return 0f;
		return AgricultureTransportAccessibility.Multiplier(true, cost);
	}

	/// <summary>年度气候已改变肥力／NPP；下次生产必须完整重算，不能沿用最长 30 天的滚动旧值。</summary>
	public void InvalidateCropYieldCache()
	{
		_cropYieldPrimed = false;
		_cropYieldCursor = 0;
	}

	private void RefreshCropYieldCache()
	{
		if (_tiles.Length == 0) return;
		if (_cropYieldCache == null || _cropYieldCache.Length != _tiles.Length
			|| _cropTransportCache == null || _cropTransportCache.Length != _tiles.Length)
		{
			_cropYieldCache = new float[_tiles.Length];
			_cropTransportCache = new float[_tiles.Length];
			_cropYieldCursor = 0;
			_cropYieldPrimed = false;
		}
		if (!_cropYieldPrimed)
		{
			for (int i = 0; i < _tiles.Length; i++)
			{
				_cropYieldCache[i] = AgricultureYield.Compute(_tiles[i], GetAgricultureAssetMultiplier(i));
				_cropTransportCache[i] = GetAgricultureTransportMultiplier(i);
			}
			_cropYieldPrimed = true;
			return;
		}
		int batch = Mathf.Max(1, _tiles.Length / 30);
		for (int k = 0; k < batch; k++)
		{
			int index = _cropYieldCursor;
			_cropYieldCursor = (_cropYieldCursor + 1) % _tiles.Length;
			_cropYieldCache[index] = AgricultureYield.Compute(_tiles[index], GetAgricultureAssetMultiplier(index));
			_cropTransportCache[index] = GetAgricultureTransportMultiplier(index);
		}
	}

	private void ProcessConsumption(float days = 1f)
	{
		if (_edibleGoods.Count == 0 && _goodsDefs != null && _goodsDefs.Count > 0)
		{
			RebuildEdibleGoods();
		}
		if (_edibleGoods.Count == 0) return;

		// 按地区聚合人口，避免对每个地块重复扫描可食货清单（旧实现 O(地块×货种)）。
		float[] regionPopulation = new float[_tiles.Length];
		for (int i = 0; i < _tiles.Length; i++)
		{
			TileData tile = _tiles[i];
			if (!tile.exists || !tile.isLand || tile.populationBlocks == null) continue;
			int regionId = tile.regionId;
			if (regionId < 0 || regionId >= regionPopulation.Length) continue;
			for (int b = 0; b < tile.populationBlocks.Count; b++)
			{
				float count = tile.populationBlocks[b].count;
				if (count > 0f) regionPopulation[regionId] += count;
			}
		}

		int starvingTileCount = 0;
		float starvingPopulation = 0f;
		foreach (KeyValuePair<int, TradeCenter> pair in _tradeCenters)
		{
			TradeCenter center = pair.Value;
			int regionId = pair.Key;
			if (center == null || center.inventory == null) continue;
			float population = regionId >= 0 && regionId < regionPopulation.Length ? regionPopulation[regionId] : 0f;
			if (population <= 0f) continue;

			float amount = population * PersonFoodPerDay * days;
			float amountSalt = population * SaltPerPersonPerDay * days;
			float foodAvailable = 0f;
			for (int g = 0; g < _edibleGoods.Count; g++)
			{
				int goodsId = _edibleGoods[g];
				float qty = center.inventory.GetValueOrDefault(goodsId, 0f);
				if (qty <= 0f) continue;
				float nutrition = _goodsDefs[goodsId].nutrition <= 0f ? 1f : _goodsDefs[goodsId].nutrition;
				foodAvailable += qty * nutrition;
			}

			if (foodAvailable < amount)
			{
				for (int e = 0; e < _edibleGoods.Count; e++)
				{
					int goodsId = _edibleGoods[e];
					center.RemoveGoods(goodsId, center.inventory.GetValueOrDefault(goodsId, 0f));
				}
				// 缺粮按地块罚稳定度/秩序，但已经不重复计算库存。
				int start = regionId * 16;
				int end = Mathf.Min(_tiles.Length, start + 16);
				for (int i = start; i < end; i++)
				{
					TileData tile = _tiles[i];
					if (!tile.exists || !tile.isLand || tile.populationBlocks == null) continue;
					float tilePop = 0f;
					for (int b = 0; b < tile.populationBlocks.Count; b++) tilePop += Mathf.Max(0f, tile.populationBlocks[b].count);
					if (tilePop <= 0f) continue;
					ApplyFaminePenalty(i);
					starvingTileCount++;
					starvingPopulation += tilePop;
				}
			}
			else
			{
				float remaining = amount;
				for (int e = 0; e < _edibleGoods.Count && remaining > 0f; e++)
				{
					int goodsId = _edibleGoods[e];
					float nutrition = _goodsDefs[goodsId].nutrition <= 0f ? 1f : _goodsDefs[goodsId].nutrition;
					float stock = center.inventory.GetValueOrDefault(goodsId, 0f);
					float take = Mathf.Min(stock, remaining / nutrition);
					center.RemoveGoods(goodsId, take);
					remaining -= take * nutrition;
				}
			}
			center.RemoveGoods(SaltGoodsId, amountSalt);
		}
		if (starvingTileCount > 0)
		{
			Debug.LogWarning((object)$"[EconomyManager] 饥荒：{starvingTileCount} 个地块（约 {starvingPopulation:F0} 人）缺粮，稳定度/秩序下降（人口后果由 GameWorld Famine 事件负责）");
		}
	}

	/// <summary>
	/// 缺粮后果（口径选择 a：人口惩罚归 GameWorld Famine 事件，本系统只做轻量稳定度/秩序惩罚）。
	/// GameWorld.PopulationTick 在同一缺粮条件下会派发 Famine 事件，由 HandleFamine 执行人口 ×0.95、
	/// 满意度 −20、稳定度 −10 的重罚；本系统若再扣人口会与事件叠加成双罚，且无法感知事件是否已触发
	/// （Famine 触发条件与本系统的缺粮判定同源），因此这里只保留 −0.2 稳定度 / −0.1 秩序的轻量日罚。
	/// </summary>
	private void ApplyFaminePenalty(int tileIndex)
	{
		_tiles[tileIndex].stability = Mathf.Max(0f, _tiles[tileIndex].stability - FamineStabilityPenalty);
		_tiles[tileIndex].order = Mathf.Max(0f, _tiles[tileIndex].order - FamineOrderPenalty);
	}

	/// <summary>
	/// 在途货物与区域库存共用同一保质期口径；返回本批实际损失量，便于守恒验证。
	/// 不在卸货时补记已交付数量，腐烂货物不会形成贸易或市场证据。
	/// </summary>
	public float ProcessCaravanShelfLife(float days = 1f)
	{
		if (float.IsNaN(days) || float.IsInfinity(days)) return 0f;
		float span = Mathf.Max(0f, days);
		if (span <= 0f || _goodsDefs == null) return 0f;
		float lostTotal = 0f;
		for (int i = 0; i < _caravans.Count; i++)
		{
			Caravan caravan = _caravans[i];
			if (caravan?.cargo == null) continue;
			foreach (int goodsId in new List<int>(caravan.cargo.Keys))
			{
				float before = caravan.cargo[goodsId];
				// 非法存量不是可交付财富：清理 NaN、Infinity 和负量，避免污染损失统计及后续成交价值。
				if (float.IsNaN(before) || float.IsInfinity(before) || before < 0f)
				{
					caravan.cargo.Remove(goodsId);
					continue;
				}
				if (before == 0f || !_goodsDefs.TryGetValue(goodsId, out GoodsDef def) || !def.hasShelfLife) continue;
				float lossPerDay = def.shelfLifeDays > 0f
					? 1f / def.shelfLifeDays
					: Mathf.Max(0f, def.spoilagePerDay);
				if (float.IsNaN(lossPerDay) || float.IsInfinity(lossPerDay)) continue;
				float remaining = before * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Clamp01(lossPerDay)), span);
				if (remaining < 0.01f)
				{
					caravan.cargo.Remove(goodsId);
					lostTotal += before;
				}
				else
				{
					caravan.cargo[goodsId] = remaining;
					lostTotal += before - remaining;
				}
			}
		}
		return lostTotal;
	}

	private void ProcessShelfLife(float days = 1f)
	{
		foreach (TradeCenter value2 in _tradeCenters.Values)
		{
			foreach (int item in new List<int>(value2.inventory.Keys))
			{
				if (_goodsDefs.TryGetValue(item, out var value) && value.hasShelfLife)
				{
					float lossPerDay = value.shelfLifeDays > 0f
						? 1f / value.shelfLifeDays
						: Mathf.Max(0f, value.spoilagePerDay);
					value2.inventory[item] *= Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Clamp01(lossPerDay)), days);
					if (value2.inventory[item] < 0.01f)
					{
						value2.inventory.Remove(item);
					}
				}
			}
		}
	}

	/// <summary>
	/// 机制化税收（P5.3）：只从有行政区划持有人的地区仓储征实物；
	/// multiplier 为法律/法令的征收强度（LawEffectRuntime.GetTaxMultiplier）。
	/// 没有官、没有库存、没有仓储的地区不产生任何收入；货币只在铸币阶段且市场有需求时由售货产生。
	/// </summary>
	public TaxCollectionResult CollectTaxes(int realmId, CharacterManager characters, int absoluteDay, float multiplier = 1f)
	{
		if (_realms == null || !_realms.TryGetValue(realmId, out RealmData realm) || realm == null)
		{
			return default;
		}
		return TaxCollectionSystem.Collect(realm, characters, _tiles, _tradeCenters, _goodsDefs, absoluteDay, multiplier, _mapWidth);
	}

	public IReadOnlyList<Caravan> GetActiveCaravans()
	{
		return _caravans;
	}

	/// <summary>当前识别到的可食用货种数；0 表示内容表未加载，消费链会静默失效。</summary>
	public int EdibleGoodsCount => _edibleGoods.Count;

	/// <summary>可食用货种（消费/饥荒判定的唯一口径）。</summary>
	public IReadOnlyList<int> EdibleGoods => _edibleGoods;

	/// <summary>货种营养折算系数（未定义按 1）。</summary>
	public float GetNutrition(int goodsId)
	{
		return _goodsDefs != null && _goodsDefs.TryGetValue(goodsId, out GoodsDef def) && def.nutrition > 0f ? def.nutrition : 1f;
	}

	public CurrencySystem GetCurrencySystem()
	{
		return _currency;
	}

	public TaxSystem GetTaxSystem()
	{
		return _taxSystem;
	}

	public TradeCenter GetTradeCenter(int regionId)
	{
		return _tradeCenters.GetValueOrDefault(regionId);
	}

	public TreasuryVault GetNationalVault(RealmData realm)
	{
		return TreasuryLedger.NationalVault(realm);
	}

	public TradeCenter GetRegionalVault(int regionId)
	{
		return GetTradeCenter(regionId);
	}
}
}
