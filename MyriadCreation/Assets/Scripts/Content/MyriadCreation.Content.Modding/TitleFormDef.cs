using System;

namespace MyriadCreation.Content.Modding
{
/// <summary>某语言对某头衔的词形（如 Laethis 的 title_king → Rik）。头衔本身是独立系统，这里只存「该语言怎么称呼它」。</summary>
[Serializable]
public class TitleFormDef
{
	public string titleId = string.Empty;

	public string word = string.Empty;
}
}