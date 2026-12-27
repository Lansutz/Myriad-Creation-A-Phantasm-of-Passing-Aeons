using System;
using System.Collections.Generic;

namespace MyriadCreation.Content.Definitions
{
/// <summary>
/// 神祇条目（D207 起以「神职/神格」为准，不再存专名）：
/// 神祇身份 = 语义目录里的神格概念 id（society.belief.office.*），如 creator/sovereign/wisdom/light/time。
/// 专名（耶和华、安拉……）属于语言层的历史与称呼，不写进内容表；同一神格可以被任意多个宗教共享。
/// </summary>
[Serializable]
public struct Deity
{
	/// <summary>神格概念 id（SemanticConcepts.json 中 society.belief.office 下的子概念）。</summary>
	public string officeConceptId;

	/// <summary>该神格在本宗教内的主次分量 0..1；主神取 1.0，与 ReligionDef.chiefDeityOffice 对应。</summary>
	public float importance;
}
}