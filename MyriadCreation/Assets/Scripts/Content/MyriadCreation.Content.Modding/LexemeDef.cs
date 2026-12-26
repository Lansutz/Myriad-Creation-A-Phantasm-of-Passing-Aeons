using System;

namespace MyriadCreation.Content.Modding
{
/// <summary>某语言词库里的一个词位：把跨语言概念 conceptId 映射到该语言的形式（form）。</summary>
[Serializable]
public class LexemeDef
{
	public string conceptId = string.Empty;

	public string form = string.Empty;

	public string wordClass = "noun";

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
}
}