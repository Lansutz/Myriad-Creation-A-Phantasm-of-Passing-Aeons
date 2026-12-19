using System;
using System.IO;
using UnityEngine;

namespace MyriadCreation.Infrastructure.Save
{
    /// <summary>
    /// 存档目录与一次性旧档迁移。桌面播放器写到可执行文件旁的 Saves；编辑器写到 Unity 工程根目录 Saves。
    /// WebGL/移动等沙箱平台保留 persistentDataPath，因为浏览器不能任意写用户磁盘。
    /// </summary>
    public static class SaveStorageLayout
    {
        public const string SaveFolderName = "Saves";

        public static string GetSaveDirectory()
        {
#if UNITY_EDITOR
            return Normalize(Path.Combine(Application.dataPath, "..", SaveFolderName));
#elif UNITY_STANDALONE_OSX
            // dataPath = <Game>.app/Contents/Resources/Data；返回包含 .app 的游戏文件夹。
            return Normalize(Path.Combine(Application.dataPath, "../../../..", SaveFolderName));
#elif UNITY_STANDALONE
            // Windows/Linux dataPath = <游戏根目录>/<Product>_Data。
            return Normalize(Path.Combine(Application.dataPath, "..", SaveFolderName));
#else
            return Normalize(Path.Combine(Application.persistentDataPath, SaveFolderName));
#endif
        }

        public static string GetLegacySaveDirectory()
        {
            return Normalize(Path.Combine(Application.persistentDataPath, SaveFolderName));
        }

        /// <summary>
        /// 把旧 persistentDataPath/Saves 的主档与备份复制到新目录；新目录同名文件优先，旧文件绝不删除。
        /// 不迁移 .tmp，避免把崩溃残片当成有效存档。返回成功复制的文件数。
        /// </summary>
        public static int MigrateLegacySaves(string legacyDirectory, string targetDirectory, Action<string> logWarning = null)
        {
            if (string.IsNullOrEmpty(legacyDirectory) || string.IsNullOrEmpty(targetDirectory)) return 0;
            string legacy = Normalize(legacyDirectory);
            string target = Normalize(targetDirectory);
            if (AreSamePath(legacy, target) || !Directory.Exists(legacy)) return 0;

            int copied = 0;
            try
            {
                Directory.CreateDirectory(target);
                foreach (string source in Directory.GetFiles(legacy, "*", SearchOption.TopDirectoryOnly))
                {
                    string fileName = Path.GetFileName(source);
                    if (!fileName.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
                        && !fileName.EndsWith(".sav.bak", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string destination = Path.Combine(target, fileName);
                    if (File.Exists(destination)) continue;
                    string temporary = destination + ".migrate-" + Guid.NewGuid().ToString("N") + ".tmp";
                    try
                    {
                        File.Copy(source, temporary, false);
                        File.Move(temporary, destination);
                        copied++;
                    }
                    catch (Exception e)
                    {
                        logWarning?.Invoke($"[SaveStorageLayout] 旧档迁移失败（原档保留）: {source} ({e.Message})");
                    }
                    finally
                    {
                        try
                        {
                            if (File.Exists(temporary)) File.Delete(temporary);
                        }
                        catch
                        {
                            // 临时文件清理由下次启动或用户处理；不能因此删除旧档或覆盖新档。
                        }
                    }
                }
            }
            catch (Exception e)
            {
                logWarning?.Invoke($"[SaveStorageLayout] 无法迁移旧存档目录（原档保留）: {legacy} ({e.Message})");
            }
            return copied;
        }

        private static string Normalize(string path)
        {
            return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        private static bool AreSamePath(string left, string right)
        {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
#else
            return string.Equals(left, right, StringComparison.Ordinal);
#endif
        }
    }
}
