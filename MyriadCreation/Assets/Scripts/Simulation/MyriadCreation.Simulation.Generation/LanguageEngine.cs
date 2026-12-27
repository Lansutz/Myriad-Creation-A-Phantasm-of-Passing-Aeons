using System;
using System.Collections.Generic;
using MyriadCreation.Content.Modding;

namespace MyriadCreation.Simulation.Generation
{
/// <summary>一个语言在运行时编译出的只读画像：是否可用、能覆盖哪些命名域、加载期校验发现的问题。</summary>
public sealed class LanguageProfile
{
	public LanguageDef Language { get; private set; }

	public string LanguageId { get; private set; }

	/// <summary>至少有一个通过 NameGrammar.ValidateFormat 的格式时才算可用；不可用语言由引擎回退到默认语言。</summary>
	public bool IsUsable { get; private set; }

	/// <summary>通过校验的格式覆盖的命名域（person / settlement / goods 等）。</summary>
	public List<string> SupportedScopes { get; private set; }

	/// <summary>加载期自动校验发现的问题（带 error:/warning: 前缀）；不阻断加载，由内容层记录。</summary>
	public List<string> Issues { get; private set; }

	internal LanguageProfile(LanguageDef language, string languageId, bool isUsable, List<string> supportedScopes, List<string> issues)
	{
		Language = language;
		LanguageId = languageId;
		IsUsable = isUsable;
		SupportedScopes = supportedScopes;
		Issues = issues;
	}
}

/// <summary>
/// D214：语言学内部引擎门面。把此前分散在 ContentResolvers 查找、NameGrammar / PersonNaming / GoodsNaming / TitleNaming
/// 各静态门面里的语言选择、可用性判断、回退和校验收束到一处：
/// - Initialize 时自动为每个 LanguageDef 编译 LanguageProfile，并选出稳定的默认语言；
/// - 模组语言包由 ContentDefinitionIndex 按稳定 id 合并后，再统一在这里重新编译；
/// - 消费者给出语言 id 或文化绑定的 languageId，由引擎决定使用该语言还是回退到默认语言；
/// - 生成调用仍委托既有 NameGrammar 等门面，保持旧 API 与确定性种子链不变。
/// </summary>
public static class LanguageEngine
{
	private static readonly Dictionary<string, LanguageProfile> _profiles = new Dictionary<string, LanguageProfile>(StringComparer.Ordinal);
	private static readonly List<LanguageProfile> _ordered = new List<LanguageProfile>();

	public static bool IsInitialized { get; private set; }

	public static LanguageDef DefaultLanguage { get; private set; }

	public static int ProfileCount
	{
		get { return _ordered.Count; }
	}

	public static IReadOnlyList<LanguageProfile> Profiles
	{
		get { return _ordered; }
	}

	public static void Reset()
	{
		_profiles.Clear();
		_ordered.Clear();
		DefaultLanguage = null;
		IsInitialized = false;
	}

	/// <summary>
	/// 编译入口。返回所有语言合并后的校验问题（带 languageId 前缀）；无语言时默认语言为 null，不抛异常。
	/// 默认语言取「可用且 languageId 按序最小」者；若都不可用则取 languageId 最小者作为占位。
	/// </summary>
	public static List<string> Initialize(IEnumerable<LanguageDef> languages)
	{
		Reset();
		IsInitialized = true;
		List<string> allIssues = new List<string>();
		if (languages != null)
		{
			foreach (LanguageDef language in languages)
			{
				if (language == null || string.IsNullOrEmpty(language.languageId))
				{
					allIssues.Add("<empty>: error: languageId 缺失，已跳过");
					continue;
				}
				if (_profiles.ContainsKey(language.languageId))
				{
					allIssues.Add(language.languageId + ": error: languageId 重复，已跳过后一份");
					continue;
				}
				LanguageProfile profile = Compile(language);
				_profiles[profile.LanguageId] = profile;
				_ordered.Add(profile);
				for (int i = 0; i < profile.Issues.Count; i++)
				{
					allIssues.Add(profile.LanguageId + ": " + profile.Issues[i]);
				}
			}
		}
		_ordered.Sort((LanguageProfile a, LanguageProfile b) => string.CompareOrdinal(a.LanguageId, b.LanguageId));
		for (int i = 0; i < _ordered.Count; i++)
		{
			LanguageProfile profile = _ordered[i];
			if (profile.IsUsable)
			{
				DefaultLanguage = profile.Language;
				break;
			}
		}
		if (DefaultLanguage == null && _ordered.Count > 0)
		{
			DefaultLanguage = _ordered[0].Language;
		}
		return allIssues;
	}

	/// <summary>按模型编译一份运行时画像（不依赖 Unity 场景，可供 EditMode / verifier 直接调用）。</summary>
	public static LanguageProfile Compile(LanguageDef language)
	{
		List<string> issues = new List<string>();
		List<string> scopes = new List<string>();
		if (language == null || string.IsNullOrEmpty(language.languageId))
		{
			LanguageProfile empty = new LanguageProfile(language, string.Empty, false, scopes, issues);
			issues.Add("error: 语言为空");
			return empty;
		}
		HashSet<string> formatIds = new HashSet<string>(StringComparer.Ordinal);
		int validFormats = 0;
		if (language.nameFormats == null || language.nameFormats.Count == 0)
		{
			issues.Add("warning: 没有姓名格式");
		}
		else
		{
			for (int i = 0; i < language.nameFormats.Count; i++)
			{
				NameFormatDef format = language.nameFormats[i];
				if (format == null || string.IsNullOrEmpty(format.formatId))
				{
					issues.Add("error: 存在空的 formatId");
					continue;
				}
				if (!formatIds.Add(format.formatId))
				{
					issues.Add("error: 格式 id 重复 " + format.formatId);
					continue;
				}
				List<string> formatErrors = NameGrammar.ValidateFormat(format, language);
				if (formatErrors.Count > 0)
				{
					for (int j = 0; j < formatErrors.Count; j++)
					{
						issues.Add("error: 格式 " + format.formatId + ": " + formatErrors[j]);
					}
					continue;
				}
				validFormats++;
				string scope = string.IsNullOrEmpty(format.scope) ? string.Empty : format.scope;
				if (scope.Length > 0 && !scopes.Contains(scope))
				{
					scopes.Add(scope);
				}
			}
		}
		if (validFormats == 0)
		{
			issues.Add("error: 没有任何通过校验的姓名格式");
		}
		HashSet<string> lexiconIds = new HashSet<string>(StringComparer.Ordinal);
		if (language.lexicon != null)
		{
			for (int i = 0; i < language.lexicon.Count; i++)
			{
				LexemeDef lexeme = language.lexicon[i];
				if (lexeme == null || string.IsNullOrEmpty(lexeme.conceptId))
				{
					issues.Add("error: 词库存在空 conceptId");
					continue;
				}
				if (!lexiconIds.Add(lexeme.conceptId))
				{
					issues.Add("error: 词库 conceptId 重复 " + lexeme.conceptId);
				}
				if (string.IsNullOrEmpty(lexeme.form))
				{
					issues.Add("warning: 词位形式为空 " + lexeme.conceptId);
				}
			}
		}
		HashSet<string> titleIds = new HashSet<string>(StringComparer.Ordinal);
		if (language.titleForms != null)
		{
			for (int i = 0; i < language.titleForms.Count; i++)
			{
				TitleFormDef form = language.titleForms[i];
				if (form == null || string.IsNullOrEmpty(form.titleId))
				{
					issues.Add("error: 头衔词形缺少 titleId");
					continue;
				}
				if (!titleIds.Add(form.titleId))
				{
					issues.Add("error: 头衔词形 titleId 重复 " + form.titleId);
				}
				if (string.IsNullOrEmpty(form.word))
				{
					issues.Add("warning: 头衔词形为空 " + form.titleId);
				}
			}
		}
		scopes.Sort(StringComparer.Ordinal);
		return new LanguageProfile(language, language.languageId, validFormats > 0, scopes, issues);
	}

	public static LanguageProfile GetProfile(string languageId)
	{
		if (string.IsNullOrEmpty(languageId))
		{
			return null;
		}
		LanguageProfile profile;
		return _profiles.TryGetValue(languageId, out profile) ? profile : null;
	}

	public static bool TryGetProfile(string languageId, out LanguageProfile profile)
	{
		profile = null;
		if (string.IsNullOrEmpty(languageId))
		{
			return false;
		}
		return _profiles.TryGetValue(languageId, out profile);
	}

	/// <summary>精确按 id 找语言，不经回退；供需要区分「存在但不可用」的调用方使用。</summary>
	public static bool TryResolveLanguage(string languageId, out LanguageDef language)
	{
		language = null;
		LanguageProfile profile;
		if (string.IsNullOrEmpty(languageId) || !_profiles.TryGetValue(languageId, out profile))
		{
			return false;
		}
		language = profile.Language;
		return language != null;
	}

	/// <summary>
	/// 按语言 id 解析可生成语言；id 不存在或该语言没有通过校验的格式时回退到 DefaultLanguage。
	/// usedFallback 为 true 表示返回的是默认语言而非请求的语言。引擎尚未 Initialize 时返回 null。
	/// </summary>
	public static LanguageDef ResolveLanguageOrFallback(string languageId, out bool usedFallback)
	{
		usedFallback = false;
		if (!IsInitialized)
		{
			return null;
		}
		LanguageProfile profile;
		if (!string.IsNullOrEmpty(languageId) && _profiles.TryGetValue(languageId, out profile) && profile.IsUsable)
		{
			return profile.Language;
		}
		if (DefaultLanguage == null)
		{
			return null;
		}
		usedFallback = true;
		return DefaultLanguage;
	}

	public static bool TryResolveOrFallback(string languageId, out LanguageDef language)
	{
		bool usedFallback;
		language = ResolveLanguageOrFallback(languageId, out usedFallback);
		return language != null;
	}

	/// <summary>
	/// 文化绑定入口：由调用方提供 cultureId → languageId 的查询，不在引擎内硬编码任何文明/文化分支。
	/// 文化缺失、语言缺失或语言不可用时统一回退到 DefaultLanguage。
	/// </summary>
	public static LanguageDef ResolveLanguageForCulture(int cultureId, Func<int, string> cultureLanguageLookup, out bool usedFallback)
	{
		string languageId = cultureLanguageLookup != null ? cultureLanguageLookup(cultureId) : null;
		return ResolveLanguageOrFallback(languageId, out usedFallback);
	}

	/// <summary>当前语言是否被引擎认定为可生成；引擎未初始化时按旧静态门面的能力做保守判断。</summary>
	public static bool IsUsable(LanguageDef language)
	{
		if (language == null)
		{
			return false;
		}
		if (!IsInitialized)
		{
			return PersonNaming.HasPersonFormat(language);
		}
		LanguageProfile profile;
		return !string.IsNullOrEmpty(language.languageId)
			&& _profiles.TryGetValue(language.languageId, out profile)
			&& profile.IsUsable;
	}

	/// <summary>统一命名入口：按 scope 走 NameGrammar，并在语言为空/不可用时回退到默认语言。</summary>
	public static string Generate(LanguageDef language, string scope, NameGrammarContext ctx, Random rng, out List<string> errors)
	{
		errors = new List<string>();
		if (string.IsNullOrEmpty(scope))
		{
			errors.Add("缺少命名域");
			return string.Empty;
		}
		if (rng == null)
		{
			errors.Add("缺少随机源");
			return string.Empty;
		}
		LanguageDef chosen = ResolveForUse(language);
		if (chosen == null)
		{
			errors.Add("缺少语言");
			return string.Empty;
		}
		if (ctx == null)
		{
			ctx = new NameGrammarContext();
		}
		ctx.language = chosen;
		return NameGrammar.Generate(scope, chosen, ctx, rng, out errors);
	}

	/// <summary>人物名入口：自动回退后委托 PersonNaming.TryGenerate，返回 given/family 与错误。</summary>
	public static bool TryGeneratePerson(LanguageDef language, bool isMale, NameGrammarContext ctx, Random rng, out string given, out string family, out List<string> errors)
	{
		given = string.Empty;
		family = string.Empty;
		errors = new List<string>();
		if (rng == null)
		{
			errors.Add("缺少随机源");
			return false;
		}
		LanguageDef chosen = ResolveForUse(language);
		if (chosen == null)
		{
			errors.Add("缺少语言");
			return false;
		}
		if (ctx == null)
		{
			ctx = new NameGrammarContext();
		}
		ctx.isMale = isMale;
		ctx.language = chosen;
		return PersonNaming.TryGenerate(chosen, isMale, ctx, rng, out given, out family, out errors);
	}

	/// <summary>聚落名入口：走 settlement 命名域与 place:primary 后缀语义。</summary>
	public static string GenerateSettlement(LanguageDef language, string suffixSemantic, Random rng, out List<string> errors)
	{
		NameGrammarContext ctx = new NameGrammarContext
		{
			placeSuffixSemantic = string.IsNullOrEmpty(suffixSemantic) ? "home" : suffixSemantic
		};
		return Generate(language, NamingScopes.Settlement, ctx, rng, out errors);
	}

	/// <summary>物产名入口：优先请求语言；语言不可用或该语言生成失败时，若默认语言不同则自动用默认语言重试一次。</summary>
	public static string GenerateGoods(LanguageDef language, string goodsConceptId, Random rng, out List<string> errors, string origin = null)
	{
		errors = new List<string>();
		if (rng == null)
		{
			errors.Add("缺少随机源");
			return string.Empty;
		}
		LanguageDef chosen = ResolveForUse(language);
		if (chosen == null)
		{
			errors.Add("缺少语言");
			return string.Empty;
		}
		string result = GoodsNaming.Generate(chosen, goodsConceptId, rng, out errors, origin);
		if (!string.IsNullOrEmpty(result))
		{
			return result;
		}
		if (IsInitialized && DefaultLanguage != null && !ReferenceEquals(chosen, DefaultLanguage)
			&& GoodsNaming.IsNameableGoodsConcept(goodsConceptId))
		{
			List<string> fallbackErrors;
			string retry = GoodsNaming.Generate(DefaultLanguage, goodsConceptId, rng, out fallbackErrors, origin);
			if (!string.IsNullOrEmpty(retry))
			{
				errors = fallbackErrors;
				return retry;
			}
		}
		return string.Empty;
	}

	/// <summary>头衔称谓入口：语言为空/不可用时回退默认语言，再交给 TitleNaming 拼装。</summary>
	public static string ComposeTitle(LanguageDef language, string baseName, string titleId, string canonicalWord)
	{
		LanguageDef chosen = ResolveForUse(language);
		return TitleNaming.ComposeRulerTitle(baseName, titleId, canonicalWord, chosen);
	}

	private static LanguageDef ResolveForUse(LanguageDef language)
	{
		if (!IsInitialized)
		{
			return language;
		}
		if (language == null)
		{
			return DefaultLanguage;
		}
		LanguageProfile profile;
		if (!string.IsNullOrEmpty(language.languageId)
			&& _profiles.TryGetValue(language.languageId, out profile)
			&& profile.IsUsable)
		{
			return language;
		}
		return DefaultLanguage;
	}
}
}