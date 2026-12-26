using System.Collections.Generic;
using MyriadCreation.Content.Modding;
using MyriadCreation.Content.Definitions;

namespace MyriadCreation.Simulation.Generation
{
public static class PlaceNameGenerator
{
	private static readonly Dictionary<string, HashSet<string>> AllowedSuffixes = new Dictionary<string, HashSet<string>>
	{
		{
			"mountain",
			new HashSet<string> { "city", "fort", "region", "home" }
		},
		{
			"plain",
			new HashSet<string> { "city", "region", "home" }
		},
		{
			"cliff",
			new HashSet<string> { "city", "fort", "region" }
		},
		{
			"valley",
			new HashSet<string> { "city", "region", "home" }
		},
		{
			"coast",
			new HashSet<string> { "city", "port", "region" }
		},
		{
			"river",
			new HashSet<string> { "city", "port", "region", "home" }
		},
		{
			"sea",
			new HashSet<string> { "port", "region" }
		},
		{
			"hill",
			new HashSet<string> { "city", "fort", "region", "home" }
		},
		{
			"desert",
			new HashSet<string> { "city", "region" }
		},
		{
			"highland",
			new HashSet<string> { "fort", "region", "home" }
		}
	};

	public static string FindWord(List<PlaceSuffixDef> words, string semantic)
	{
		if (words == null)
		{
			return "";
		}
		foreach (PlaceSuffixDef word in words)
		{
			if (word.semantic == semantic)
			{
				return word.word;
			}
		}
		return "";
	}

	public static bool CanCombine(string stemSemantic, string suffixSemantic)
	{
		switch (suffixSemantic)
		{
		case "region":
		case "home":
			return true;
		case "founded":
			return true;
		default:
		{
			if (!AllowedSuffixes.TryGetValue(stemSemantic, out var value))
			{
				return false;
			}
			return value.Contains(suffixSemantic);
		}
		}
	}

	public static string Combine(string stemWord, string suffixWord, string stemSemantic, string suffixSemantic)
	{
		if (string.IsNullOrEmpty(stemWord) || string.IsNullOrEmpty(suffixWord))
		{
			return "";
		}
		if (!CanCombine(stemSemantic, suffixSemantic))
		{
			return "";
		}
		return stemWord + suffixWord;
	}

	/// <summary>
	/// 取某地貌语义的词干词形：语义概念目录已载入且该地貌概念在 settlement 域可具名时，从语言词库(lexicon)取词形；
	/// 否则回退到语言旧字段 terrainWords（旧内容与测试语言仍走这条）。
	/// </summary>
	public static string FindTerrainWord(LanguageDef lang, string semantic)
	{
		if (lang == null)
		{
			return "";
		}
		if (SemanticConceptCatalog.IsLoaded)
		{
			IReadOnlyList<SemanticConceptDef> all = SemanticConceptCatalog.All;
			for (int i = 0; i < all.Count; i++)
			{
				SemanticConceptDef def = all[i];
				if (def.anchorKind != "terrain" || def.anchorId != semantic)
				{
					continue;
				}
				if (def.IsNameable && def.nameScopes != null && def.nameScopes.Contains(NamingScopes.Settlement))
				{
					string form = FindLexiconForm(lang, def.conceptId);
					if (form.Length > 0)
					{
						return form;
					}
				}
				break;
			}
		}
		return FindWord(lang.terrainWords, semantic);
	}

	/// <summary>取该语言词库里某概念 ID 的词形；没有返回 ""。</summary>
	public static string FindLexiconForm(LanguageDef lang, string conceptId)
	{
		if (lang == null || lang.lexicon == null || string.IsNullOrEmpty(conceptId))
		{
			return "";
		}
		for (int i = 0; i < lang.lexicon.Count; i++)
		{
			LexemeDef lexeme = lang.lexicon[i];
			if (lexeme != null && lexeme.conceptId == conceptId && !string.IsNullOrEmpty(lexeme.form))
			{
				return lexeme.form;
			}
		}
		return "";
	}

	/// <summary>
	/// 按语义概念的命名权重(nameWeight)在该语言可用地貌词里加权抽一个：必须能配 suffixSemantic 且在该语言词库/旧字段里有词形。
	/// 目录未载入时退回遍历 terrainWords（权重均 1）。没有候选返回 ""。
	/// </summary>
	public static string PickTerrainSemantic(LanguageDef lang, string suffixSemantic, System.Random rng)
	{
		if (lang == null)
		{
			return "";
		}
		rng = rng ?? new System.Random(0);
		List<string> candidates = new List<string>();
		List<int> weights = new List<int>();
		int total = 0;
		if (SemanticConceptCatalog.IsLoaded)
		{
			IReadOnlyList<SemanticConceptDef> all = SemanticConceptCatalog.All;
			for (int i = 0; i < all.Count; i++)
			{
				SemanticConceptDef def = all[i];
				if (def.anchorKind != "terrain" || def.nameWeight <= 0 || !def.IsNameable || def.nameScopes == null || !def.nameScopes.Contains(NamingScopes.Settlement))
				{
					continue;
				}
				if (!CanCombine(def.anchorId, suffixSemantic) || FindTerrainWord(lang, def.anchorId).Length == 0)
				{
					continue;
				}
				candidates.Add(def.anchorId);
				weights.Add(def.nameWeight);
				total += def.nameWeight;
			}
		}
		else if (lang.terrainWords != null)
		{
			for (int i = 0; i < lang.terrainWords.Count; i++)
			{
				PlaceSuffixDef word = lang.terrainWords[i];
				if (word == null || string.IsNullOrEmpty(word.word) || string.IsNullOrEmpty(word.semantic) || !CanCombine(word.semantic, suffixSemantic))
				{
					continue;
				}
				candidates.Add(word.semantic);
				weights.Add(1);
				total++;
			}
		}
		if (total <= 0)
		{
			return "";
		}
		int roll = rng.Next(total);
		for (int j = 0; j < candidates.Count; j++)
		{
			roll -= weights[j];
			if (roll < 0)
			{
				return candidates[j];
			}
		}
		return candidates[candidates.Count - 1];
	}

	/// <summary>
	/// 从语言自动组一个聚落名：按 nameWeight 抽地貌词干再拼 suffixSemantic 的后缀词；抽不到或组合非法返回 ""。
	/// </summary>
	public static string GenerateFromLanguage(LanguageDef lang, string suffixSemantic, System.Random rng)
	{
		if (lang == null)
		{
			return "";
		}
		string suffixWord = FindWord(lang.placeSuffixes, suffixSemantic);
		if (string.IsNullOrEmpty(suffixWord))
		{
			return "";
		}
		string stemSemantic = PickTerrainSemantic(lang, suffixSemantic, rng);
		if (string.IsNullOrEmpty(stemSemantic))
		{
			return "";
		}
		return Combine(FindTerrainWord(lang, stemSemantic), suffixWord, stemSemantic, suffixSemantic);
	}

	public static string Generate(string stemSemantic, string suffixSemantic, LanguageDef lang)
	{
		if (lang == null)
		{
			return "";
		}
		string text = FindTerrainWord(lang, stemSemantic);
		string text2 = FindWord(lang.placeSuffixes, suffixSemantic);
		if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(text2))
		{
			return "";
		}
		if (!CanCombine(stemSemantic, suffixSemantic))
		{
			return "";
		}
		return text + text2;
	}

	public static string FounderCity(string founderName, LanguageDef lang)
	{
		if (string.IsNullOrEmpty(founderName) || lang == null)
		{
			return "";
		}
		string text = FindWord(lang.placeSuffixes, "city");
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		return founderName + text;
	}
}
}
