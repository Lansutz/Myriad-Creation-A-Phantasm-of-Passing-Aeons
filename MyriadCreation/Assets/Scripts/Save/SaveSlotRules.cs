using System;
using System.IO;

namespace MyriadCreation.Save.Contracts
{
    /// <summary>存档文件名与系统保留栏位规则；不依赖 Unity，供文件层和 UI 共用。</summary>
    public static class SaveSlotRules
    {
        public const string AutoSaveSlotName = "autosave";

        /// <summary>拒绝空名、路径分隔符、".." 与文件系统非法字符，避免读写穿出 Saves 目录。</summary>
        public static bool IsValidSaveName(string saveName)
        {
            if (string.IsNullOrWhiteSpace(saveName)) return false;
            if (saveName.IndexOf('/') >= 0 || saveName.IndexOf('\\') >= 0) return false;
            if (saveName.Contains("..")) return false;
            return saveName.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
        }

        /// <summary>保留名按大小写不敏感处理，避免在不同文件系统上出现多个“自动存档位”。</summary>
        public static bool IsAutoSave(string saveName)
        {
            return string.Equals(saveName, AutoSaveSlotName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>手动存档数量不设栏位上限，但不能占用系统唯一的自动存档名。</summary>
        public static bool IsValidManualSaveName(string saveName)
        {
            return IsValidSaveName(saveName) && !IsAutoSave(saveName);
        }
    }
}
