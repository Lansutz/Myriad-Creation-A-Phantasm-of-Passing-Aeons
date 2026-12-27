using System;
using System.Collections.Generic;
using System.Text;
using MyriadCreation.Content.Modding;

namespace MyriadCreation.Simulation.Generation
{
/// <summary>
/// 姓名语法：把 NameFormatDef（槽位模板）与语言词池/词库/亲属上下文组合成合法姓名，并校验一组槽位取值是否合法。
/// 纯函数、不依赖 Unity 状态；同 seed 的 Random 必得同结果。
/// </summary>
public static class NameGrammar
{
	/// <summary>角色序列是否与格式模板的槽位序列吻合（允许可选槽缺席与 maxCount 次重复）。</summary>
	public static bool StructureMatches(NameFormatDef format, IList<string> roles)
	{
		if (format == null || format.slots == null || roles == null)
		{
			return false;
		}
		int[] mapping = new int[roles.Count];
		return MatchFrom(format.slots, roles, 0, 0, mapping);
	}

	/// <summary>按格式槽位顺序把取值用各槽的 separator 拼成显示名；空值槽跳过。</summary>
	public static string Compose(NameFormatDef format, IList<string> values)
	{
		if (format == null || format.slots == null || values == null)
		{
			return string.Empty;
		}
		StringBuilder sb = new StringBuilder();
		int n = Math.Min(format.slots.Count, values.Count);
		for (int i = 0; i < n; i++)
		{
			string value = values[i] ?? string.Empty;
			if (value.Length == 0)
			{
				continue;
			}
			if (sb.Length > 0)
			{
				string sep = format.slots[i] != null ? format.slots[i].separator : format.separator;
				if (!string.IsNullOrEmpty(sep))
				{
					sb.Append(sep);
				}
			}
			sb.Append(value);
		}
		return sb.ToString();
	}

	/// <summary>校验格式定义本身（加载期/测试期使用）。返回违规列表，空表 = 合法。</summary>
	public static List<string> ValidateFormat(NameFormatDef format, LanguageDef language)
	{
		List<string> errors = new List<string>();
		if (format == null)
		{
			errors.Add("格式为 null");
			return errors;
		}
		if (string.IsNullOrEmpty(format.formatId))
		{
			errors.Add("formatId 为空");
		}
		if (!NamingScopes.IsValid(format.scope))
		{
			errors.Add("未知命名域 " + format.scope);
		}
		if (!IsKnownGender(format.gender))
		{
			errors.Add("未知性别 " + format.gender);
		}
		if (format.slots == null || format.slots.Count == 0)
		{
			errors.Add("slots 为空");
			return errors;
		}
		bool hasRequired = false;
		int givenSlots = 0;
		for (int i = 0; i < format.slots.Count; i++)
		{
			NameSlotDef slot = format.slots[i];
			if (slot == null)
			{
				errors.Add("槽位 " + i + " 为 null");
				continue;
			}
			if (!NameSlotRoles.IsValid(slot.role))
			{
				errors.Add("槽位 " + i + " 未知角色 " + slot.role);
			}
			if (!IsKnownGender(slot.gender))
			{
				errors.Add("槽位 " + i + " 未知性别 " + slot.gender);
			}
			if (slot.maxCount < 1 || slot.maxCount > 8)
			{
				errors.Add("槽位 " + i + " maxCount 越界 " + slot.maxCount);
			}
			if (!string.IsNullOrEmpty(slot.suffix))
			{
				if (slot.suffix.Length > 12)
				{
					errors.Add("槽位 " + i + " suffix 过长 " + slot.suffix);
				}
				if (slot.suffix.Trim().Length != slot.suffix.Length)
				{
					errors.Add("槽位 " + i + " suffix 不能含空白");
				}
			}
			// D210：派生方式 none / suffix / root / truncate；suffix 派生必须有后缀，root/truncate 不接受 compound 整体。
			if (!NameDerivations.IsValid(slot.derivation))
			{
				errors.Add("槽位 " + i + " 未知派生方式 " + slot.derivation);
			}
			else
			{
				string derivation = NameDerivations.Effective(slot.derivation, slot.suffix);
				if (derivation == NameDerivations.Suffix && string.IsNullOrEmpty(slot.suffix))
				{
					errors.Add("槽位 " + i + " 派生方式 suffix 缺少 suffix 文本");
				}
				if ((derivation == NameDerivations.Root || derivation == NameDerivations.Truncate)
					&& (slot.source ?? string.Empty).StartsWith("compound:", StringComparison.Ordinal))
				{
					errors.Add("槽位 " + i + " 派生方式 " + derivation + " 不能用于 compound 整体");
				}
			}
			string sourceError;
			if (!ValidateSource(slot.source, language, out sourceError))
			{
				errors.Add("槽位 " + i + " " + sourceError);
			}
			if (slot.required)
			{
				hasRequired = true;
			}
			if (slot.role == NameSlotRoles.Given)
			{
				givenSlots++;
			}
		}
		if (!hasRequired)
		{
			errors.Add("格式没有必填槽位");
		}
		if (format.scope == NamingScopes.Person && givenSlots != 1)
		{
			errors.Add("人名格式必须恰好有一个 given 槽位（现有 " + givenSlots + "）");
		}
		// D207：声明了格式原型的，必须与原型目录一致（原型目录未加载时跳过，保持纯逻辑可测）。
		if (!string.IsNullOrEmpty(format.archetypeId) && NameFormatArchetypeCatalog.IsLoaded)
		{
			if (!NameFormatArchetypeCatalog.Contains(format.archetypeId))
			{
				errors.Add("未知格式原型 " + format.archetypeId);
			}
			else if (!NameFormatArchetypeCatalog.Matches(format.archetypeId, format))
			{
				errors.Add("格式不符合原型 " + format.archetypeId);
			}
		}
		return errors;
	}

	/// <summary>
	/// 取词来源（pool:xxx / lexicon:conceptId / kin:xxx / title:titleId / office:conceptId / nature:conceptId / compound:a+b+...）是否可用。
	/// title 是「头衔变名字」的语素：取该语言 titleForms 里对应头衔的词形（如 Laethis 的 title_king → Rik）。
	/// compound 把多段来源拼成一个复合语素串（双词干名、神名式祈愿名、行辈字+名等），段间不加分隔符，最多 4 段且不可嵌套。
	/// </summary>
	public static bool ValidateSource(string source, LanguageDef language, out string error)
	{
		return ValidateSourceInternal(source, language, false, out error);
	}

	/// <summary>
	/// D209：office:&lt;概念&gt; / nature:&lt;概念&gt; 是宗教语素来源，只允许出现在 compound 段里。
	/// 它们读语言词库为该神职/神格概念提供的词形；概念仍不进入语义目录的命名空间（可命名 86 不变）。
	/// </summary>
	private static bool ValidateSourceInternal(string source, LanguageDef language, bool inCompound, out string error)
	{
		error = null;
		if (string.IsNullOrEmpty(source))
		{
			error = "source 为空";
			return false;
		}
		int colon = source.IndexOf(':');
		if (colon <= 0)
		{
			error = "source 缺少前缀 " + source;
			return false;
		}
		string kind = source.Substring(0, colon);
		string arg = source.Substring(colon + 1);
		if (arg.Length == 0)
		{
			error = "source 参数为空 " + source;
			return false;
		}
		if (kind == "compound")
		{
			List<string> parts;
			string splitError;
			if (!SplitCompound(arg, out parts, out splitError))
			{
				error = splitError + " " + source;
				return false;
			}
			for (int i = 0; i < parts.Count; i++)
			{
				string partError;
				if (!ValidateSourceInternal(parts[i], language, true, out partError))
				{
					error = "compound 第 " + (i + 1) + " 段：" + partError;
					return false;
				}
			}
			return true;
		}
		if (kind == "pool")
		{
			if (arg != "given" && arg != "family" && arg != "city")
			{
				error = "未知词池 " + arg;
				return false;
			}
			if (language != null)
			{
				if (arg == "given" && (language.maleNames == null || language.maleNames.Count == 0 || language.femaleNames == null || language.femaleNames.Count == 0))
				{
					error = "语言缺少 given 词池";
					return false;
				}
				if (arg == "family" && (language.familyNames == null || language.familyNames.Count == 0))
				{
					error = "语言缺少 family 词池";
					return false;
				}
				if (arg == "city" && (language.cityNames == null || language.cityNames.Count == 0))
				{
					error = "语言缺少 city 词池";
					return false;
				}
			}
			return true;
		}
		if (kind == "lexicon")
		{
			if (SemanticConceptCatalog.IsLoaded && !SemanticConceptCatalog.Contains(arg))
			{
				error = "lexicon 概念不存在于语义目录 " + arg;
				return false;
			}
			if (SemanticConceptCatalog.IsLoaded && !SemanticConceptCatalog.IsNameable(arg))
			{
				error = "lexicon 概念未进入命名空间（无模拟锚点或未声明 nameScopes）" + arg;
				return false;
			}
			if (language != null)
			{
				bool found = false;
				if (language.lexicon != null)
				{
					for (int i = 0; i < language.lexicon.Count; i++)
					{
						if (language.lexicon[i] != null && language.lexicon[i].conceptId == arg)
						{
							found = true;
							break;
						}
					}
				}
				if (!found)
				{
					error = "语言词库缺少概念 " + arg;
					return false;
				}
			}
			return true;
		}
		if (kind == "office" || kind == "nature")
		{
			if (!inCompound)
			{
				error = "office/nature 来源只允许出现在 compound 复合语素中 " + source;
				return false;
			}
			string prefix = kind == "office" ? "society.belief.office." : "society.belief.nature.";
			if (!arg.StartsWith(prefix, StringComparison.Ordinal))
			{
				error = kind + " 语素必须是 " + prefix + "* 概念 " + arg;
				return false;
			}
			if (SemanticConceptCatalog.IsLoaded)
			{
				if (!SemanticConceptCatalog.Contains(arg))
				{
					error = kind + " 概念不存在于语义目录 " + arg;
					return false;
				}
				if (SemanticConceptCatalog.IsNameable(arg))
				{
					error = kind + " 概念不应进入命名空间 " + arg;
					return false;
				}
				if (SemanticConceptCatalog.GetChildren(arg).Count > 0)
				{
					error = kind + " 语素不能是分类节点，必须是叶子 " + arg;
					return false;
				}
			}
			if (language != null && FindDeityForm(language, arg).Length == 0)
			{
				error = "语言词库缺少神职/神格词形 " + arg;
				return false;
			}
			return true;
		}
		if (kind == "title")
		{
			if (language != null && FindTitleWord(language, arg).Length == 0)
			{
				error = "语言缺少头衔词形 " + arg;
				return false;
			}
			return true;
		}
		if (kind == "kin")
		{
			if (arg == "father.given" || arg == "mother.given" || arg == "father.family" || arg == "mother.family" || arg == "self.family" || arg == "parent.clan")
			{
				return true;
			}
			error = "未知亲属来源 " + arg;
			return false;
		}
		if (kind == "scope")
		{
			if (!NamingScopes.IsValid(arg))
			{
				error = "未知命名域 " + arg;
				return false;
			}
			if (SemanticConceptCatalog.IsLoaded && SemanticConceptCatalog.GetByScope(arg).Count == 0)
			{
				error = "语义目录命名域为空 " + arg;
				return false;
			}
			if (language != null && !HasAnyScopeForm(language, arg))
			{
				error = "语言词库没有任何 " + arg + " 命名域词形";
				return false;
			}
			return true;
		}
		if (kind == "goods")
		{
			if (arg != "primary" && arg != "origin")
			{
				error = "未知物产来源参数 " + arg;
				return false;
			}
			if (arg == "primary")
			{
				if (SemanticConceptCatalog.IsLoaded && SemanticConceptCatalog.GetByScope(NamingScopes.Goods).Count == 0)
				{
					error = "语义目录没有 goods 命名域概念";
					return false;
				}
				if (language != null && !HasAnyScopeForm(language, NamingScopes.Goods))
				{
					error = "语言词库没有任何 goods 命名域词形";
					return false;
				}
			}
			return true;
		}
		if (kind == "place")
		{
			if (arg != "primary" && language != null && PlaceNameGenerator.FindWord(language.placeSuffixes, arg).Length == 0)
			{
				error = "语言缺少地名后缀词 " + arg;
				return false;
			}
			if (arg == "primary" && language != null && (language.placeSuffixes == null || language.placeSuffixes.Count == 0))
			{
				error = "语言缺少地名后缀词表";
				return false;
			}
			return true;
		}
		error = "未知 source 类型 " + kind;
		return false;
	}

	/// <summary>
	/// 校验一次人名组合是否合法：槽位顺序、必填、性别一致、词池/词库归属、亲属继承值、避讳与同辈重名。
	/// roles 与 values 等长且按显示顺序排列；可选槽取空串。
	/// </summary>
	public static List<string> ValidatePersonName(NameFormatDef format, IList<string> roles, IList<string> values, NameGrammarContext ctx)
	{
		List<string> errors = new List<string>();
		if (format == null)
		{
			errors.Add("格式为 null");
			return errors;
		}
		if (roles == null || values == null)
		{
			errors.Add("roles/values 为 null");
			return errors;
		}
		if (roles.Count != values.Count)
		{
			errors.Add("槽位数与取值数不一致");
			return errors;
		}
		if (ctx == null)
		{
			ctx = new NameGrammarContext();
		}
		int[] mapping = new int[roles.Count];
		if (!MatchFrom(format.slots ?? new List<NameSlotDef>(), roles, 0, 0, mapping))
		{
			errors.Add("槽位顺序不符合格式模板 " + format.formatId);
			return errors;
		}
		for (int i = 0; i < roles.Count; i++)
		{
			NameSlotDef slot = format.slots[mapping[i]];
			string value = values[i] ?? string.Empty;
			if (value.Trim().Length == 0)
			{
				if (slot.required)
				{
					errors.Add("必填槽位为空：" + slot.role);
				}
				continue;
			}
			if (slot.gender == "male" && !ctx.isMale)
			{
				errors.Add("槽位 " + slot.role + " 仅限男性");
			}
			if (slot.gender == "female" && ctx.isMale)
			{
				errors.Add("槽位 " + slot.role + " 仅限女性");
			}
			string valueError;
			if (!ValidateSlotValue(slot, value, ctx, out valueError))
			{
				errors.Add(valueError);
			}
			if (slot.role == NameSlotRoles.Given || slot.role == NameSlotRoles.Generation)
			{
				// 避讳作用于整个个人名（含行辈字，如汉语通字）；同辈重名只约束 given
				if (!string.IsNullOrEmpty(ctx.tabooCharacters) && SharesCharacter(value, ctx.tabooCharacters))
				{
					errors.Add("名「" + value + "」含避讳字");
				}
			}
			if (slot.role == NameSlotRoles.Given && ctx.siblingGivenNames != null && ctx.siblingGivenNames.Contains(value))
			{
				errors.Add("名「" + value + "」与同辈同名");
			}
		}
		string given = FirstValue(roles, values, NameSlotRoles.Given);
		string family = FirstValue(roles, values, NameSlotRoles.Family);
		if (given.Length > 0 && family.Length > 0 && given == family)
		{
			errors.Add("名与姓相同");
		}
		return errors;
	}

	/// <summary>按格式模板与上下文生成一个名字；返回显示串，errors 非空表示组合不合法。</summary>
	public static string Generate(NameFormatDef format, NameGrammarContext ctx, Random rng, out List<string> errors)
	{
		NameGrammarResult result = GenerateParts(format, ctx, rng);
		errors = result.errors;
		return result.display;
	}

	/// <summary>
	/// D211：按命名域从语言里选主格式并生成一个名字（聚落/物产等非人物消费者用）。
	/// 人物域按 ctx.isMale 过滤性别；非人物域优先取 primary 格式，找不到返回错误。
	/// </summary>
	public static string Generate(string scope, LanguageDef language, NameGrammarContext ctx, Random rng, out List<string> errors)
	{
		errors = new List<string>();
		if (language == null)
		{
			errors.Add("缺少语言");
			return string.Empty;
		}
		if (ctx == null)
		{
			ctx = new NameGrammarContext();
		}
		ctx.language = language;
		string gender = scope == NamingScopes.Person ? (ctx.isMale ? "male" : "female") : "any";
		NameFormatDef format = FindFormat(language, scope, gender);
		if (format == null)
		{
			errors.Add("语言没有可用的 " + scope + " 命名格式");
			return string.Empty;
		}
		return Generate(format, ctx, rng, out errors);
	}

	/// <summary>D211：按域名/性别选格式；优先 primary，其次第一个可用格式。</summary>
	public static NameFormatDef FindFormat(LanguageDef language, string scope, string gender)
	{
		if (language == null || language.nameFormats == null)
		{
			return null;
		}
		NameFormatDef fallback = null;
		for (int i = 0; i < language.nameFormats.Count; i++)
		{
			NameFormatDef format = language.nameFormats[i];
			if (format == null || format.scope != scope)
			{
				continue;
			}
			bool genderOk = gender == "any" || string.IsNullOrEmpty(format.gender) || format.gender == "any" || format.gender == gender;
			if (!genderOk)
			{
				continue;
			}
			if (format.primary)
			{
				return format;
			}
			if (fallback == null)
			{
				fallback = format;
			}
		}
		return fallback;
	}

	/// <summary>
	/// 按格式模板生成一个名字的「分槽结果」：roles/values 按槽位顺序，display 为拼装串，errors 非空表示组合不合法。
	/// Generate 只是它的字符串投影；需要分取某槽（如人物名的 given/family）的消费者用这个方法。
	/// </summary>
	public static NameGrammarResult GenerateParts(NameFormatDef format, NameGrammarContext ctx, Random rng)
	{
		NameGrammarResult result = new NameGrammarResult();
		if (format == null || format.slots == null)
		{
			result.errors.Add("格式为空");
			return result;
		}
		if (ctx == null)
		{
			ctx = new NameGrammarContext();
		}
		rng = rng ?? new Random(0);
		for (int i = 0; i < format.slots.Count; i++)
		{
			NameSlotDef slot = format.slots[i];
			string value = ApplyDerivation(slot, PickValue(slot, ctx, rng), ctx, rng);
			if (string.IsNullOrEmpty(value) && slot.required)
			{
				result.errors.Add("无法为必填槽位取词：" + slot.role + " (" + slot.source + ")");
			}
			result.roles.Add(slot.role);
			result.values.Add(value ?? string.Empty);
		}
		result.errors.AddRange(ValidatePersonName(format, result.roles, result.values, ctx));
		result.display = Compose(format, result.values);
		return result;
	}

	private static string PickValue(NameSlotDef slot, NameGrammarContext ctx, Random rng)
	{
		if (slot == null)
		{
			return string.Empty;
		}
		string source = slot.source ?? string.Empty;
		int colon = source.IndexOf(':');
		string kind = colon > 0 ? source.Substring(0, colon) : source;
		string arg = colon > 0 ? source.Substring(colon + 1) : string.Empty;
		if (kind == "compound")
		{
			List<string> parts;
			string splitError;
			if (!SplitCompound(arg, out parts, out splitError))
			{
				return string.Empty;
			}
			StringBuilder sb = new StringBuilder();
			for (int i = 0; i < parts.Count; i++)
			{
				string piece = PickValue(new NameSlotDef { source = parts[i] }, ctx, rng);
				if (string.IsNullOrEmpty(piece))
				{
					return string.Empty;
				}
				sb.Append(piece);
			}
			return sb.ToString();
		}
		if (kind == "pool")
		{
			if (arg == "given")
			{
				List<string> givenPool = ctx.isMale ? ctx.language?.maleNames : ctx.language?.femaleNames;
				return PickFromPool(givenPool, rng);
			}
			if (arg == "family")
			{
				if (!string.IsNullOrEmpty(ctx.selfFamily))
				{
					return ctx.selfFamily;
				}
				return PickFromPool(ctx.language?.familyNames, rng);
			}
			if (arg == "city")
			{
				return PickFromPool(ctx.language?.cityNames, rng);
			}
			return string.Empty;
		}
		if (kind == "office" || kind == "nature")
		{
			if (!MatchesDeityContext(kind, arg, ctx))
			{
				return string.Empty;
			}
			return FindDeityForm(ctx.language, arg);
		}
		if (kind == "title")
		{
			return FindTitleWord(ctx.language, arg);
		}
		if (kind == "kin")
		{
			switch (arg)
			{
			case "father.given":
				return ctx.fatherGiven ?? string.Empty;
			case "mother.given":
				return ctx.motherGiven ?? string.Empty;
			case "father.family":
				return ctx.fatherFamily ?? string.Empty;
			case "mother.family":
				return ctx.motherFamily ?? string.Empty;
			case "self.family":
				return ctx.selfFamily ?? string.Empty;
			case "parent.clan":
				return ctx.clanName ?? string.Empty;
			default:
				return string.Empty;
			}
		}
		if (kind == "lexicon")
		{
			if (ctx.language?.lexicon == null)
			{
				return string.Empty;
			}
			for (int i = 0; i < ctx.language.lexicon.Count; i++)
			{
				LexemeDef lexeme = ctx.language.lexicon[i];
				if (lexeme != null && lexeme.conceptId == arg)
				{
					return lexeme.form ?? string.Empty;
				}
			}
			return string.Empty;
		}
		if (kind == "scope")
		{
			return PickScopeForm(ctx.language, arg, rng);
		}
		if (kind == "goods")
		{
			if (arg == "primary")
			{
				return FindGoodsPrimaryForm(ctx);
			}
			if (arg == "origin")
			{
				return ctx.goodsOrigin ?? string.Empty;
			}
			return string.Empty;
		}
		if (kind == "place")
		{
			string semantic = arg == "primary" ? (ctx.placeSuffixSemantic ?? string.Empty) : arg;
			return PlaceNameGenerator.FindWord(ctx.language?.placeSuffixes, semantic);
		}
		return string.Empty;
	}

	private static bool HasAnyScopeForm(LanguageDef language, string scope)
	{
		if (language == null || language.lexicon == null)
		{
			return false;
		}
		for (int i = 0; i < language.lexicon.Count; i++)
		{
			LexemeDef lexeme = language.lexicon[i];
			if (lexeme != null && !string.IsNullOrEmpty(lexeme.form) && IsConceptInScope(lexeme.conceptId, scope))
			{
				return true;
			}
		}
		return false;
	}

	private static bool IsConceptInScope(string conceptId, string scope)
	{
		if (string.IsNullOrEmpty(conceptId) || string.IsNullOrEmpty(scope))
		{
			return false;
		}
		if (!SemanticConceptCatalog.IsLoaded)
		{
			return true;
		}
		SemanticConceptDef def;
		if (!SemanticConceptCatalog.TryGet(conceptId, out def) || def == null || !def.IsNameable || def.nameScopes == null)
		{
			return false;
		}
		return def.nameScopes.Contains(scope);
	}

	private static string PickScopeForm(LanguageDef language, string scope, Random rng)
	{
		if (language == null || language.lexicon == null || string.IsNullOrEmpty(scope))
		{
			return string.Empty;
		}
		List<string> candidates = new List<string>();
		List<int> weights = new List<int>();
		int total = 0;
		for (int i = 0; i < language.lexicon.Count; i++)
		{
			LexemeDef lexeme = language.lexicon[i];
			if (lexeme == null || string.IsNullOrEmpty(lexeme.form) || !IsConceptInScope(lexeme.conceptId, scope))
			{
				continue;
			}
			int weight = 1;
			SemanticConceptDef def;
			if (SemanticConceptCatalog.TryGet(lexeme.conceptId, out def) && def != null && def.nameWeight > 0)
			{
				weight = def.nameWeight;
			}
			candidates.Add(lexeme.form);
			weights.Add(weight);
			total += weight;
		}
		if (total <= 0)
		{
			return string.Empty;
		}
		int roll = (rng ?? new Random(0)).Next(total);
		for (int i = 0; i < candidates.Count; i++)
		{
			roll -= weights[i];
			if (roll < 0)
			{
				return candidates[i];
			}
		}
		return candidates[candidates.Count - 1];
	}

	private static bool MatchesScopeForm(LanguageDef language, string scope, string value)
	{
		if (language == null || language.lexicon == null || string.IsNullOrEmpty(value))
		{
			return false;
		}
		for (int i = 0; i < language.lexicon.Count; i++)
		{
			LexemeDef lexeme = language.lexicon[i];
			if (lexeme != null && lexeme.form == value && IsConceptInScope(lexeme.conceptId, scope))
			{
				return true;
			}
		}
		return false;
	}

	private static string FindGoodsPrimaryForm(NameGrammarContext ctx)
	{
		if (ctx == null || string.IsNullOrEmpty(ctx.goodsConceptId))
		{
			return string.Empty;
		}
		if (SemanticConceptCatalog.IsLoaded)
		{
			SemanticConceptDef def;
			if (!SemanticConceptCatalog.TryGet(ctx.goodsConceptId, out def) || def == null || !def.IsNameable
				|| def.nameScopes == null || !def.nameScopes.Contains(NamingScopes.Goods))
			{
				return string.Empty;
			}
		}
		return PlaceNameGenerator.FindLexiconForm(ctx.language, ctx.goodsConceptId);
	}

	private static string PickFromPool(List<string> pool, Random rng)
	{
		if (pool == null || pool.Count == 0)
		{
			return string.Empty;
		}
		return pool[rng.Next(pool.Count)];
	}

	private static bool ValidateSlotValue(NameSlotDef slot, string value, NameGrammarContext ctx, out string error)
	{
		error = null;
		string slotSuffix = slot.suffix ?? string.Empty;
		if (slotSuffix.Length > 0)
		{
			if (value.Length <= slotSuffix.Length || !value.EndsWith(slotSuffix, StringComparison.Ordinal))
			{
				error = "取值「" + value + "」缺少派生后缀「" + slotSuffix + "」";
				return false;
			}
			value = value.Substring(0, value.Length - slotSuffix.Length);
		}
		string source = slot.source ?? string.Empty;
		int colon = source.IndexOf(':');
		string kind = colon > 0 ? source.Substring(0, colon) : source;
		string arg = colon > 0 ? source.Substring(colon + 1) : string.Empty;
		string derivation = NameDerivations.Effective(slot.derivation, slot.suffix);
		if (derivation == NameDerivations.Root || derivation == NameDerivations.Truncate)
		{
			List<string> rawCandidates = CandidateRawValues(slot, ctx);
			for (int i = 0; i < rawCandidates.Count; i++)
			{
				List<string> outputs = DeriveCoreOutputs(slot, rawCandidates[i], ctx);
				for (int j = 0; j < outputs.Count; j++)
				{
					if (outputs[j] == value)
					{
						return true;
					}
				}
			}
			error = "取值「" + value + "」不符合槽位派生方式 " + derivation + "（" + source + "）";
			return false;
		}
		if (derivation == NameDerivations.Suffix && string.IsNullOrEmpty(slotSuffix))
		{
			error = "派生方式 suffix 缺少后缀";
			return false;
		}
		if (kind == "compound")
		{
			List<string> parts;
			string splitError;
			if (!SplitCompound(arg, out parts, out splitError))
			{
				error = splitError + " " + source;
				return false;
			}
			if (!CompoundMatches(parts, 0, value, 0, ctx))
			{
				error = "取值「" + value + "」无法按 " + source + " 的语素顺序拆分";
				return false;
			}
			return true;
		}
		if (kind == "pool")
		{
			List<string> pool = null;
			if (arg == "given")
			{
				pool = ctx.isMale ? ctx.language?.maleNames : ctx.language?.femaleNames;
			}
			else if (arg == "family")
			{
				pool = ctx.language?.familyNames;
			}
			else if (arg == "city")
			{
				pool = ctx.language?.cityNames;
			}
			if (pool == null || !pool.Contains(value))
			{
				error = "取值「" + value + "」不在词池 " + source + " 中";
				return false;
			}
			return true;
		}
		if (kind == "kin")
		{
			string expected = null;
			switch (arg)
			{
			case "father.given":
				expected = ctx.fatherGiven;
				break;
			case "mother.given":
				expected = ctx.motherGiven;
				break;
			case "father.family":
				expected = ctx.fatherFamily;
				break;
			case "mother.family":
				expected = ctx.motherFamily;
				break;
			case "self.family":
				expected = ctx.selfFamily;
				break;
			case "parent.clan":
				expected = ctx.clanName;
				break;
			}
			if (string.IsNullOrEmpty(expected) || expected != value)
			{
				error = "槽位 " + slot.role + " 取值「" + value + "」与亲属来源 " + source + " 不一致";
				return false;
			}
			return true;
		}
		if (kind == "lexicon")
		{
			if (SemanticConceptCatalog.IsLoaded && !SemanticConceptCatalog.IsNameable(arg))
			{
				error = "词库概念未进入命名空间 " + arg;
				return false;
			}
			if (ctx.language?.lexicon == null)
			{
				error = "缺少语言词库";
				return false;
			}
			for (int i = 0; i < ctx.language.lexicon.Count; i++)
			{
				LexemeDef lexeme = ctx.language.lexicon[i];
				if (lexeme != null && lexeme.conceptId == arg)
				{
					if (lexeme.form == value)
					{
						return true;
					}
					error = "取值「" + value + "」不是概念 " + arg + " 在该语言的词形（应为 " + lexeme.form + "）";
					return false;
				}
			}
			error = "语言词库缺少概念 " + arg;
			return false;
		}
		if (kind == "office" || kind == "nature")
		{
			if (!MatchesDeityContext(kind, arg, ctx))
			{
				error = "当前宗教上下文没有" + (kind == "office" ? "主神神职 " : "主神神格 ") + arg;
				return false;
			}
			string form = FindDeityForm(ctx.language, arg);
			if (form.Length == 0)
			{
				error = "语言词库缺少神职/神格词形 " + arg;
				return false;
			}
			if (form == value)
			{
				return true;
			}
			error = "取值「" + value + "」不是概念 " + arg + " 在该语言的词形（应为 " + form + "）";
			return false;
		}
		if (kind == "title")
		{
			string word = FindTitleWord(ctx.language, arg);
			if (word.Length == 0)
			{
				error = "语言缺少头衔词形 " + arg;
				return false;
			}
			if (word == value)
			{
				return true;
			}
			error = "取值「" + value + "」不是头衔 " + arg + " 在该语言的词形（应为 " + word + "）";
			return false;
		}
		if (kind == "scope")
		{
			if (MatchesScopeForm(ctx.language, arg, value))
			{
				return true;
			}
			error = "取值「" + value + "」不是命名域 " + arg + " 在该语言词库中的合法词形";
			return false;
		}
		if (kind == "goods")
		{
			if (arg == "primary")
			{
				string expectedGoods = FindGoodsPrimaryForm(ctx);
				if (expectedGoods.Length == 0)
				{
					error = "当前物产上下文没有可命名的 goods 概念或词形";
					return false;
				}
				if (expectedGoods == value)
				{
					return true;
				}
				error = "取值「" + value + "」不是物产概念 " + ctx.goodsConceptId + " 在该语言的词形（应为 " + expectedGoods + "）";
				return false;
			}
			if (arg == "origin")
			{
				string expectedOrigin = ctx.goodsOrigin ?? string.Empty;
				if (expectedOrigin.Length == 0 || expectedOrigin != value)
				{
					error = "物产限定词与上下文不一致（应为 " + expectedOrigin + "）";
					return false;
				}
				return true;
			}
			error = "未知物产来源参数 " + arg;
			return false;
		}
		if (kind == "place")
		{
			string semantic = arg == "primary" ? (ctx.placeSuffixSemantic ?? string.Empty) : arg;
			string expectedPlace = PlaceNameGenerator.FindWord(ctx.language?.placeSuffixes, semantic);
			if (expectedPlace.Length == 0)
			{
				error = "语言缺少地名后缀词 " + semantic;
				return false;
			}
			if (expectedPlace == value)
			{
				return true;
			}
			error = "取值「" + value + "」不是地名后缀 " + semantic + " 在该语言的词形（应为 " + expectedPlace + "）";
			return false;
		}
		error = "未知 source 类型 " + source;
		return false;
	}

	/// <summary>复合语素来源允许的最大段数：双词干已够用，4 段覆盖「神名+祈愿动词+修饰」这类长句名。</summary>
	private const int MaxCompoundParts = 4;

	/// <summary>把 compound 冒号后的参数拆成各语素来源（以 + 分隔）；至少 2 段、至多 4 段，且不允许嵌套 compound。</summary>
	private static bool SplitCompound(string arg, out List<string> parts, out string error)
	{
		parts = new List<string>();
		error = null;
		if (string.IsNullOrEmpty(arg))
		{
			error = "compound 参数为空";
			return false;
		}
		string[] raw = arg.Split('+');
		if (raw.Length < 2)
		{
			error = "compound 至少需要两个语素";
			return false;
		}
		if (raw.Length > MaxCompoundParts)
		{
			error = "compound 最多 " + MaxCompoundParts + " 个语素";
			return false;
		}
		for (int i = 0; i < raw.Length; i++)
		{
			string part = raw[i] == null ? string.Empty : raw[i].Trim();
			if (part.Length == 0)
			{
				error = "compound 第 " + (i + 1) + " 段为空";
				return false;
			}
			if (part.StartsWith("compound:", StringComparison.Ordinal))
			{
				error = "compound 不允许嵌套 compound";
				return false;
			}
			parts.Add(part);
		}
		return true;
	}

	/// <summary>校验一个复合串能否按顺序切分为各语素来源的合法取值（递归枚举切分点）。</summary>
	private static bool CompoundMatches(List<string> parts, int index, string value, int offset, NameGrammarContext ctx)
	{
		if (index == parts.Count - 1)
		{
			string tail = value.Substring(offset);
			return tail.Length > 0 && ValidateSlotValue(new NameSlotDef { source = parts[index] }, tail, ctx, out _);
		}
		for (int end = offset + 1; end < value.Length; end++)
		{
			string segment = value.Substring(offset, end - offset);
			if (ValidateSlotValue(new NameSlotDef { source = parts[index] }, segment, ctx, out _)
				&& CompoundMatches(parts, index + 1, value, end, ctx))
			{
				return true;
			}
		}
		return false;
	}

	private static bool MatchFrom(List<NameSlotDef> slots, IList<string> roles, int slotIndex, int roleIndex, int[] mapping)
	{
		if (slotIndex == slots.Count)
		{
			return roleIndex == roles.Count;
		}
		NameSlotDef slot = slots[slotIndex];
		if (slot == null)
		{
			return false;
		}
		int max = slot.maxCount < 1 ? 1 : slot.maxCount;
		int remaining = roles.Count - roleIndex;
		int kMax = Math.Min(max, remaining);
		for (int k = kMax; k >= 0; k--)
		{
			if (k == 0 && slot.required)
			{
				continue;
			}
			bool rolesOk = true;
			for (int j = 0; j < k; j++)
			{
				if (roles[roleIndex + j] != slot.role)
				{
					rolesOk = false;
					break;
				}
			}
			if (!rolesOk)
			{
				continue;
			}
			for (int j = 0; j < k; j++)
			{
				mapping[roleIndex + j] = slotIndex;
			}
			if (MatchFrom(slots, roles, slotIndex + 1, roleIndex + k, mapping))
			{
				return true;
			}
		}
		return false;
	}

	private static string FirstValue(IList<string> roles, IList<string> values, string role)
	{
		for (int i = 0; i < roles.Count; i++)
		{
			if (roles[i] == role && !string.IsNullOrEmpty(values[i]))
			{
				return values[i];
			}
		}
		return string.Empty;
	}

	private static bool SharesCharacter(string value, string tabooCharacters)
	{
		for (int i = 0; i < value.Length; i++)
		{
			char c = value[i];
			if (char.IsWhiteSpace(c))
			{
				continue;
			}
			if (tabooCharacters.IndexOf(c) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// D210：按槽位派生方式把来源原值转成最终值：none 原样、suffix 接后缀、root 去词尾变格回基形、
	/// truncate 取词位 alternateForms 中的替代/昵称形（多个时按 rng 选）。取不到替代形返回空，由必填检查报错。
	/// </summary>
	private static string ApplyDerivation(NameSlotDef slot, string raw, NameGrammarContext ctx, Random rng)
	{
		if (string.IsNullOrEmpty(raw) || slot == null)
		{
			return string.Empty;
		}
		string derivation = NameDerivations.Effective(slot.derivation, slot.suffix);
		string core = raw;
		if (derivation == NameDerivations.Root)
		{
			core = NormalizeRoot(ctx?.language, raw);
		}
		else if (derivation == NameDerivations.Truncate)
		{
			List<string> forms = AlternateFormsFor(slot, raw, ctx);
			if (forms.Count == 0)
			{
				return string.Empty;
			}
			core = forms[(rng ?? new Random(0)).Next(forms.Count)];
		}
		if (string.IsNullOrEmpty(core))
		{
			return string.Empty;
		}
		return string.IsNullOrEmpty(slot.suffix) ? core : core + slot.suffix;
	}

	/// <summary>D210：root/truncate 派生在去后缀后的候选核心值（用于校验，不含 slot.suffix）。</summary>
	private static List<string> DeriveCoreOutputs(NameSlotDef slot, string raw, NameGrammarContext ctx)
	{
		List<string> outputs = new List<string>();
		if (string.IsNullOrEmpty(raw))
		{
			return outputs;
		}
		string derivation = NameDerivations.Effective(slot.derivation, slot.suffix);
		if (derivation == NameDerivations.Root)
		{
			outputs.Add(NormalizeRoot(ctx?.language, raw));
		}
		else if (derivation == NameDerivations.Truncate)
		{
			outputs.AddRange(AlternateFormsFor(slot, raw, ctx));
		}
		else
		{
			outputs.Add(raw);
		}
		return outputs;
	}

	/// <summary>D210：列出某槽位在不做派生前可能取到的来源原值（仅用于 root/truncate 的校验）。</summary>
	private static List<string> CandidateRawValues(NameSlotDef slot, NameGrammarContext ctx)
	{
		List<string> list = new List<string>();
		if (slot == null)
		{
			return list;
		}
		string source = slot.source ?? string.Empty;
		int colon = source.IndexOf(':');
		string kind = colon > 0 ? source.Substring(0, colon) : source;
		string arg = colon > 0 ? source.Substring(colon + 1) : string.Empty;
		if (kind == "pool")
		{
			if (arg == "given")
			{
				AddNonEmpty(list, ctx?.isMale == true ? ctx?.language?.maleNames : ctx?.language?.femaleNames);
			}
			else if (arg == "family")
			{
				if (!string.IsNullOrEmpty(ctx?.selfFamily))
				{
					list.Add(ctx.selfFamily);
				}
				AddNonEmpty(list, ctx?.language?.familyNames);
			}
			else if (arg == "city")
			{
				AddNonEmpty(list, ctx?.language?.cityNames);
			}
		}
		else if (kind == "kin")
		{
			string expected = null;
			switch (arg)
			{
			case "father.given": expected = ctx?.fatherGiven; break;
			case "mother.given": expected = ctx?.motherGiven; break;
			case "father.family": expected = ctx?.fatherFamily; break;
			case "mother.family": expected = ctx?.motherFamily; break;
			case "self.family": expected = ctx?.selfFamily; break;
			case "parent.clan": expected = ctx?.clanName; break;
			}
			if (!string.IsNullOrEmpty(expected))
			{
				list.Add(expected);
			}
		}
		else if (kind == "lexicon")
		{
			if (ctx?.language?.lexicon != null)
			{
				for (int i = 0; i < ctx.language.lexicon.Count; i++)
				{
					LexemeDef lexeme = ctx.language.lexicon[i];
					if (lexeme != null && lexeme.conceptId == arg && !string.IsNullOrEmpty(lexeme.form))
					{
						list.Add(lexeme.form);
						break;
					}
				}
			}
		}
		else if (kind == "office" || kind == "nature")
		{
			string form = FindDeityForm(ctx?.language, arg);
			if (!string.IsNullOrEmpty(form))
			{
				list.Add(form);
			}
		}
		else if (kind == "title")
		{
			string word = FindTitleWord(ctx?.language, arg);
			if (!string.IsNullOrEmpty(word))
			{
				list.Add(word);
			}
		}
		return list;
	}

	private static void AddNonEmpty(List<string> target, List<string> source)
	{
		if (target == null || source == null)
		{
			return;
		}
		for (int i = 0; i < source.Count; i++)
		{
			if (!string.IsNullOrEmpty(source[i]))
			{
				target.Add(source[i]);
			}
		}
	}

	/// <summary>D210：去词尾变格——在语言词库里查该值是否为某词位的替代/屈折形，是则还原为词库基形；未命中则原样返回。</summary>
	private static string NormalizeRoot(LanguageDef language, string value)
	{
		if (language == null || language.lexicon == null || string.IsNullOrEmpty(value))
		{
			return value ?? string.Empty;
		}
		for (int i = 0; i < language.lexicon.Count; i++)
		{
			LexemeDef lexeme = language.lexicon[i];
			if (lexeme == null)
			{
				continue;
			}
			if (lexeme.form == value)
			{
				return lexeme.form;
			}
			if (lexeme.alternateForms != null && lexeme.alternateForms.Contains(value))
			{
				return lexeme.form ?? value;
			}
		}
		return value;
	}

	/// <summary>D210：取某来源原值对应的词位替代形列表（truncate/昵称形）；优先按槽位的 lexicon 概念定位，否则按词形/替代形反查。</summary>
	private static List<string> AlternateFormsFor(NameSlotDef slot, string raw, NameGrammarContext ctx)
	{
		List<string> forms = new List<string>();
		LanguageDef language = ctx?.language;
		if (language == null || language.lexicon == null || string.IsNullOrEmpty(raw) || slot == null)
		{
			return forms;
		}
		string source = slot.source ?? string.Empty;
		if (source.StartsWith("lexicon:", StringComparison.Ordinal))
		{
			string conceptId = source.Substring("lexicon:".Length);
			for (int i = 0; i < language.lexicon.Count; i++)
			{
				LexemeDef lexeme = language.lexicon[i];
				if (lexeme != null && lexeme.conceptId == conceptId)
				{
					AddNonEmpty(forms, lexeme.alternateForms);
					return forms;
				}
			}
		}
		for (int i = 0; i < language.lexicon.Count; i++)
		{
			LexemeDef lexeme = language.lexicon[i];
			if (lexeme == null)
			{
				continue;
			}
			if (lexeme.form == raw || (lexeme.alternateForms != null && lexeme.alternateForms.Contains(raw)))
			{
				AddNonEmpty(forms, lexeme.alternateForms);
				if (forms.Count > 0)
				{
					return forms;
				}
			}
		}
		return forms;
	}

	/// <summary>D209：当前宗教上下文是否持有该神职/神格（只有主神神职/神格可作名字语素）。</summary>
	private static bool MatchesDeityContext(string kind, string conceptId, NameGrammarContext ctx)
	{
		if (ctx == null || string.IsNullOrEmpty(conceptId))
		{
			return false;
		}
		if (kind == "office")
		{
			return string.Equals(ctx.primaryOfficeConceptId, conceptId, StringComparison.Ordinal);
		}
		if (kind == "nature")
		{
			return string.Equals(ctx.primaryNatureConceptId, conceptId, StringComparison.Ordinal);
		}
		return false;
	}

	/// <summary>查语言词库为神职/神格概念提供的词形（这些概念不进入语义命名空间，但宗教语素要用）。</summary>
	private static string FindDeityForm(LanguageDef language, string conceptId)
	{
		if (language == null || language.lexicon == null || string.IsNullOrEmpty(conceptId))
		{
			return string.Empty;
		}
		for (int i = 0; i < language.lexicon.Count; i++)
		{
			LexemeDef lexeme = language.lexicon[i];
			if (lexeme != null && lexeme.conceptId == conceptId)
			{
				return lexeme.form ?? string.Empty;
			}
		}
		return string.Empty;
	}

	/// <summary>查该语言对某头衔的词形；语言没有该词形时返回空串。</summary>
	private static string FindTitleWord(LanguageDef language, string titleId)
	{
		if (language == null || language.titleForms == null || string.IsNullOrEmpty(titleId))
		{
			return string.Empty;
		}
		for (int i = 0; i < language.titleForms.Count; i++)
		{
			TitleFormDef form = language.titleForms[i];
			if (form != null && form.titleId == titleId && !string.IsNullOrEmpty(form.word))
			{
				return form.word;
			}
		}
		return string.Empty;
	}

	private static bool IsKnownGender(string gender)
	{
		return gender == "any" || gender == "male" || gender == "female";
	}
}

/// <summary>一次姓名生成的分槽结果：角色、取值、拼装串与违规列表。</summary>
public sealed class NameGrammarResult
{
	public readonly List<string> roles = new List<string>();

	public readonly List<string> values = new List<string>();

	public readonly List<string> errors = new List<string>();

	public string display = string.Empty;

	/// <summary>取某角色的第一个非空取值（如 given/family）；没有时返回空串。</summary>
	public string GetValue(string role)
	{
		for (int i = 0; i < roles.Count && i < values.Count; i++)
		{
			if (roles[i] == role && !string.IsNullOrEmpty(values[i]))
			{
				return values[i];
			}
		}
		return string.Empty;
	}
}
}
