using System.Collections.Generic;
using MyriadCreation.Content.Modding;

namespace MyriadCreation.Simulation.Generation
{
/// <summary>
/// D211：物产命名消费者。物产名 = 词库词形（goods:primary）+ 可选产地/限定词（goods:origin），
/// 完全走 NameGrammar 的 goods 格式与语义目录 goods 命名空间，不在代码里拼中文或硬编码货物名。
/// </summary>
public static class GoodsNaming
{
	/// <summary>判断概念是否属于可命名的 goods 命名空间；目录未载入时只做非空检查。</summary>
	public static bool IsNameableGoodsConcept(string conceptId)
	{
		if (string.IsNullOrEmpty(conceptId))
		{
			return false;
		}
		if (!SemanticConceptCatalog.IsLoaded)
		{
			return true;
		}
		SemanticConceptDef def;
		return SemanticConceptCatalog.TryGet(conceptId, out def)
			&& def != null
			&& def.IsNameable
			&& def.nameScopes != null
			&& def.nameScopes.Contains(NamingScopes.Goods);
	}

	/// <summary>
	/// 为某个物产概念生成合法名称；origin 可选（通常传产地聚落名/市场名）。
	/// 返回空串时 errors 说明原因（缺语言、概念不在 goods 命名空间、语言缺格式/词形等）。
	/// </summary>
	public static string Generate(LanguageDef language, string goodsConceptId, System.Random rng, out List<string> errors, string origin = null)
	{
		errors = new List<string>();
		if (language == null)
		{
			errors.Add("缺少语言");
			return string.Empty;
		}
		if (!IsNameableGoodsConcept(goodsConceptId))
		{
			errors.Add("概念不在 goods 命名空间: " + goodsConceptId);
			return string.Empty;
		}
		NameGrammarContext ctx = new NameGrammarContext
		{
			language = language,
			goodsConceptId = goodsConceptId,
			goodsOrigin = string.IsNullOrEmpty(origin) ? string.Empty : origin.Trim()
		};
		string name = NameGrammar.Generate(NamingScopes.Goods, language, ctx, rng, out errors);
		if (errors.Count > 0)
		{
			return string.Empty;
		}
		return name ?? string.Empty;
	}

	/// <summary>供动态货品等调用方使用的确定性种子派生（同输入同结果）。</summary>
	public static System.Random CreateRng(int seedA, int seedB, int salt)
	{
		return MyriadCreation.Core.DeterministicRandom.Create(seedA, seedB, salt);
	}
}
}
