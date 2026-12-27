using System;

namespace MyriadCreation.Content.Modding
{
/// <summary>
/// 姓名格式中的一个槽位。source 是取词来源：
/// pool:given / pool:family / pool:city（语言词池）；
/// lexicon:&lt;conceptId&gt;（语义概念→词位表）；
/// kin:father.given / kin:mother.given / kin:father.family / kin:mother.family / kin:self.family / kin:parent.clan（亲属继承）；
/// title:&lt;titleId&gt;（该语言的头衔词形→「头衔变名字」的语素）；
/// compound:&lt;src1&gt;+&lt;src2&gt;[+&lt;src3&gt;[+&lt;src4&gt;]]（复合语素串：各段取词后直接相接，如双词干名、神名祈愿名、行辈字+名）。
/// </summary>
[Serializable]
public class NameSlotDef
{
	public string role = "given";

	public string source = "pool:given";

	public bool required = true;

	public string separator = " ";

	/// <summary>词形/槽位性别：any / male / female。</summary>
	public string gender = "any";

	/// <summary>同一槽位允许出现的最大次数；1 = 只能出现一次，&gt;1 = 可重复（如 nasab 父名链）。</summary>
	public int maxCount = 1;

	/// <summary>派生后缀（-sson/-dóttir、-ovich/-ovna、-ili、-ides、-iin 等）：接在槽位取值末尾，随值一起显示与校验。</summary>
	public string suffix = "";

	/// <summary>
	/// 派生方式（D210，取值见 NameDerivations）：none / suffix / root / truncate。
	/// 空串或 none 时保持 D206 行为：suffix 非空即按 suffix 处理（旧数据向后兼容）。
	/// </summary>
	public string derivation = NameDerivations.None;
}

/// <summary>D210：姓名槽位派生方式的枚举式常量（以字符串存 JSON，避免 Unity JsonUtility 的枚举数值化问题）。</summary>
public static class NameDerivations
{
	public const string None = "none";

	/// <summary>在来源取值后接 slot.suffix（-sson/-ovich 等）。</summary>
	public const string Suffix = "suffix";

	/// <summary>去词尾变格：把词位在 alternateForms 里的屈折/变格形还原为词库基形；来源不是词位时按词位表匹配，未命中则原样。</summary>
	public const string Root = "root";

	/// <summary>取自词位 alternateForms 的替代/昵称形（如 Александр → Саша）；无替代形时生成失败，不在代码里硬切。</summary>
	public const string Truncate = "truncate";

	public static bool IsValid(string value)
	{
		return string.IsNullOrEmpty(value) || value == None || value == Suffix || value == Root || value == Truncate;
	}

	/// <summary>把空串归一为 none；显式写了 suffix 的旧数据仍按 suffix 派生。</summary>
	public static string Effective(string derivation, string suffix)
	{
		if (string.IsNullOrEmpty(derivation))
		{
			return string.IsNullOrEmpty(suffix) ? None : Suffix;
		}
		if (derivation == None && !string.IsNullOrEmpty(suffix))
		{
			return Suffix;
		}
		return derivation;
	}
}
}