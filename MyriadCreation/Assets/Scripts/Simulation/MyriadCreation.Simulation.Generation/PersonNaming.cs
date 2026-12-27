using System;
using System.Collections.Generic;
using MyriadCreation.Content.Modding;
using MyriadCreation.Core;

namespace MyriadCreation.Simulation.Generation
{
/// <summary>
/// 人物命名的消费端门面：从语言的人名格式（NameFormatDef）里挑主格式，按格式槽位生成名与姓。
/// CharacterManager 通过它把姓名语法接入真实角色创建；语言没有可用人名格式时返回 false，由旧词池路径兜底。
/// </summary>
public static class PersonNaming
{
	/// <summary>挑该性别的主人名格式：先 primary 且性别匹配，再性别 "any"，再任意 person 格式；没有返回 null。</summary>
	public static NameFormatDef FindPrimaryFormat(LanguageDef language, bool isMale)
	{
		if (language == null || language.nameFormats == null)
		{
			return null;
		}
		string wanted = isMale ? "male" : "female";
		NameFormatDef anyGender = null;
		NameFormatDef first = null;
		for (int i = 0; i < language.nameFormats.Count; i++)
		{
			NameFormatDef format = language.nameFormats[i];
			if (format == null || format.scope != NamingScopes.Person)
			{
				continue;
			}
			if (first == null)
			{
				first = format;
			}
			if (format.gender == wanted)
			{
				if (format.primary)
				{
					return format;
				}
				if (anyGender == null)
				{
					// 非 primary 的同性别格式只在没有更优候选时兜底
					anyGender = format;
				}
			}
			else if (format.gender == "any" && (format.primary || anyGender == null))
			{
				anyGender = format;
			}
		}
		return anyGender ?? first;
	}

	public static bool HasPersonFormat(LanguageDef language)
	{
		if (language == null || language.nameFormats == null)
		{
			return false;
		}
		for (int i = 0; i < language.nameFormats.Count; i++)
		{
			NameFormatDef format = language.nameFormats[i];
			if (format != null && format.scope == NamingScopes.Person)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// 按主格式生成一组人物名：given 取 given 槽，family 取 family 槽（格式里没有该槽时为空串）。
	/// 同 seed 同上下文必得同结果；组合不合法时返回 false 且在 errors 里给出原因。
	/// </summary>
	public static bool TryGenerate(LanguageDef language, bool isMale, NameGrammarContext ctx, Random rng, out string given, out string family, out List<string> errors)
	{
		given = string.Empty;
		family = string.Empty;
		errors = new List<string>();
		NameFormatDef format = FindPrimaryFormat(language, isMale);
		if (format == null)
		{
			errors.Add("语言没有可用的人名格式");
			return false;
		}
		if (ctx == null)
		{
			ctx = new NameGrammarContext();
		}
		ctx.isMale = isMale;
		if (ctx.language == null)
		{
			ctx.language = language;
		}
		NameGrammarResult result = NameGrammar.GenerateParts(format, ctx, rng);
		errors.AddRange(result.errors);
		given = result.GetValue(NameSlotRoles.Given);
		family = result.GetValue(NameSlotRoles.Family);
		if (errors.Count > 0 || given.Length == 0)
		{
			// 失败时不外泄半成品：交回调用方走旧词池
			given = string.Empty;
			family = string.Empty;
			return false;
		}
		return true;
	}

	/// <summary>
	/// D209：把人物所属信仰的命名上下文写入 ctx：religionId 记录信仰 id，主神神职/神格/主保分别落到对应字段。
	/// 只有与主神神职/神格一致的 office:/nature: 语素才可进入名字；空串表示该信仰没有对应语义（如佛教、原始崇拜）。
	/// </summary>
	public static void ApplyFaithContext(NameGrammarContext ctx, int religionId, string officeConceptId, string natureConceptId, string patronageConceptId)
	{
		if (ctx == null)
		{
			return;
		}
		ctx.religionId = religionId;
		ctx.primaryOfficeConceptId = officeConceptId ?? string.Empty;
		ctx.primaryNatureConceptId = natureConceptId ?? string.Empty;
		ctx.patronageConceptId = patronageConceptId ?? string.Empty;
	}

	/// <summary>
	/// 人物取名消费者入口（CharacterManager.GenerateName 调用）：type 0=男名 1=女名 2=姓。
	/// 由 (seed, day, entityId, type) 派生确定性随机经主格式生成，返回该角色应取的那一段（2 取 family 槽）；
	/// 语言无可用人名格式、组合不合法或取不到该段时返回 ""，调用方回退旧词池。
	/// </summary>
	public static string GenerateNamePart(LanguageDef language, int type, int seed, int day, int entityId)
	{
		return GenerateNamePart(language, type, seed, day, entityId, new NameGrammarContext());
	}

	/// <summary>D209：带宗教上下文（由 ApplyFaithContext 填充）的取名入口；神名祈愿式主格式据此取主神神职/神格词形。</summary>
	public static string GenerateNamePart(LanguageDef language, int type, int seed, int day, int entityId, NameGrammarContext ctx)
	{
		if (!HasPersonFormat(language))
		{
			return string.Empty;
		}
		Random rng = DeterministicRandom.Create(seed, day, entityId * 131 + type * 17 + 7);
		bool isMale = type != 1;
		if (!TryGenerate(language, isMale, ctx ?? new NameGrammarContext(), rng, out string given, out string family, out _))
		{
			return string.Empty;
		}
		if (type == 2)
		{
			return family.Length > 0 ? family : given;
		}
		return given;
	}
}
}