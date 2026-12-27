using System;

namespace MyriadCreation.Content.Definitions
{
/// <summary>
/// 神祇条目（D207 起以语义概念为准、不存专名；D208 起区分「神职」与「神格」）：
/// 神职 = 该神在宇宙/人间承担的职务职能（semantic id: society.belief.office.*）；
/// 神格 = 该神所是/所体现的神圣本原（semantic id: society.belief.nature.*）；
/// 主保对象 = 该神护佑的特定人群/行业/城市等（semantic id: society.belief.patronage.*，可空）。
/// 专名（耶和华、安拉……）属于语言层的历史与称呼，不写进内容表；同一组语义可以被任意多个宗教共享。
/// </summary>
[Serializable]
public struct Deity
{
	/// <summary>神职概念 id（SemanticConcepts.json 中 society.belief.office 下的叶子概念，如 office.warfare.war_god）。</summary>
	public string officeConceptId;

	/// <summary>神格概念 id（society.belief.nature 下的叶子概念，如 nature.cosmic.light）；无神格倾向的职能条目可留空。</summary>
	public string natureConceptId;

	/// <summary>主保对象概念 id（society.belief.patronage 下的叶子概念，可空；无主保观念的宗教留空）。</summary>
	public string patronageConceptId;

	/// <summary>该条目在本宗教内的主次分量 0..1；主神取 1.0，与 ReligionDef.chiefDeityOffice 对应。</summary>
	public float importance;
}
}
