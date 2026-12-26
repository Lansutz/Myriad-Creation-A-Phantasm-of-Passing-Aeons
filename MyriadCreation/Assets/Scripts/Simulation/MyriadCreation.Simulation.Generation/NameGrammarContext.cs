using System.Collections.Generic;
using MyriadCreation.Content.Modding;

namespace MyriadCreation.Simulation.Generation
{
/// <summary>一次姓名生成/合法性校验的上下文：性别、语言、父母与家族名、避讳字、已用同辈名。</summary>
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
}
}