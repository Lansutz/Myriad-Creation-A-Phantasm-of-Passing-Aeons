using System.Collections.Generic;
using MyriadCreation.Content.Modding;

namespace MyriadCreation.Simulation.Generation
{
/// <summary>一次姓名生成/合法性校验的上下文：性别、语言、父母与家族名、避讳字、已用同辈名、宗教上下文（D209）。</summary>
public class NameGrammarContext
{
	public bool isMale;

	public LanguageDef language;

	public string fatherGiven = string.Empty;

	public string fatherFamily = string.Empty;

	public string motherGiven = string.Empty;

	public string motherFamily = string.Empty;

	public string selfFamily = string.Empty;

	public string clanName = string.Empty;

	/// <summary>避讳字串：名中出现其中任意一字即不合法（如汉语避讳）。</summary>
	public string tabooCharacters = string.Empty;

	public List<string> siblingGivenNames = new List<string>();

	/// <summary>
	/// 宗教/信仰上下文（D209）：人物所属信仰的 id（FaithSystem.faithId；-1 = 无）。
	/// 只是命名上下文标记，不改变人物存档字段；没有宗教上下文时 office:/nature: 语素不可用。
	/// </summary>
	public int religionId = -1;

	/// <summary>主神神职概念 id（society.belief.office.*，D209）；office:&lt;概念&gt; 语素须与此一致。</summary>
	public string primaryOfficeConceptId = string.Empty;

	/// <summary>主神神格概念 id（society.belief.nature.*，D209）；nature:&lt;概念&gt; 语素须与此一致。</summary>
	public string primaryNatureConceptId = string.Empty;

	/// <summary>主保对象概念 id（society.belief.patronage.*，D209）；随上下文携带，供后续姓名/称号扩展使用。</summary>
	public string patronageConceptId = string.Empty;

	/// <summary>物产上下文（D211）：当前命名的物产概念 id（须在 goods 命名空间可名）；goods:primary 语素读取它。</summary>
	public string goodsConceptId = string.Empty;

	/// <summary>物产产地/限定词（D211，可选）：如产地聚落名或品质词；goods:origin 语素读取它。</summary>
	public string goodsOrigin = string.Empty;

	/// <summary>聚落名后缀语义键（D211）：place:primary 语素读取它（home/city/port/fort/region 等）。</summary>
	public string placeSuffixSemantic = "home";
}
}