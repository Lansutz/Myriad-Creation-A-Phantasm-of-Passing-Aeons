namespace MyriadCreation.Core.Constants
{
public static class GameConstants
{
	public const string GameNameEn = "Myriad Creation: A Phantasm of Passing Aeons";

	public const string GameNameZh = "纷繁的世界：一场流逝的幻景";

	public const string GameNameShort = "Myriad Creation";

	public const string Version = "0.1.0-alpha";

	// v18：FaithSaveData 增 religionId / denominationId / lineageFaithId，并保存宗派运行态。
	// religion 与 denomination 对无统一组织的 faith 均可为 -1。
	// v19：保存当前世界局内规则、组织空间承载关系，以及设施的宿主建筑／区划 ID。
	public const int SaveVersion = 19;

	public static string FullTitle => "Myriad Creation: A Phantasm of Passing Aeons\n纷繁的世界：一场流逝的幻景";
}
}
