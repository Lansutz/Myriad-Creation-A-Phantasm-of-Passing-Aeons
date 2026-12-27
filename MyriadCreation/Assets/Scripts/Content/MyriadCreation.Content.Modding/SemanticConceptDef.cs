using System;
using System.Collections.Generic;

namespace MyriadCreation.Content.Modding
{
/// <summary>
/// 语义概念（语义场中的一个节点）：跨语言共享的概念清单，对应 Concepticon 的 concept set。
/// 只有带「模拟锚点」(anchorKind/anchorId) 且声明了 nameScopes 的概念才进入命名空间：
/// 能拿来起名的词必须对应游戏里真实存在的东西（物产/地貌），不是凭空编出来的词。
/// </summary>
[Serializable]
public class SemanticConceptDef
{
	public string conceptId = string.Empty;

	public string parentId = string.Empty;

	/// <summary>顶层语义场：nature / kin / society / economy / polity / quality / action。</summary>
	public string semanticField = string.Empty;

	/// <summary>中文释义，仅供编辑与校验阅读，不直接上屏。</summary>
	public string gloss = string.Empty;

	/// <summary>
	/// 模拟锚点种类（概念必须对应真实存在的内容实体才可进命名空间）：
	/// ""=纯概念（不进命名空间）；"goods"=Goods.json 物产；"terrain"=PlaceNameGenerator 地貌语义键；
	/// "epithet"=Epithets.json 人物词缀 id；"trait"=Traits.json 特质 id；"religion"=Religions.json 宗教 id。
	/// D206 起头衔不再是语义锚点：头衔是独立系统（Titles.json），各语言词形在 LanguageDef.titleForms，姓名以 title:&lt;titleId&gt; 源取用。
	/// </summary>
	public string anchorKind = string.Empty;

	public string anchorId = string.Empty;

	/// <summary>可参与命名的域（person / dynasty / settlement / polity / goods）；空 = 不参与命名。</summary>
	public List<string> nameScopes = new List<string>();

	/// <summary>命名权重 1..10；0 = 不参与命名。</summary>
	public int nameWeight = 0;

	public bool IsNameable
	{
		get
		{
			return nameScopes != null && nameScopes.Count > 0;
		}
	}

	public bool HasAnchor
	{
		get
		{
			return !string.IsNullOrEmpty(anchorKind) && !string.IsNullOrEmpty(anchorId);
		}
	}
}
}