using System;

namespace MyriadCreation.Content.Modding
{
/// <summary>
/// 姓名格式中的一个槽位。source 是取词来源：
/// pool:given / pool:family / pool:city（语言词池）；
/// lexicon:&lt;conceptId&gt;（语义概念→词位表）；
/// kin:father.given / kin:mother.given / kin:father.family / kin:mother.family / kin:self.family / kin:parent.clan（亲属继承）；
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
}
}