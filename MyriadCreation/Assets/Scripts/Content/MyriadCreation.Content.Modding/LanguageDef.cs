using System;
using System.Collections.Generic;
using MyriadCreation.Core;

namespace MyriadCreation.Content.Modding
{
[Serializable]
public class LanguageDef
{
	public string languageId;

	public string glottocode = string.Empty;

	public string familyId = string.Empty;

	public string parentLanguageId = string.Empty;

	public List<string> sampleWords = new List<string>();

	public List<string> maleNames = new List<string>();

	public List<string> femaleNames = new List<string>();

	public List<string> familyNames = new List<string>();

	public List<string> cityNames = new List<string>();

	public List<PlaceSuffixDef> placeSuffixes = new List<PlaceSuffixDef>();

	public List<PlaceSuffixDef> terrainWords = new List<PlaceSuffixDef>();

	public List<LexemeDef> lexicon = new List<LexemeDef>();

	public List<NameFormatDef> nameFormats = new List<NameFormatDef>();

	/// <summary>该语言对头衔的词形（titleId → word）；也供姓名以 title:&lt;titleId&gt; 取「头衔变名字」的语素。</summary>
	public List<TitleFormDef> titleForms = new List<TitleFormDef>();

	/// <summary>统治者称谓的拼装模式：{base}=族群/地名基名，{title}=头衔词；空串回退默认模式。</summary>
	public string titlePattern = string.Empty;

	public string GetName()
	{
		return Localization.Get(languageId + "_name");
	}

	public string GetDescription()
	{
		return Localization.Get(languageId + "_desc");
	}

	public string GetScriptType()
	{
		return Localization.Get(languageId + "_script");
	}

	public string GetNamingStyle()
	{
		return Localization.Get(languageId + "_naming");
	}
}
}
