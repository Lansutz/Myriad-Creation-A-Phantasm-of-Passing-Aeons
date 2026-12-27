using System;
using MyriadCreation.Core.Enums;

namespace MyriadCreation.Content.Modding
{
[Serializable]
public class TitleDef
{
	public string titleId;

	public MyriadCreation.Core.Enums.TitleSuccessionMode successionMode;

	public string ownLawPreset = "";

	public TitleDerivedCategory category;

	public float rank;

	public float weight = 1f;

	public string semantic = "";

	/// <summary>头衔的通用称谓词（王/皇帝/可汗/公爵…）；语言另有 titleForms 时优先语言词形。</summary>
	public string titleName = "";
}
}
