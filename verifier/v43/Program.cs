using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Content.Modding;
using MyriadCreation.Simulation.Generation;
using UnityEngine;

internal static class Program
{
	private static int _assertions;
	private static int _wiring;
	private static string _root;

	private sealed class FormatsFile
	{
		public List<NameFormatDef> formats = new List<NameFormatDef>();
	}

	private static int Main()
	{
		_root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
		if (string.IsNullOrEmpty(_root))
		{
			_root = Directory.GetCurrentDirectory();
		}
		try
		{
			CheckWiring();
			CheckRealLaethisAndEngine();
			CheckBrokenLanguageFallback();
			CheckModOverlayMerge();
			CheckEditModeHooks();
			Console.WriteLine("LANGUAGE_ENGINE_CORE_CHECK_OK assertions=" + _assertions + " wiring=" + _wiring);
			return 0;
		}
		catch (Exception ex)
		{
			Console.Error.WriteLine("LANGUAGE_ENGINE_CORE_CHECK_FAIL: " + ex.Message);
			return 1;
		}
	}

	private static void CheckWiring()
	{
		string contentIndex = Read("MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/ContentDefinitionIndex.cs");
		Wire(contentIndex.Contains("target.TryGet(def.languageId, out existing)")
			&& contentIndex.Contains("LanguageMergeUtility.MergeInto(existing, def)"),
			"语言加载对同 languageId 的后续目录执行按 id 合并，而不是整包替换");
		Wire(contentIndex.Contains("target.Set(def.languageId, def)"), "新语言仍可登记进内容存储");

		string registry = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Modding/ContentRegistry.cs");
		Wire(registry.Contains("LanguageEngine.Initialize(Languages.Values)"), "内容加载完成后自动编译语言画像");
		Wire(registry.Contains("LanguageEngine.Reset()"), "内容重置时清空语言引擎，避免跨测试/跨 Mod 残留");
		Wire(registry.Contains("WarnNameFormatArchetypes();") && registry.IndexOf("InitializeLanguageEngine();") > registry.IndexOf("WarnNameFormatArchetypes();"),
			"引擎在语义目录/原型目录与旧校验之后初始化");

		string characterManager = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/CharacterManager.cs");
		Wire(characterManager.Contains("ContentResolvers.Languages.TryGet(value.data.languageId, out var language)"),
			"人物命名保留精确语言读取快路径");
		Wire(CountOccurrences(characterManager, "LanguageEngine.TryResolveOrFallback(value.data.languageId, out fallbackLanguage)") >= 2,
			"普通与家庭两条人物命名路径都接入语言引擎回退");

		string worldGen = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Generation.cs");
		Wire(worldGen.Contains("LanguageEngine.IsInitialized && LanguageEngine.DefaultLanguage != null")
			&& worldGen.Contains("NameGrammar.Generate(NamingScopes.Settlement, language, ctx, rng, out errors)"),
			"生成期聚落默认语言来自引擎，同时保留原生成调用链");
		Wire(worldGen.Contains("LanguageDef best = null;"), "引擎未初始化时保留旧扫描兜底，不改旧测试夹具");

		string realmTitle = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/RealmTitleEvolution.cs");
		Wire(realmTitle.Contains("LanguageEngine.TryResolveOrFallback(pack.data.languageId, out language)")
			&& realmTitle.Contains("TitleNaming.ComposeRulerTitle(baseName, titleId, canonicalWord, language)"),
			"头衔称谓在文化语言缺失时走引擎回退");

		string engineSrc = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/LanguageEngine.cs");
		Wire(engineSrc.Contains("public static List<string> Initialize(IEnumerable<LanguageDef> languages)")
			&& engineSrc.Contains("public static LanguageProfile Compile(LanguageDef language)"),
			"引擎提供统一 Initialize 与无场景依赖的 Compile");
		Wire(engineSrc.Contains("ResolveLanguageForCulture(int cultureId, Func<int, string> cultureLanguageLookup, out bool usedFallback)"),
			"文化→语言绑定由调用方查询注入，不在引擎硬编码文明");
		Wire(engineSrc.Contains("GenerateSettlement(") && engineSrc.Contains("TryGeneratePerson(")
			&& engineSrc.Contains("GenerateGoods(") && engineSrc.Contains("Generate(LanguageDef language, string scope")
			&& engineSrc.Contains("ComposeTitle("),
			"引擎统一覆盖人物/聚落/物产/通用域与头衔称谓");
		Wire(!engineSrc.Contains("laethis", StringComparison.OrdinalIgnoreCase)
			&& !engineSrc.Contains("title_king", StringComparison.Ordinal)
			&& !engineSrc.Contains("CultureData", StringComparison.Ordinal),
			"引擎不硬编码具体语言、头衔或文化类型");

		string mergeSrc = Read("MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/LanguageMergeUtility.cs");
		Wire(mergeSrc.Contains("UpsertByKey(target.lexicon") && mergeSrc.Contains("UpsertByKey(target.nameFormats")
			&& mergeSrc.Contains("UpsertByKey(target.titleForms") && mergeSrc.Contains("AppendDistinct(target.maleNames"),
			"合并规则：词库/格式/头衔/后缀按 id 覆盖，人物词池去重追加");
	}

	private static void CheckRealLaethisAndEngine()
	{
		SemanticConceptCatalog.Initialize(Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets"));
		NameFormatArchetypeCatalog.Initialize(Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets"));
		LanguageDef laethis = LoadLanguage("laethis_lang");
		Assert(laethis.lexicon.Count == 84, "Laethis 词库应为 84 条，实际 " + laethis.lexicon.Count);
		Assert(laethis.nameFormats.Count == 4, "Laethis 应有 4 个格式，实际 " + laethis.nameFormats.Count);
		Assert(laethis.titleForms.Count == 15, "Laethis 应有 15 个头衔词形，实际 " + laethis.titleForms.Count);
		Assert(laethis.placeSuffixes.Count == 5, "Laethis 应有 5 个聚落后缀");

		List<string> issues = LanguageEngine.Initialize(new[] { laethis });
		Assert(issues.Count == 0, "Laethis 引擎校验不应有问题：" + string.Join("; ", issues));
		Assert(LanguageEngine.IsInitialized && LanguageEngine.ProfileCount == 1, "引擎应编译出 1 个语言画像");
		Assert(ReferenceEquals(laethis, LanguageEngine.DefaultLanguage), "唯一可用语言应成为默认语言");
		LanguageProfile profile = LanguageEngine.GetProfile("laethis_lang");
		Assert(profile != null && profile.IsUsable && profile.Issues.Count == 0, "Laethis 画像应可用且无问题");
		Assert(profile.SupportedScopes.Contains(NamingScopes.Person)
			&& profile.SupportedScopes.Contains(NamingScopes.Settlement)
			&& profile.SupportedScopes.Contains(NamingScopes.Goods), "画像应覆盖 person/settlement/goods");
		Assert(LanguageEngine.IsUsable(laethis) && !LanguageEngine.IsUsable(null), "可用性判断正确");

		LanguageDef exact;
		Assert(LanguageEngine.TryResolveLanguage("laethis_lang", out exact) && ReferenceEquals(exact, laethis), "精确解析 laethis_lang");
		LanguageDef missing;
		Assert(!LanguageEngine.TryResolveLanguage("missing_lang", out missing) && missing == null, "精确解析不存在的 id 返回 false");
		Assert(LanguageEngine.GetProfile("missing_lang") == null, "不存在的画像返回 null");

		bool usedFallback;
		LanguageDef byCulture = LanguageEngine.ResolveLanguageForCulture(1, delegate(int cultureId)
		{
			return cultureId == 1 ? "laethis_lang" : null;
		}, out usedFallback);
		Assert(ReferenceEquals(byCulture, laethis) && !usedFallback, "存在文化语言绑定时直接命中，不触发回退");
		LanguageDef byUnknownCulture = LanguageEngine.ResolveLanguageForCulture(99, delegate(int cultureId)
		{
			return cultureId == 1 ? "laethis_lang" : null;
		}, out usedFallback);
		Assert(ReferenceEquals(byUnknownCulture, laethis) && usedFallback, "未知文化回退默认语言并标记 usedFallback");
		LanguageDef byNullLookup = LanguageEngine.ResolveLanguageForCulture(1, null, out usedFallback);
		Assert(ReferenceEquals(byNullLookup, laethis) && usedFallback, "无文化查询器时回退默认语言");

		List<string> errors;
		string settlementA = LanguageEngine.GenerateSettlement(laethis, "city", new Random(214), out errors);
		StringAssert(settlementA, errors, "引擎聚落命名应成功");
		string settlementB = LanguageEngine.GenerateSettlement(laethis, "city", new Random(214), out errors);
		Assert(settlementA == settlementB && settlementA.Length > 0, "同 seed 聚落名确定");
		Assert(settlementA.EndsWith("hold", StringComparison.Ordinal), "city 后缀应使用 Laethis 的 hold：" + settlementA);

		string givenM; string familyM;
		bool okM = LanguageEngine.TryGeneratePerson(laethis, true, new NameGrammarContext(), new Random(215), out givenM, out familyM, out errors);
		Assert(okM && errors.Count == 0 && givenM.Length > 0, "引擎男性人名应成功");
		string givenF; string familyF;
		bool okF = LanguageEngine.TryGeneratePerson(laethis, false, new NameGrammarContext(), new Random(216), out givenF, out familyF, out errors);
		Assert(okF && errors.Count == 0 && givenF.Length > 0, "引擎女性人名应成功");
		string givenM2; string familyM2;
		LanguageEngine.TryGeneratePerson(laethis, true, new NameGrammarContext(), new Random(215), out givenM2, out familyM2, out errors);
		Assert(givenM == givenM2 && familyM == familyM2, "同 seed 人物名确定");

		string gold = LanguageEngine.GenerateGoods(laethis, "economy.metal.gold", new Random(1), out errors);
		Assert(gold == "Aur" && errors.Count == 0, "引擎物产命名沿用 GoodsNaming 结果 Aur，实际 " + gold);

		Assert(LanguageEngine.ComposeTitle(laethis, "X", "title_king", "王") == "Rik X", "引擎头衔称谓使用语言词形");
		Assert(LanguageEngine.ComposeTitle(null, "X", "title_king", "王") == "Rik X", "语言为空时头衔称谓回退默认语言");

		LanguageDef fallback;
		Assert(LanguageEngine.TryResolveOrFallback("missing_lang", out fallback) && ReferenceEquals(fallback, laethis), "缺失语言回退默认语言");
		string generic = LanguageEngine.Generate(null, NamingScopes.Person, null, new Random(1), out errors);
		Assert(errors.Count == 0 && generic.Length > 0, "通用 Generate 对 null 语言走默认分支");
	}

	private static void CheckBrokenLanguageFallback()
	{
		LanguageDef laethis = LoadLanguage("laethis_lang");
		LanguageDef broken = new LanguageDef { languageId = "zz_broken_lang" };
		broken.lexicon.Add(new LexemeDef("test.dup", "A", "noun"));
		broken.lexicon.Add(new LexemeDef("test.dup", "B", "noun"));
		broken.titleForms.Add(new TitleFormDef { titleId = "title_dup", word = "One" });
		broken.titleForms.Add(new TitleFormDef { titleId = "title_dup", word = "Two" });
		broken.nameFormats.Add(new NameFormatDef { formatId = "broken.empty", scope = NamingScopes.Person });

		LanguageProfile profile = LanguageEngine.Compile(broken);
		Assert(!profile.IsUsable, "没有有效格式的语言画像不可用");
		Assert(ContainsIssue(profile, "没有任何通过校验的姓名格式"), "画像应报告无有效格式");
		Assert(ContainsIssue(profile, "词库 conceptId 重复 test.dup"), "画像应报告词库重复 id");
		Assert(ContainsIssue(profile, "头衔词形 titleId 重复 title_dup"), "画像应报告头衔词形重复 id");
		Assert(profile.Issues.Count > 0, "损坏语言应产生校验问题");

		List<string> issues = LanguageEngine.Initialize(new[] { laethis, broken });
		Assert(issues.Count > 0 && issues[0].StartsWith("zz_broken_lang: ", StringComparison.Ordinal), "问题带 languageId 前缀");
		Assert(ReferenceEquals(LanguageEngine.DefaultLanguage, laethis), "默认语言选最小可用语言，不选损坏语言");
		Assert(LanguageEngine.ProfileCount == 2, "损坏语言仍保留画像供诊断");
		bool usedFallback;
		LanguageDef resolved = LanguageEngine.ResolveLanguageOrFallback("zz_broken_lang", out usedFallback);
		Assert(ReferenceEquals(resolved, laethis) && usedFallback, "请求损坏语言时自动回退默认语言");

		List<string> errors;
		string settlement = LanguageEngine.GenerateSettlement(broken, "home", new Random(3), out errors);
		Assert(errors.Count == 0 && settlement.Length > 0 && settlement.EndsWith("stead", StringComparison.Ordinal),
			"GenerateSettlement 对损坏语言走默认语言：" + settlement);
		string given; string family;
		Assert(LanguageEngine.TryGeneratePerson(broken, true, new NameGrammarContext(), new Random(4), out given, out family, out errors)
			&& given.Length > 0, "TryGeneratePerson 对损坏语言走默认语言");
		string goods = LanguageEngine.GenerateGoods(broken, "economy.metal.gold", new Random(5), out errors, "X");
		Assert(errors.Count == 0 && goods == "Aur X", "GenerateGoods 对损坏语言走默认语言，实际 " + goods);
		Assert(LanguageEngine.ComposeTitle(broken, "X", "title_duke", "公爵") == "Duk X", "头衔称谓对损坏语言回退默认语言");
	}

	private static void CheckModOverlayMerge()
	{
		LanguageDef target = LoadLanguage("laethis_lang");
		int baseLexicon = target.lexicon.Count;
		int baseFormats = target.nameFormats.Count;
		int baseTitles = target.titleForms.Count;
		int baseSuffixes = target.placeSuffixes.Count;
		int baseMale = target.maleNames.Count;
		int baseSamples = target.sampleWords.Count;
		string baseFamily = target.familyId;
		string basePattern = target.titlePattern;
		string baseDuke = TitleNaming.FindTitleWord(target, "title_duke");
		string basePort = FindPlaceSuffix(target, "port");

		LanguageDef overlay = new LanguageDef { languageId = "laethis_lang", glottocode = "mod-x", titlePattern = "" };
		overlay.sampleWords.Add(target.sampleWords[0]);
		overlay.sampleWords.Add("mod_sample");
		overlay.maleNames.Add(target.maleNames[0]);
		overlay.maleNames.Add("ModMale");
		overlay.lexicon.Add(new LexemeDef("test.mod.only", "Modded", "noun"));
		overlay.lexicon.Add(new LexemeDef("nature.landform.mountain", "KarnMod", "noun"));
		overlay.titleForms.Add(new TitleFormDef { titleId = "title_king", word = "RikMod" });
		overlay.titleForms.Add(new TitleFormDef { titleId = "title_mod_test", word = "ModRik" });
		overlay.placeSuffixes.Add(new PlaceSuffixDef { semantic = "city", word = "tun" });
		overlay.placeSuffixes.Add(new PlaceSuffixDef { semantic = "mod_home", word = "ham" });
		overlay.terrainWords.Add(new PlaceSuffixDef { semantic = "mountain", word = "KarnMod" });
		NameFormatDef sourceFormat = null;
		for (int i = 0; i < target.nameFormats.Count; i++)
		{
			if (target.nameFormats[i].scope == NamingScopes.Person && target.nameFormats[i].gender == "male")
			{
				sourceFormat = target.nameFormats[i];
				break;
			}
		}
		Assert(sourceFormat != null, "找到男性格式作为 Mod 覆盖样例");
		NameFormatDef overlayFormat = new NameFormatDef
		{
			formatId = sourceFormat.formatId,
			archetypeId = sourceFormat.archetypeId,
			languageId = sourceFormat.languageId,
			scope = sourceFormat.scope,
			gender = sourceFormat.gender,
			primary = sourceFormat.primary,
			separator = sourceFormat.separator,
			slots = new List<NameSlotDef>(sourceFormat.slots)
		};
		overlay.nameFormats.Add(overlayFormat);

		LanguageMergeUtility.MergeInto(target, overlay);
		Assert(target.glottocode == "mod-x", "Mod 的非空标量覆盖基础值");
		Assert(target.familyId == baseFamily, "Mod 的空标量不覆盖基础值");
		Assert(target.titlePattern == basePattern, "Mod 空的 titlePattern 不回退基础模式");
		Assert(target.sampleWords.Count == baseSamples + 1, "样例词只追加新词并去重");
		Assert(target.maleNames.Count == baseMale + 1 && target.maleNames[target.maleNames.Count - 1] == "ModMale",
			"男性词池追加新词、重复词不重复追加");
		Assert(target.lexicon.Count == baseLexicon + 1, "词库按 conceptId 覆盖+追加，计数 +1");
		Assert(FindLexeme(target, "nature.landform.mountain") == "KarnMod", "同 conceptId 词位被 Mod 覆盖");
		Assert(FindLexeme(target, "test.mod.only") == "Modded", "新 conceptId 词位被追加");
		Assert(target.lexicon[0].conceptId == "nature.landform.mountain" && target.lexicon[0].form == "KarnMod",
			"覆盖保持原词位顺序而非重复追加");
		Assert(target.nameFormats.Count == baseFormats, "同 formatId 覆盖不增加格式数");
		bool replacedFormat = false;
		for (int i = 0; i < target.nameFormats.Count; i++)
		{
			if (ReferenceEquals(target.nameFormats[i], overlayFormat))
			{
				replacedFormat = true;
			}
		}
		Assert(replacedFormat, "格式按 formatId 整体替换");
		Assert(target.titleForms.Count == baseTitles + 1, "头衔词形覆盖+追加计数 +1");
		Assert(TitleNaming.FindTitleWord(target, "title_king") == "RikMod", "title_king 被 Mod 覆盖");
		Assert(TitleNaming.FindTitleWord(target, "title_duke") == baseDuke, "未涉及的旧头衔词形保留");
		Assert(TitleNaming.FindTitleWord(target, "title_mod_test") == "ModRik", "新头衔词形追加");
		Assert(target.placeSuffixes.Count == baseSuffixes + 1, "聚落后缀按 semantic 覆盖+追加计数 +1");
		Assert(FindPlaceSuffix(target, "city") == "tun" && FindPlaceSuffix(target, "port") == basePort, "city 后缀覆盖、port 保留");
		Assert(FindPlaceSuffix(target, "mod_home") == "ham", "新后缀语义追加");
		Assert(target.terrainWords.Count == 1, "terrainWords 独立按 semantic 合并");

		List<string> issues = LanguageEngine.Initialize(new[] { target });
		Assert(issues.Count == 0, "合并后的 Laethis 仍通过引擎校验：" + string.Join("; ", issues));
		LanguageProfile profile = LanguageEngine.GetProfile("laethis_lang");
		Assert(profile != null && profile.IsUsable && profile.SupportedScopes.Count == 3, "合并后画像仍覆盖三个命名域");
		Assert(LanguageEngine.ComposeTitle(target, "X", "title_king", "王") == "RikMod X", "合并后的头衔词形被引擎消费");
		Assert(LanguageEngine.ComposeTitle(target, "X", "title_duke", "公爵") == baseDuke + " X", "未覆盖头衔仍可用");
		List<string> errors;
		string settlement = LanguageEngine.GenerateSettlement(target, "city", new Random(214), out errors);
		Assert(errors.Count == 0 && settlement.EndsWith("tun", StringComparison.Ordinal), "Mod 词形/后缀进入实际生成：" + settlement);
		string goods = LanguageEngine.GenerateGoods(target, "economy.metal.gold", new Random(1), out errors);
		Assert(errors.Count == 0 && goods == "Aur", "Mod 合并未破坏物产生成：" + goods);
	}

	private static void CheckEditModeHooks()
	{
		string tests = Read("MyriadCreation/Assets/Tests/EditMode/NamingGrammarTests.cs");
		Wire(tests.Contains("LanguageEngine_CompilesProfilesAndResolvesFallbacks"), "EditMode 覆盖引擎编译、文化解析与回退");
		Wire(tests.Contains("LanguageMerge_ModOverlayKeepsBaseAndUpsertsById"), "EditMode 覆盖 Mod 按 id 合并");
		Wire(tests.Contains("LanguageEngine.Reset();"), "EditMode TearDown 清理引擎状态");
	}

	private static LanguageDef LoadLanguage(string expectedId)
	{
		string dir = Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Language/Laethis");
		LanguageDef def = JsonUtility.FromJson<LanguageDef>(File.ReadAllText(Path.Combine(dir, "Language.json")));
		Assert(def != null && def.languageId == expectedId, "加载 Laethis Language.json");
		PackCsv(def.maleNames, Path.Combine(dir, "CharacterFirstNames_Male.csv"));
		PackCsv(def.femaleNames, Path.Combine(dir, "CharacterFirstNames_Female.csv"));
		PackCsv(def.familyNames, Path.Combine(dir, "CharacterLastNames.csv"));
		PackCsv(def.cityNames, Path.Combine(dir, "CityNames.csv"));
		PackLexicon(def.lexicon, Path.Combine(dir, "Lexicon.csv"));
		FormatsFile wrapper = JsonUtility.FromJson<FormatsFile>(File.ReadAllText(Path.Combine(dir, "NameFormats.json")));
		if (wrapper != null && wrapper.formats != null)
		{
			def.nameFormats = wrapper.formats;
		}
		return def;
	}

	private static void PackCsv(List<string> target, string path)
	{
		if (!File.Exists(path)) return;
		string[] lines = File.ReadAllLines(path);
		for (int i = 0; i < lines.Length; i++)
		{
			string text = lines[i].Trim();
			if (text.Length == 0 || text.StartsWith("#")) continue;
			int comma = text.IndexOf(',');
			string name = (comma >= 0 ? text.Substring(comma + 1) : text).Trim();
			if (name.Length > 0) target.Add(name);
		}
	}

	private static void PackLexicon(List<LexemeDef> target, string path)
	{
		if (!File.Exists(path)) return;
		string[] lines = File.ReadAllLines(path);
		for (int i = 0; i < lines.Length; i++)
		{
			string text = lines[i].Trim();
			if (text.Length == 0 || text.StartsWith("#")) continue;
			string[] parts = text.Split(',');
			if (parts.Length < 2) continue;
			string conceptId = parts[0].Trim();
			string form = parts[1].Trim();
			if (i == 0 && conceptId == "conceptId") continue;
			if (conceptId.Length == 0 || form.Length == 0) continue;
			string wordClass = parts.Length >= 3 ? parts[2].Trim() : "noun";
			LexemeDef lexeme = new LexemeDef(conceptId, form, wordClass);
			if (parts.Length >= 4)
			{
				string[] alternates = parts[3].Split('|');
				for (int j = 0; j < alternates.Length; j++)
				{
					string alternate = alternates[j].Trim();
					if (alternate.Length > 0) lexeme.alternateForms.Add(alternate);
				}
			}
			target.Add(lexeme);
		}
	}

	private static string FindLexeme(LanguageDef language, string conceptId)
	{
		for (int i = 0; i < language.lexicon.Count; i++)
		{
			if (language.lexicon[i].conceptId == conceptId) return language.lexicon[i].form;
		}
		return null;
	}

	private static string FindPlaceSuffix(LanguageDef language, string semantic)
	{
		for (int i = 0; i < language.placeSuffixes.Count; i++)
		{
			if (language.placeSuffixes[i].semantic == semantic) return language.placeSuffixes[i].word;
		}
		return null;
	}

	private static bool ContainsIssue(LanguageProfile profile, string fragment)
	{
		for (int i = 0; i < profile.Issues.Count; i++)
		{
			if (profile.Issues[i].Contains(fragment)) return true;
		}
		return false;
	}

	private static int CountOccurrences(string text, string needle)
	{
		int count = 0;
		int index = 0;
		while ((index = text.IndexOf(needle, index, StringComparison.Ordinal)) >= 0)
		{
			count++;
			index += needle.Length;
		}
		return count;
	}

	private static string Read(string relativePath)
	{
		return File.ReadAllText(Path.Combine(_root, relativePath));
	}

	private static void Assert(bool condition, string message)
	{
		_assertions++;
		if (!condition)
		{
			throw new Exception(message);
		}
	}

	private static void StringAssert(string value, List<string> errors, string message)
	{
		Assert(!string.IsNullOrEmpty(value) && errors != null && errors.Count == 0,
			message + "（errors=" + (errors == null ? "null" : string.Join("; ", errors)) + "）");
	}

	private static void Wire(bool condition, string message)
	{
		_wiring++;
		if (!condition)
		{
			throw new Exception("WIRING: " + message);
		}
	}
}