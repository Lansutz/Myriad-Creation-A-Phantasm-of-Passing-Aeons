using System;
using System.Collections.Generic;

namespace MyriadCreation.Content.Modding
{
/// <summary>
/// 姓名格式「原型」（D207）：从各文明真实姓名格式中抽象出来的可复用格式骨架。
/// 样本是各文明的实例，原型是系统自生成/架空时直接引用的格式类别（单名式、双词干式、神名祈愿式……）。
/// 具体语言在 NameFormats.json 的格式上标注 archetypeId，并受 <see cref="NameFormatArchetypeCatalog.Matches"/> 一致性校验。
/// </summary>
[Serializable]
public class NameFormatArchetypeDef
{
	public string archetypeId = string.Empty;

	/// <summary>命名域：person / dynasty / settlement / polity / goods（见 NamingScopes）。</summary>
	public string scope = "person";

	/// <summary>原型的中文类别名（如「单名式」「神名祈愿式」）。</summary>
	public string label = string.Empty;

	/// <summary>原型说明：结构特征与取样依据（仅供编辑与校验阅读，不直接上屏）。</summary>
	public string description = string.Empty;

	public List<NameFormatArchetypeSlotDef> slots = new List<NameFormatArchetypeSlotDef>();
}

/// <summary>原型中的一个槽位规格：允许哪些来源种类、是否可复合、是否要求/禁止某些语义概念、是否允许派生后缀。</summary>
[Serializable]
public class NameFormatArchetypeSlotDef
{
	public string role = "given";

	public bool required = true;

	/// <summary>该槽位在格式里允许的最大重复次数（格式的 maxCount 不得超过它）。</summary>
	public int maxCount = 1;

	/// <summary>是否允许派生后缀（suffix，如 -sson / -ovich / -ides）。</summary>
	public bool suffixAllowed = false;

	/// <summary>允许的来源种类（不带参数）：pool / lexicon / title / kin / compound。</summary>
	public List<string> sourceKinds = new List<string>();

	/// <summary>当 sourceKinds 含 pool 时，允许的词池名（given / family / city）；空表 = 不限。</summary>
	public List<string> poolNames = new List<string>();

	/// <summary>当 sourceKinds 含 kin 时，允许的亲属来源参数（如 father.given / father.family）；空表 = 不限。</summary>
	public List<string> kinArgs = new List<string>();

	/// <summary>复合来源的段数范围与各段允许的来源种类；compoundSegmentKinds 为空 = 不允许 compound。</summary>
	public int compoundMinSegments = 0;

	public int compoundMaxSegments = 0;

	public List<string> compoundSegmentKinds = new List<string>();

	/// <summary>槽位（或复合语素的某一段）必须含有的语义词概念（lexicon:&lt;conceptId&gt;）。空表 = 不要求。</summary>
	public List<string> requiredConcepts = new List<string>();

	/// <summary>槽位（或复合语素的任一段）不得含有的语义词概念。空表 = 不禁止。</summary>
	public List<string> forbiddenConcepts = new List<string>();
}
}