using System;
using MyriadCreation.Simulation.Definitions;
using MyriadCreation.Content.Modding;
using MyriadCreation.Simulation.State;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.ContentHost;
using MyriadCreation.Simulation.Generation;

namespace MyriadCreation.Simulation.Systems
{
public static class RealmTitleEvolution
{
	public const int TerritorialKingdomInnovation = 1025;

	public static bool IsTerritorial(RealmData realm, InnovationTree innovations)
	{
		if (realm == null || innovations == null)
		{
			return false;
		}
		return innovations.HasInnovation(realm.realmId, 1025);
	}

	public static string GetRealmDisplayName(RealmData realm, InnovationTree innovations)
	{
		return realm?.realmName ?? "";
	}

	/// <summary>
	/// 统治者称谓：基名（族群复数，缺省用地名）+ 头衔词。
	/// 头衔词优先取主文化语言的 titleForms 词形（D206 起不再按 titleId 硬编码中文词），语言缺失时退回 TitleDefinition.titleName。
	/// </summary>
	public static string GetRulerTitleDisplay(RealmData realm, InnovationTree innovations, int primaryCultureId, Func<int, string> resolvePlural = null)
	{
		if (realm == null)
		{
			return "";
		}
		string titleId = "";
		string canonicalWord = "王";
		TitleDefinition titleDef = TitleCatalog.Highest(TitleDerivedCategory.Landed);
		if (titleDef != null)
		{
			titleId = titleDef.titleId ?? "";
			if (!string.IsNullOrEmpty(titleDef.titleName))
			{
				canonicalWord = titleDef.titleName;
			}
		}
		LanguageDef language = ResolveLanguage(primaryCultureId);
		string people = (resolvePlural != null) ? resolvePlural(primaryCultureId) : "";
		string baseName = !string.IsNullOrEmpty(people) ? people : realm.realmName;
		return TitleNaming.ComposeRulerTitle(baseName, titleId, canonicalWord, language);
	}

	private static LanguageDef ResolveLanguage(int cultureId)
	{
		ContentRegistry.CultureContentPack pack;
		if (!ContentRegistry.Cultures.TryGetValue(cultureId, out pack) || pack == null || pack.data == null || string.IsNullOrEmpty(pack.data.languageId))
		{
			return null;
		}
		LanguageDef language;
		if (ContentResolvers.Languages.TryGet(pack.data.languageId, out language))
		{
			return language;
		}
		// D214：文化绑定的语言缺失时走语言引擎的统一回退（引擎未初始化时返回 null，行为与旧逻辑一致）。
		return LanguageEngine.TryResolveOrFallback(pack.data.languageId, out language) ? language : null;
	}
}
}
