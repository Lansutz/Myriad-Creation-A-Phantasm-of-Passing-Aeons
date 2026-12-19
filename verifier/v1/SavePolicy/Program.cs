using System;
using System.IO;
using MyriadCreation.App;
using MyriadCreation.App.Settings;
using MyriadCreation.Infrastructure.Save;
using MyriadCreation.Save.Contracts;
using UnityEngine;

internal static class Program
{
    private static int _assertions;
    private static void Check(bool condition, string message)
    {
        _assertions++;
        if (!condition) throw new Exception("ASSERT " + _assertions + ": " + message);
    }

    private static string Full(params string[] parts) => Path.GetFullPath(Path.Combine(parts));

    private static void Main()
    {
        int[] allowed = { 3, 5, 10, 20, 30 };
        Check(AutoSaveIntervalPolicy.DefaultMinutes == 10, "default interval");
        Check(AutoSaveIntervalPolicy.AllowedMinutes.Length == allowed.Length, "option count");
        for (int i = 0; i < allowed.Length; i++)
        {
            Check(AutoSaveIntervalPolicy.AllowedMinutes[i] == allowed[i], "option order " + i);
            Check(AutoSaveIntervalPolicy.Clamp(allowed[i]) == allowed[i], "valid clamp " + allowed[i]);
            Check(AutoSaveIntervalPolicy.IndexOf(allowed[i]) == i, "valid index " + allowed[i]);
        }
        int[] invalid = { int.MinValue, -30, -1, 0, 1, 2, 4, 6, 7, 9, 11, 19, 21, 29, 31, 60, int.MaxValue };
        foreach (int value in invalid)
        {
            Check(AutoSaveIntervalPolicy.Clamp(value) == 10, "invalid clamp " + value);
            Check(AutoSaveIntervalPolicy.IndexOf(value) == 2, "invalid index " + value);
        }

        foreach (int minutes in allowed)
        {
            var scheduler = new AutoSaveScheduler();
            Check(!scheduler.Advance(minutes * 60f - 1f, minutes, true), "before threshold " + minutes);
            Check(Math.Abs(scheduler.ElapsedSeconds - (minutes * 60f - 1f)) < 0.01f, "elapsed " + minutes);
            Check(scheduler.Advance(1f, minutes, true), "at threshold " + minutes);
            Check(scheduler.ElapsedSeconds == 0f, "reset after trigger " + minutes);
            Check(!scheduler.Advance(1f, minutes, true), "no immediate repeat " + minutes);
        }
        var timer = new AutoSaveScheduler();
        Check(!timer.Advance(30f, 3, true), "accumulate before pause");
        Check(!timer.Advance(30f, 3, false), "pause cannot save");
        Check(timer.ElapsedSeconds == 0f, "pause resets");
        Check(!timer.Advance(30f, 3, true), "restart after pause");
        Check(!timer.Advance(30f, 5, true), "interval change no trigger");
        Check(timer.ElapsedSeconds == 30f, "interval change discards old elapsed, then adds current delta");
        Check(timer.Advance(300f, 5, true), "new interval threshold");
        Check(timer.Advance(10000f, 3, true), "long frame triggers once");
        Check(!timer.Advance(0f, 3, true), "long frame no second trigger");
        float[] badDeltas = { 0f, -1f, float.NaN, float.PositiveInfinity, float.NegativeInfinity };
        foreach (float delta in badDeltas) Check(!timer.Advance(delta, 3, true), "invalid delta");
        timer.Reset();
        Check(timer.ElapsedSeconds == 0f, "explicit reset");

        string[] autoNames = { "autosave", "AutoSave", "AUTOSAVE", "aUtOsAvE", "Autosave" };
        foreach (string name in autoNames)
        {
            Check(SaveSlotRules.IsAutoSave(name), "reserved case " + name);
            Check(!SaveSlotRules.IsValidManualSaveName(name), "reserved manual " + name);
        }
        for (int i = 0; i < 256; i++)
        {
            string name = "manual_" + i.ToString("D3");
            Check(SaveSlotRules.IsValidSaveName(name), "manual valid " + i);
            Check(SaveSlotRules.IsValidManualSaveName(name), "manual unlimited " + i);
        }
        string[] invalidNames = { null, "", " ", "\t", "../x", "..", "a..b", "a/b", "a\\b", "/absolute", "a\0b" };
        foreach (string name in invalidNames)
        {
            Check(!SaveSlotRules.IsValidSaveName(name), "invalid save name");
            Check(!SaveSlotRules.IsValidManualSaveName(name), "invalid manual name");
        }

        string expectedLegacy = Full(Application.persistentDataPath, "Saves");
#if UNITY_EDITOR
        string expectedSave = Full(Application.dataPath, "..", "Saves");
#elif UNITY_STANDALONE_OSX
        string expectedSave = Full(Application.dataPath, "../../../..", "Saves");
#elif UNITY_STANDALONE
        string expectedSave = Full(Application.dataPath, "..", "Saves");
#else
        string expectedSave = expectedLegacy;
#endif
        Check(SaveStorageLayout.GetLegacySaveDirectory() == expectedLegacy, "legacy path");
        Check(SaveStorageLayout.GetSaveDirectory() == expectedSave, "active path");
#if UNITY_EDITOR || UNITY_STANDALONE
        Check(SaveStorageLayout.GetSaveDirectory() != expectedLegacy, "desktop leaves profile");
#endif
        Check(SaveStorageLayout.MigrateLegacySaves(expectedSave, expectedSave) == 0, "same path migration no-op");
        Check(SaveStorageLayout.MigrateLegacySaves(null, expectedSave) == 0, "null legacy");
        Check(SaveStorageLayout.MigrateLegacySaves(expectedLegacy, null) == 0, "null target");

        string root = Path.Combine(Path.GetTempPath(), "MyriadCreation.SavePolicy." + Guid.NewGuid().ToString("N"));
        string legacy = Path.Combine(root, "legacy");
        string target = Path.Combine(root, "target");
        Directory.CreateDirectory(legacy);
        try
        {
            File.WriteAllText(Path.Combine(legacy, "old.sav"), "old-main");
            File.WriteAllText(Path.Combine(legacy, "old.sav.bak"), "old-backup");
            File.WriteAllText(Path.Combine(legacy, "orphan.sav.bak"), "orphan-backup");
            File.WriteAllText(Path.Combine(legacy, "conflict.sav"), "legacy-conflict");
            File.WriteAllText(Path.Combine(legacy, "conflict.sav.bak"), "legacy-conflict-backup");
            File.WriteAllText(Path.Combine(legacy, "ignore.sav.tmp"), "temp");
            File.WriteAllText(Path.Combine(legacy, "ignore.txt"), "text");
            Directory.CreateDirectory(target);
            File.WriteAllText(Path.Combine(target, "conflict.sav"), "target-wins");
            File.WriteAllText(Path.Combine(target, "conflict.sav.bak"), "target-backup-wins");
            int copied = SaveStorageLayout.MigrateLegacySaves(legacy, target);
            Check(copied == 3, "copy exactly three sav/bak files, skip conflict");
            Check(File.ReadAllText(Path.Combine(target, "old.sav")) == "old-main", "main copied");
            Check(File.ReadAllText(Path.Combine(target, "old.sav.bak")) == "old-backup", "backup copied");
            Check(File.ReadAllText(Path.Combine(target, "orphan.sav.bak")) == "orphan-backup", "orphan backup copied");
            Check(File.ReadAllText(Path.Combine(target, "conflict.sav")) == "target-wins", "target conflict preserved");
            Check(File.ReadAllText(Path.Combine(target, "conflict.sav.bak")) == "target-backup-wins", "target backup conflict preserved");
            Check(File.ReadAllText(Path.Combine(legacy, "conflict.sav.bak")) == "legacy-conflict-backup", "legacy conflict backup retained");
            Check(!File.Exists(Path.Combine(target, "ignore.sav.tmp")), "tmp not migrated");
            Check(!File.Exists(Path.Combine(target, "ignore.txt")), "txt not migrated");
            Check(File.Exists(Path.Combine(legacy, "old.sav")), "source main retained");
            Check(File.Exists(Path.Combine(legacy, "old.sav.bak")), "source backup retained");
            Check(File.Exists(Path.Combine(legacy, "orphan.sav.bak")), "source orphan retained");
            Check(SaveStorageLayout.MigrateLegacySaves(legacy, target) == 0, "repeat migration no overwrite");
            Check(Directory.GetFiles(target, "*.migrate-*.tmp").Length == 0, "no migration temp remains");
            Check(SaveStorageLayout.MigrateLegacySaves(Path.Combine(root, "missing"), target) == 0, "missing legacy no-op");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
        Console.WriteLine("SAVE_POLICY_CORE_CHECK_OK assertions=" + _assertions);
    }
}
