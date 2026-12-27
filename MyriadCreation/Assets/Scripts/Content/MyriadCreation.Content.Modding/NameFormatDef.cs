using System;
using System.Collections.Generic;

namespace MyriadCreation.Content.Modding
{
/// <summary>某语言在某命名域上的一组合法姓名/名称格式模板（槽位顺序、分隔符与约束）。</summary>
[Serializable]
public class NameFormatDef
{
	public string formatId = string.Empty;

	/// <summary>
	/// 该格式所依据的抽象格式原型（D207，见 NameFormatArchetypeCatalog；空 = 未声明）。
	/// 声明后，NameGrammar.ValidateFormat 会核对槽位序列与来源形状是否符合原型。
	/// </summary>
	public string archetypeId = string.Empty;

	public string languageId = string.Empty;

	/// <summary>命名域：person / dynasty / settlement / polity / goods（见 NamingScopes）。</summary>
	public string scope = "person";

	/// <summary>适用性别：any / male / female。</summary>
	public string gender = "any";

	/// <summary>同域同性别下优先使用的格式。</summary>
	public bool primary = false;

	public string separator = " ";

	public List<NameSlotDef> slots = new List<NameSlotDef>();
}
}