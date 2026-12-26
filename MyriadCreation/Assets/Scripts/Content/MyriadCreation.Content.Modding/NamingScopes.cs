namespace MyriadCreation.Content.Modding
{
/// <summary>
/// 允许进入命名空间的实体域白名单。只收录游戏系统里真实存在、且会在模拟里被称呼的实体；
/// 刻意保持很短——命名空间「不过于繁荣」。
/// </summary>
public static class NamingScopes
{
	public const string Person = "person";

	public const string Dynasty = "dynasty";

	public const string Settlement = "settlement";

	public const string Polity = "polity";

	public const string Goods = "goods";

	public static readonly string[] All = new string[5] { "person", "dynasty", "settlement", "polity", "goods" };

	public static bool IsValid(string scope)
	{
		if (string.IsNullOrEmpty(scope))
		{
			return false;
		}
		for (int i = 0; i < All.Length; i++)
		{
			if (All[i] == scope)
			{
				return true;
			}
		}
		return false;
	}
}
}