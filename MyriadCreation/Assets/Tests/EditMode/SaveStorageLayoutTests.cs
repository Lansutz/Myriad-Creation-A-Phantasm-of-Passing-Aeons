using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using MyriadCreation.App;
using MyriadCreation.Infrastructure.Save;
using MyriadCreation.Save.Contracts;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>存档目录、非破坏性旧档迁移、保留栏位与自动存档计时回归。</summary>
    public class SaveStorageLayoutTests
    {
        private string _testRoot;

        [SetUp]
        public void SetUp()
        {
            _testRoot = Path.Combine(Path.GetTempPath(),
                "MyriadCreation.SaveStorageLayoutTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_testRoot);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (Directory.Exists(_testRoot)) Directory.Delete(_testRoot, true);
            }
            catch (Exception)
            {
                // 测试清理失败不应掩盖前面的行为断言。
            }
        }

        private static string Normalize(string path)
        {
            return Path.GetFullPath(path).TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        [Test]
        public void GetSaveDirectory_EditorUsesProjectRootInsteadOfLegacyPersistentPath()
        {
            string saveDirectory = SaveStorageLayout.GetSaveDirectory();
            Assert.AreEqual(SaveStorageLayout.SaveFolderName,
                new DirectoryInfo(saveDirectory).Name, "存档目录名应固定为 Saves");
#if UNITY_EDITOR
            string expected = Normalize(Path.Combine(
                Application.dataPath, "..", SaveStorageLayout.SaveFolderName));
            Assert.AreEqual(expected, saveDirectory, "编辑器应写 Unity 工程根目录/Saves");
            Assert.AreNotEqual(Normalize(SaveStorageLayout.GetLegacySaveDirectory()),
                saveDirectory, "桌面/编辑器新目录不应继续落到旧 persistentDataPath");
#endif
        }

        [Test]
        public void MigrateLegacySaves_CopiesMainAndBackupWithoutOverwritingOrDeleting()
        {
            string legacy = Path.Combine(_testRoot, "legacy");
            string target = Path.Combine(_testRoot, "target");
            Directory.CreateDirectory(legacy);
            Directory.CreateDirectory(target);

            File.WriteAllText(Path.Combine(legacy, "alpha.sav"), "old-alpha");
            File.WriteAllText(Path.Combine(legacy, "alpha.sav.bak"), "old-alpha-backup");
            File.WriteAllText(Path.Combine(legacy, "orphan.sav.bak"), "orphan-backup");
            File.WriteAllText(Path.Combine(legacy, "beta.sav"), "old-beta");
            File.WriteAllText(Path.Combine(legacy, "beta.sav.bak"), "old-beta-backup");
            File.WriteAllText(Path.Combine(target, "beta.sav"), "new-beta");
            File.WriteAllText(Path.Combine(target, "beta.sav.bak"), "new-beta-backup");
            File.WriteAllText(Path.Combine(legacy, "partial.sav.tmp"), "partial");
            File.WriteAllText(Path.Combine(legacy, "notes.txt"), "not-a-save");

            int copied = SaveStorageLayout.MigrateLegacySaves(legacy, target);

            Assert.AreEqual(3, copied, "应复制两个主档/备份组合中不存在的三个文件");
            Assert.AreEqual("old-alpha", File.ReadAllText(Path.Combine(target, "alpha.sav")));
            Assert.AreEqual("old-alpha-backup", File.ReadAllText(Path.Combine(target, "alpha.sav.bak")));
            Assert.AreEqual("orphan-backup", File.ReadAllText(Path.Combine(target, "orphan.sav.bak")),
                "只有备份的恢复档也必须迁移");
            Assert.AreEqual("new-beta", File.ReadAllText(Path.Combine(target, "beta.sav")),
                "新目录同名存档必须优先");
            Assert.AreEqual("new-beta-backup", File.ReadAllText(Path.Combine(target, "beta.sav.bak")),
                "新目录同名备份同样必须优先");
            Assert.AreEqual("old-beta", File.ReadAllText(Path.Combine(legacy, "beta.sav")),
                "冲突时旧档也必须保留");
            Assert.AreEqual("old-beta-backup", File.ReadAllText(Path.Combine(legacy, "beta.sav.bak")),
                "备份冲突时旧备份也不得删除");
            Assert.IsTrue(File.Exists(Path.Combine(legacy, "alpha.sav")), "迁移不得删除旧主档");
            Assert.IsTrue(File.Exists(Path.Combine(legacy, "alpha.sav.bak")), "迁移不得删除旧备份");
            Assert.IsFalse(File.Exists(Path.Combine(target, "partial.sav.tmp")), "不得迁移崩溃残片");
            Assert.IsFalse(File.Exists(Path.Combine(target, "notes.txt")), "不得迁移非存档文件");
            Assert.AreEqual(0, Directory.GetFiles(target, "*.tmp").Length, "成功后不得残留迁移临时文件");

            Assert.AreEqual(0, SaveStorageLayout.MigrateLegacySaves(legacy, target),
                "重复迁移不得重复计数或覆盖现有文件");
        }

        [Test]
        public void MigrateLegacySaves_SameMissingOrEmptyPathsReturnZeroWithoutWrites()
        {
            string same = Path.Combine(_testRoot, "same");
            Directory.CreateDirectory(same);
            File.WriteAllText(Path.Combine(same, "alpha.sav"), "alpha");
            Assert.AreEqual(0, SaveStorageLayout.MigrateLegacySaves(same, same),
                "新旧目录相同时不得自我复制");
            Assert.AreEqual("alpha", File.ReadAllText(Path.Combine(same, "alpha.sav")));
            Assert.AreEqual(0, SaveStorageLayout.MigrateLegacySaves(
                Path.Combine(_testRoot, "missing"), Path.Combine(_testRoot, "target")),
                "旧目录不存在时不应创建新目录或报错");
            Assert.AreEqual(0, SaveStorageLayout.MigrateLegacySaves(null, same));
            Assert.AreEqual(0, SaveStorageLayout.MigrateLegacySaves(string.Empty, same));
            Assert.AreEqual(0, SaveStorageLayout.MigrateLegacySaves(same, null));
            Assert.AreEqual(0, SaveStorageLayout.MigrateLegacySaves(same, string.Empty));
        }

        [Test]
        public void SaveSlotRules_AutoSaveIsSingleCaseInsensitiveReservedSlot()
        {
            Assert.AreEqual("autosave", SaveSlotRules.AutoSaveSlotName);
            Assert.IsTrue(SaveSlotRules.IsValidSaveName("autosave"));
            Assert.IsTrue(SaveSlotRules.IsAutoSave("AUTOSAVE"));
            Assert.IsFalse(SaveSlotRules.IsValidManualSaveName("AutoSave"));
            Assert.IsFalse(SaveSlotRules.IsValidManualSaveName("autosave"));
            Assert.IsTrue(SaveSlotRules.IsValidManualSaveName("autosave_001"),
                "只有精确保留名被禁止，不应误伤普通手动档");

            string[] invalid = { null, "", "   ", "..", "../evil", "a/b", "a\\b", "sub/../evil" };
            for (int i = 0; i < invalid.Length; i++)
            {
                Assert.IsFalse(SaveSlotRules.IsValidManualSaveName(invalid[i]));
            }
        }

        [Test]
        public void SaveSlotRules_ManualSlotNamesHaveNoFixedCountLimit()
        {
            for (int i = 0; i < 128; i++)
            {
                string saveName = "manual_" + i.ToString("D4");
                Assert.IsTrue(SaveSlotRules.IsValidManualSaveName(saveName));
                Assert.IsFalse(SaveSlotRules.IsAutoSave(saveName));
            }
        }
    }

    public class AutoSaveSchedulerTests
    {
        [Test]
        public void Advance_SupportsAllFiveRealTimeIntervals()
        {
            int[] expected = { 3, 5, 10, 20, 30 };
            for (int i = 0; i < expected.Length; i++)
            {
                var scheduler = new AutoSaveScheduler();
                int seconds = expected[i] * 60;
                Assert.IsFalse(scheduler.Advance(seconds - 1f, expected[i], true));
                Assert.IsTrue(scheduler.Advance(1f, expected[i], true),
                    expected[i] + " 分钟档应在达到现实时间后触发");
                Assert.AreEqual(0f, scheduler.ElapsedSeconds, 0.0001f, "触发后应重新计时");
                Assert.IsFalse(scheduler.Advance(1f, expected[i], true));
            }
        }

        [Test]
        public void Advance_PauseAndIntervalChangeResetElapsedTime()
        {
            var scheduler = new AutoSaveScheduler();
            Assert.IsFalse(scheduler.Advance(60f, 3, true));
            Assert.IsFalse(scheduler.Advance(1f, 3, false), "暂停/主菜单不能触发存档");
            Assert.AreEqual(0f, scheduler.ElapsedSeconds, 0.0001f, "暂停应清空本轮计时");

            Assert.IsFalse(scheduler.Advance(100f, 3, true));
            Assert.IsFalse(scheduler.Advance(1f, 5, true), "切换档位当帧不应沿用旧档累计时间");
            Assert.AreEqual(1f, scheduler.ElapsedSeconds, 0.0001f, "设置变化后应从当前帧重新计时");
            Assert.IsFalse(scheduler.Advance(298f, 5, true));
            Assert.IsTrue(scheduler.Advance(1f, 5, true));
        }

        [Test]
        public void Advance_LongFrameTriggersOnceAndInvalidDeltaDoesNotAccumulate()
        {
            var scheduler = new AutoSaveScheduler();
            Assert.IsTrue(scheduler.Advance(3600f, 3, true), "长帧达到阈值只触发一次");
            Assert.IsFalse(scheduler.Advance(0f, 3, true));
            Assert.IsFalse(scheduler.Advance(-1f, 3, true));
            Assert.IsFalse(scheduler.Advance(float.NaN, 3, true));
            Assert.IsFalse(scheduler.Advance(float.PositiveInfinity, 3, true));
            Assert.AreEqual(0f, scheduler.ElapsedSeconds, 0.0001f);
            Assert.IsFalse(scheduler.Advance(1f, 3, true), "长帧剩余时间不得形成连续补写");
            Assert.AreEqual(1f, scheduler.ElapsedSeconds, 0.0001f);

            scheduler.Reset();
            Assert.AreEqual(0f, scheduler.ElapsedSeconds, 0.0001f);
        }
    }
}
