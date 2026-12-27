using MyriadCreation.Content.Modding;

namespace MyriadCreation.Simulation.Generation
{
/// <summary>
/// 头衔称谓的拼装：头衔本身是独立系统（Titles.json 的 titleId），语言只提供「怎么称呼它」（titleForms 词形 + titlePattern 模式）。
/// 旧实现按 titleId 硬编码「王/皇帝/可汗」中文词，既抹平了各语言差异，也把头衔当成语义概念塞进了语义目录；这里改为数据驱动，缺语言时退回 titleDef.titleName。
/// 同一套词形也是「头衔变名字」的来源（NameGrammar 的 title:&lt;titleId&gt; 源），因此头衔↔名字是双向的。
/// </summary>
public static class TitleNaming
{
	public const string DefaultCanonicalPattern = "{base}之{title}";

	public const string DefaultLocalizedPattern = "{base} {title}";

	/// <summary>查该语言对某头衔的词形；语言没给或词形为空时返回空串。</summary>
	public static string FindTitleWord(LanguageDef language, string titleId)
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

	/// <summary>
	/// 拼统治者称谓：语言有该头衔的词形时用词形（模式回退「基名 头衔」），否则用通用称谓词 canonicalWord（模式回退「基名之头衔」）；
	/// 语言声明了 titlePattern 时以它为准（{base}/{title} 占位）。
	/// </summary>
	public static string ComposeRulerTitle(string baseName, string titleId, string canonicalWord, LanguageDef language)
	{
		string word = string.IsNullOrEmpty(canonicalWord) ? string.Empty : canonicalWord;
		string pattern = DefaultCanonicalPattern;
		string localized = FindTitleWord(language, titleId);
		if (!string.IsNullOrEmpty(localized))
		{
			word = localized;
			pattern = DefaultLocalizedPattern;
		}
		if (language != null && !string.IsNullOrEmpty(language.titlePattern))
		{
			pattern = language.titlePattern;
		}
		return pattern.Replace("{title}", word).Replace("{base}", baseName ?? string.Empty);
	}
}
}
