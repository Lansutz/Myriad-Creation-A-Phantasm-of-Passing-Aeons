using MyriadCreation.Simulation.Economy;
using MyriadCreation.Content.Modding;
using MyriadCreation.World.Settlement;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Simulation.State;
using System;
using System.Collections.Generic;

namespace MyriadCreation.Simulation.Systems
{
public static class SettlementProduction
{
	public static bool TryCraft(SettlementMarket market, int outputGoodsId, out float produced)
	{
		produced = 0f;
		if (!TryGetRecipe(outputGoodsId, out GoodsRecipe recipe)) return false;
		return TryCraftCore(market, recipe, out produced, null, -1, null, hasRiver: false, enforceGates: false);
	}

	/// <summary>
	/// 带科技/设施门禁的合成；旧三参调用保持“只校验输入/容量”的行为。
	/// </summary>
	public static bool TryCraft(SettlementMarket market, int outputGoodsId, out float produced, InnovationTree innovations, int realmId, Func<int, bool> hasBuilding)
	{
		produced = 0f;
		if (!TryGetRecipe(outputGoodsId, out GoodsRecipe recipe)) return false;
		return TryCraftCore(market, recipe, out produced, innovations, realmId, hasBuilding, hasRiver: false, enforceGates: true);
	}

	/// <summary>按稳定配方 id 执行，避免同产物替代配方重新解析为首条。</summary>
	public static bool TryCraft(SettlementMarket market, string recipeId, out float produced,
		InnovationTree innovations, int realmId, Func<int, bool> hasBuilding, bool hasRiver = false)
	{
		produced = 0f;
		if (!RecipeCatalog.TryGet(recipeId, out GoodsRecipe recipe)) return false;
		return TryCraftCore(market, recipe, out produced, innovations, realmId, hasBuilding, hasRiver, enforceGates: true);
	}

	/// <summary>
	/// 聚落与所属区域之间的一次真实配方物流：先续传既有成品，再从区域扣取缺失原料，
	/// 经既有 TryCraft 消耗／产出，最后把本次成品按区域实际接收量入库。
	/// 区域装不下的成品留在聚落；任何库存都不做镜像，区域＋聚落实物总量守恒。
	/// </summary>
	public static bool ProcessRegionalRecipe(
		SettlementMarket market,
		TradeCenter region,
		int outputGoodsId,
		out float produced,
		out float delivered,
		InnovationTree innovations,
		int realmId,
		Func<int, bool> hasBuilding)
	{
		produced = 0f;
		delivered = 0f;
		if (!TryGetRecipe(outputGoodsId, out GoodsRecipe recipe)) return false;
		return ProcessRegionalRecipeCore(market, region, recipe, out produced, out delivered,
			innovations, realmId, hasBuilding, hasRiver: false);
	}

	/// <summary>按稳定配方 id 完成同一笔区域物流事务；每条目录配方每日最多进入一次。</summary>
	public static bool ProcessRegionalRecipe(
		SettlementMarket market,
		TradeCenter region,
		string recipeId,
		out float produced,
		out float delivered,
		InnovationTree innovations,
		int realmId,
		Func<int, bool> hasBuilding,
		bool hasRiver = false)
	{
		produced = 0f;
		delivered = 0f;
		if (!RecipeCatalog.TryGet(recipeId, out GoodsRecipe recipe)) return false;
		return ProcessRegionalRecipeCore(market, region, recipe, out produced, out delivered,
			innovations, realmId, hasBuilding, hasRiver);
	}

	private static bool ProcessRegionalRecipeCore(
		SettlementMarket market,
		TradeCenter region,
		GoodsRecipe recipe,
		out float produced,
		out float delivered,
		InnovationTree innovations,
		int realmId,
		Func<int, bool> hasBuilding,
		bool hasRiver)
	{
		produced = 0f;
		delivered = 0f;
		if (market == null || recipe == null) return false;
		int outputGoodsId = recipe.outputGoodsId;
		if (!TryAggregateInputs(recipe, out List<RecipeIngredient> inputs) || !IsValidOutput(recipe)) return false;

		if (region != null) DeliverExistingStock(market, region, outputGoodsId, ref delivered);
		if (!PassesGates(recipe, innovations, realmId, hasBuilding, hasRiver)) return delivered > 0f;

		List<float> missing = new List<float>(inputs.Count);
		List<int> inputIds = new List<int>(inputs.Count);
		float missingTotal = 0f;
		for (int i = 0; i < inputs.Count; i++)
		{
			RecipeIngredient input = inputs[i];
			inputIds.Add(input.goodsId);
			float localStock = market.GetStock(input.goodsId);
			if (!IsFinite(localStock) || localStock < 0f) return delivered > 0f;
			float amount = Math.Max(0f, input.amount - localStock);
			missing.Add(amount);
			missingTotal += amount;
			float regionalStock = region?.inventory.GetValueOrDefault(input.goodsId, 0f) ?? 0f;
			if (amount > 0f && (region == null || !IsFinite(regionalStock)
				|| regionalStock < 0f || regionalStock + 0.0001f < amount)) return delivered > 0f;
		}
		float totalStock = market.TotalStock();
		if (!IsFinite(totalStock) || !IsFinite(missingTotal) || !IsFinite(market.capacity)
			|| totalStock + missingTotal + recipe.outputAmount > market.capacity + 0.0001f)
			return delivered > 0f;

		// 区域→聚落→合成是一条同步事务。任何理论失败都恢复本批涉及的真实库存键；
		// 不在失败后留下半批原料，也不依赖回滚入库时恰好还有容量。
		Dictionary<int, float> localBefore = CaptureStocks(market.inventory, inputIds);
		Dictionary<int, float> regionBefore = region == null
			? new Dictionary<int, float>() : CaptureStocks(region.inventory, inputIds);
		if (!TransferMissingInputs(market, region, inputs, missing)
			|| !TryCraftCore(market, recipe, out produced, innovations, realmId, hasBuilding, hasRiver, enforceGates: true))
		{
			produced = 0f;
			RestoreStocks(market.inventory, inputIds, localBefore);
			if (region != null) RestoreStocks(region.inventory, inputIds, regionBefore);
			return delivered > 0f;
		}
		if (produced > 0f && region != null)
			DeliverExistingStock(market, region, outputGoodsId, ref delivered);
		return produced > 0f || delivered > 0f;
	}

	private static bool TryGetRecipe(int outputGoodsId, out GoodsRecipe recipe)
	{
		return RecipeCatalog.TryGet(outputGoodsId, out recipe) || DynamicGoodsRegistry.TryGetRecipe(outputGoodsId, out recipe);
	}

	private static bool PassesGates(GoodsRecipe recipe,
		InnovationTree innovations, int realmId, Func<int, bool> hasBuilding, bool hasRiver)
	{
		if (recipe.requiredInnovation > 0
			&& (innovations == null || !innovations.HasInnovation(realmId, recipe.requiredInnovation))) return false;
		if (innovations != null)
		{
			// 同产物的替代配方是不同内容；稳定 key 已存在时不能借货号互相解锁或互相锁死。
			bool unlocked = !string.IsNullOrEmpty(recipe.recipeId)
				? innovations.IsUnlockGranted(realmId, InnovationUnlockKind.Recipe, recipe.recipeId)
				: innovations.IsUnlockGranted(realmId, InnovationUnlockKind.Recipe, recipe.outputGoodsId);
			if (!unlocked) return false;
		}
		if (recipe.requiredBuilding > 0 && (hasBuilding == null || !hasBuilding(recipe.requiredBuilding))) return false;
		return !recipe.requiresRiver || hasRiver;
	}

	private static bool TransferMissingInputs(SettlementMarket market, TradeCenter region,
		List<RecipeIngredient> inputs, List<float> missing)
	{
		for (int i = 0; i < inputs.Count; i++)
		{
			float amount = missing[i];
			if (amount <= 0f) continue;
			int goodsId = inputs[i].goodsId;
			if (!region.RemoveGoods(goodsId, amount) || !market.AddStock(goodsId, amount)) return false;
		}
		return true;
	}

	private static void DeliverExistingStock(SettlementMarket market, TradeCenter region,
		int outputGoodsId, ref float delivered)
	{
		float stock = market.GetStock(outputGoodsId);
		if (!IsFinite(stock) || stock <= 0f) return;
		List<int> goodsIds = new List<int> { outputGoodsId };
		Dictionary<int, float> localBefore = CaptureStocks(market.inventory, goodsIds);
		Dictionary<int, float> regionBefore = CaptureStocks(region.inventory, goodsIds);
		float accepted = region.AddGoodsReturningAccepted(outputGoodsId, stock);
		if (!IsFinite(accepted) || accepted <= 0f || accepted > stock + 0.0001f
			|| !market.TryTake(outputGoodsId, accepted))
		{
			RestoreStocks(market.inventory, goodsIds, localBefore);
			RestoreStocks(region.inventory, goodsIds, regionBefore);
			return;
		}
		delivered += accepted;
	}

	private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

	private static bool IsValidOutput(GoodsRecipe recipe)
	{
		return recipe != null && recipe.outputGoodsId >= 0 && IsFinite(recipe.outputAmount)
			&& recipe.outputAmount > 0f;
	}

	private static bool TryAggregateInputs(GoodsRecipe recipe, out List<RecipeIngredient> inputs)
	{
		inputs = new List<RecipeIngredient>();
		if (recipe?.inputs == null || recipe.inputs.Count == 0) return false;
		Dictionary<int, float> totals = new Dictionary<int, float>();
		List<int> order = new List<int>();
		for (int i = 0; i < recipe.inputs.Count; i++)
		{
			RecipeIngredient input = recipe.inputs[i];
			if (input.goodsId < 0 || input.goodsId == recipe.outputGoodsId
				|| !IsFinite(input.amount) || input.amount <= 0f)
			{
				inputs.Clear();
				return false;
			}
			if (!totals.ContainsKey(input.goodsId)) order.Add(input.goodsId);
			float total = totals.GetValueOrDefault(input.goodsId, 0f) + input.amount;
			if (!IsFinite(total) || total <= 0f)
			{
				inputs.Clear();
				return false;
			}
			totals[input.goodsId] = total;
		}
		for (int i = 0; i < order.Count; i++)
		{
			int goodsId = order[i];
			inputs.Add(new RecipeIngredient { goodsId = goodsId, amount = totals[goodsId] });
		}
		return inputs.Count > 0;
	}

	private static Dictionary<int, float> CaptureStocks(Dictionary<int, float> inventory, List<int> goodsIds)
	{
		Dictionary<int, float> snapshot = new Dictionary<int, float>();
		foreach (int goodsId in goodsIds)
			if (!snapshot.ContainsKey(goodsId) && inventory.TryGetValue(goodsId, out float amount))
				snapshot.Add(goodsId, amount);
		return snapshot;
	}

	private static void RestoreStocks(Dictionary<int, float> inventory, List<int> goodsIds,
		Dictionary<int, float> snapshot)
	{
		foreach (int goodsId in goodsIds)
		{
			if (snapshot.TryGetValue(goodsId, out float amount)) inventory[goodsId] = amount;
			else inventory.Remove(goodsId);
		}
	}

	private static bool TryCraftCore(SettlementMarket market, GoodsRecipe recipe, out float produced,
		InnovationTree innovations, int realmId, Func<int, bool> hasBuilding, bool hasRiver, bool enforceGates)
	{
		produced = 0f;
		if (market == null || !IsValidOutput(recipe)) return false;
		int outputGoodsId = recipe.outputGoodsId;
		if (!TryAggregateInputs(recipe, out List<RecipeIngredient> inputs)) return false;
		if (enforceGates && !PassesGates(recipe, innovations, realmId, hasBuilding, hasRiver)) return false;
		foreach (RecipeIngredient input in inputs)
		{
			float stock = market.GetStock(input.goodsId);
			if (!IsFinite(stock) || stock < 0f || stock + 0.0001f < input.amount) return false;
		}
		float totalStock = market.TotalStock();
		if (!IsFinite(totalStock) || !IsFinite(market.capacity)
			|| totalStock + recipe.outputAmount > market.capacity + 0.0001f) return false;

		List<int> affectedIds = new List<int>(inputs.Count + 1);
		foreach (RecipeIngredient input in inputs) affectedIds.Add(input.goodsId);
		affectedIds.Add(outputGoodsId);
		Dictionary<int, float> before = CaptureStocks(market.inventory, affectedIds);
		foreach (RecipeIngredient input in inputs)
		{
			if (market.TryTake(input.goodsId, input.amount)) continue;
			RestoreStocks(market.inventory, affectedIds, before);
			return false;
		}
		if (!market.AddStock(outputGoodsId, recipe.outputAmount))
		{
			RestoreStocks(market.inventory, affectedIds, before);
			return false;
		}
		produced = recipe.outputAmount;
		if (innovations != null && recipe.requiredInnovation > 0)
		{
			InnovationDef def = innovations.GetInnovation(recipe.requiredInnovation);
			if (def != null) innovations.AddPractice(realmId, def.field, produced * 0.1f);
		}
		return true;
	}
}
}
