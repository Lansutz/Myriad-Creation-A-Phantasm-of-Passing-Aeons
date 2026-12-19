using MyriadCreation.Save.Contracts;

namespace MyriadCreation.Infrastructure.Save
{
/// <summary>`ISaveSlotService` 的 Infrastructure 实现：委托既有 `SaveSystem` 静态入口。</summary>
public sealed class SaveSlotService : ISaveSlotService
{
	public string GetSaveDirectory()
	{
		return SaveSystem.GetSaveDirectory();
	}

	public string AutoSaveSlotName => SaveSystem.AutoSaveSlotName;

	public bool IsAutoSave(string saveName)
	{
		return SaveSystem.IsAutoSaveSlot(saveName);
	}

	public bool IsValidManualSaveName(string saveName)
	{
		return SaveSystem.IsValidManualSaveName(saveName);
	}

	public string[] ListSaves()
	{
		return SaveSystem.ListSaves();
	}

	public bool DeleteSave(string saveName)
	{
		return SaveSystem.DeleteSave(saveName);
	}
}
}
