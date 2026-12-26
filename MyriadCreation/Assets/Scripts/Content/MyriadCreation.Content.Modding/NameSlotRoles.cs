namespace MyriadCreation.Content.Modding
{
/// <summary>姓名槽位的角色词表（跨语言通用；具体顺序与是否必填由 NameFormatDef 决定）。</summary>
public static class NameSlotRoles
{
	public const string Given = "given";

	public const string Family = "family";

	public const string Patronymic = "patronymic";

	public const string Matronymic = "matronymic";

	public const string Generation = "generation";

	public const string Clan = "clan";

	public const string Nisba = "nisba";

	public const string Epithet = "epithet";

	public const string Dynasty = "dynasty";

	public static readonly string[] All = new string[9] { "given", "family", "patronymic", "matronymic", "generation", "clan", "nisba", "epithet", "dynasty" };

	public static bool IsValid(string role)
	{
		if (string.IsNullOrEmpty(role))
		{
			return false;
		}
		for (int i = 0; i < All.Length; i++)
		{
			if (All[i] == role)
			{
				return true;
			}
		}
		return false;
	}
}
}