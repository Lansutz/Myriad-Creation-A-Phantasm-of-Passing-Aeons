using System;
using System.Collections.Generic;

namespace MyriadCreation.Content.Modding
{
/// <summary>某语言词库里的一个词位：把跨语言概念 conceptId 映射到该语言的形式（form）。</summary>
[Serializable]
public class LexemeDef
{
	public string conceptId = string.Empty;

	public string form = string.Empty;

	public string wordClass = "noun";

	/// <summary>
	/// 同一词位的替代词形（D210）：变格词干、昵称/指小形等，按语言词法在 Lexicon.csv 第 4 列以 | 分隔填写。
	/// 可为空；旧的三列 CSV 与旧构造仍保持有效。派生规则只读这里的数据，不在代码里硬编码某语言的昵称表。
	/// </summary>
	public List<string> alternateForms = new List<string>();

	public LexemeDef()
	{
	}

	public LexemeDef(string conceptId, string form, string wordClass)
	{
		this.conceptId = conceptId ?? string.Empty;
		this.form = form ?? string.Empty;
		if (!string.IsNullOrEmpty(wordClass))
		{
			this.wordClass = wordClass;
		}
	}

	public LexemeDef(string conceptId, string form, string wordClass, List<string> alternateForms)
		: this(conceptId, form, wordClass)
	{
		if (alternateForms != null)
		{
			this.alternateForms.AddRange(alternateForms);
		}
	}
}
}