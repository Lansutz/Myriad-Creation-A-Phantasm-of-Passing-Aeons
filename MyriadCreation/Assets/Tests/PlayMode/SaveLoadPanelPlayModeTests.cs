using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TMPro;
using MyriadCreation.App.Contracts;
using MyriadCreation.Infrastructure.Save;
using MyriadCreation.Save.Contracts;
using MyriadCreation.Simulation.Units;
using MyriadCreation.Simulation.WorldState;
using MyriadCreation.UI.Panels;
using MyriadCreation.World.Generation;

namespace MyriadCreation.Tests
{
    /// <summary>存档面板删除、固定自动档、真实滚动与手动命名保存的 PlayMode 交互回归。</summary>
    public class SaveLoadPanelPlayModeTests
    {
        private string SaveName;
        private GameObject _canvas;
        private GameObject _panelObj;
        private GameWorld _world;
        private readonly List<string> _cleanupNames = new List<string>();
        private string _temporaryDirectory;

        [SetUp]
        public void SetUp()
        {
            // 每个用例使用唯一档名，避免覆盖开发者机器上已有的同名测试存档。
            SaveName = "__ui_save_panel_" + Guid.NewGuid().ToString("N");
            AppServices.Reset();
            AppServices.RegisterSaveSlots(new SaveSlotService());
        }

        [TearDown]
        public void TearDown()
        {
            if (_panelObj != null) UnityEngine.Object.DestroyImmediate(_panelObj);
            if (_canvas != null) UnityEngine.Object.DestroyImmediate(_canvas);
            if (_world != null) UnityEngine.Object.DestroyImmediate(_world.gameObject);
            for (int i = 0; i < _cleanupNames.Count; i++) SaveSystem.DeleteSave(_cleanupNames[i]);
            _cleanupNames.Clear();
            MapUnitRegistry.Clear();
            AppServices.Reset();
            try
            {
                if (!string.IsNullOrEmpty(_temporaryDirectory) && Directory.Exists(_temporaryDirectory))
                    Directory.Delete(_temporaryDirectory, true);
            }
            catch (Exception)
            {
                // 临时目录清理由系统兜底，不掩盖行为断言。
            }
        }

        private void CreateSaveFile()
        {
            var go = new GameObject("SavePanelTestWorld");
            _world = go.AddComponent<GameWorld>();
            _world.mapWidth = 24;
            _world.mapHeight = 12;
            _world.SetupOptions = WorldSetupOptions.CreateStandard();
            _world.InitializeWorld();
            _world.GenerateTerrain(7);
            Assert.IsTrue(SaveSystem.SaveGame(_world, SaveName), "前置：测试存档应写入成功");
            if (!_cleanupNames.Contains(SaveName)) _cleanupNames.Add(SaveName);
        }

        private static void CreatePlaceholder(string directory, string saveName)
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, saveName + ".sav"), "ui-list-placeholder");
        }

        private void CreateRealPlaceholder(string saveName)
        {
            CreatePlaceholder(SaveSystem.GetSaveDirectory(), saveName);
            if (!_cleanupNames.Contains(saveName)) _cleanupNames.Add(saveName);
        }

        private SaveLoadPanel CreatePanel(Action<string> onSelectSave = null,
            Func<string, bool> onSaveManual = null)
        {
            _canvas = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            _panelObj = new GameObject("SaveLoadPanel", typeof(RectTransform));
            _panelObj.transform.SetParent(_canvas.transform, false);
            var panel = _panelObj.AddComponent<SaveLoadPanel>();
            panel.Build(_canvas.transform, onSelectSave, () => { }, onSaveManual);
            panel.Show();
            return panel;
        }

        private RectTransform FindContent()
        {
            return _canvas.transform.Find("SaveLoadOverlay/Panel/Viewport/Content") as RectTransform;
        }

        private Transform FindSaveItem(string saveName)
        {
            RectTransform content = FindContent();
            Assert.IsNotNull(content, "应存在存档列表 Content");
            for (int i = 0; i < content.childCount; i++)
            {
                Transform item = content.GetChild(i);
                var name = item.Find("Name")?.GetComponent<TMP_Text>();
                if (name != null && name.text == saveName) return item;
            }
            return null;
        }

        private Button FindButtonByLabel(string label)
        {
            Button[] buttons = _canvas.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                var text = buttons[i].GetComponentInChildren<TMP_Text>(true);
                if (text != null && text.text == label) return buttons[i];
            }
            return null;
        }

        [UnityTest]
        public IEnumerator SaveLoadPanel_DeleteNeedsConfirm_AndNeverTriggersLoad()
        {
            CreateSaveFile();
            string path = Path.Combine(SaveSystem.GetSaveDirectory(), SaveName + ".sav");
            Assert.IsTrue(File.Exists(path), "前置：存档文件应存在");

            int loadCalls = 0;
            CreatePanel(_ => loadCalls++);
            yield return null;

            Transform item = FindSaveItem(SaveName);
            Assert.IsNotNull(item, "应找到本测试的存档条目");
            Button deleteButton = item.Find("Delete")?.GetComponent<Button>();
            Assert.IsNotNull(deleteButton, "手动存档条目应有「删除」按钮");

            deleteButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(File.Exists(path), "第一次点删除不应真的删档（应进入确认态）");
            var label = deleteButton.GetComponentInChildren<TMP_Text>(true);
            Assert.AreEqual("确认删除", label.text, "第一次点删除后按钮文案应为「确认删除」");
            Assert.AreEqual(0, loadCalls, "删除操作不得触发加载存档");

            deleteButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(File.Exists(path), "第二次点「确认删除」应真的删除存档文件");
            Assert.AreEqual(0, loadCalls, "删除操作不得触发加载存档");
        }

        [UnityTest]
        public IEnumerator SaveLoadPanel_AutoSaveIsPinnedAndManualListActuallyScrolls()
        {
            _temporaryDirectory = Path.Combine(Path.GetTempPath(),
                "MyriadCreation.SaveLoadPanelTests", Guid.NewGuid().ToString("N"));
            var names = new List<string> { SaveSlotRules.AutoSaveSlotName };
            for (int i = 0; i < 12; i++) names.Add("scroll_manual_" + i.ToString("D2"));
            for (int i = 0; i < names.Count; i++) CreatePlaceholder(_temporaryDirectory, names[i]);
            AppServices.RegisterSaveSlots(new FakeSaveSlots(_temporaryDirectory, names));

            CreatePanel();
            yield return null;
            Canvas.ForceUpdateCanvases();

            RectTransform content = FindContent();
            Assert.GreaterOrEqual(content.childCount, 13);
            Transform autoItem = content.GetChild(0);
            Assert.AreEqual("自动存档", autoItem.Find("Name").GetComponent<TMP_Text>().text,
                "固定自动档必须置顶");
            Assert.IsFalse(autoItem.Find("Delete").gameObject.activeSelf,
                "固定自动档不得提供删除入口");

            var viewport = _canvas.transform.Find("SaveLoadOverlay/Panel/Viewport") as RectTransform;
            var scroll = viewport.GetComponent<ScrollRect>();
            Assert.IsNotNull(scroll, "大量手动档必须使用真实 ScrollRect");
            Assert.IsFalse(scroll.horizontal);
            Assert.IsTrue(scroll.vertical);
            Assert.AreSame(viewport, scroll.viewport);
            Assert.AreSame(content, scroll.content);
            Assert.Greater(content.rect.height, viewport.rect.height,
                "本用例的内容高度应超过视口，确保测试覆盖需要滚动的情形");
        }

        [UnityTest]
        public IEnumerator SaveLoadPanel_ManualSaveValidatesNameAndReportsRealResult()
        {
            string successName = SaveName + "_manual_success";
            string failureName = SaveName + "_manual_failure";
            string callbackName = null;
            CreatePanel(null, saveName =>
            {
                callbackName = saveName;
                if (saveName != successName) return false;
                CreateRealPlaceholder(saveName);
                return true;
            });
            yield return null;

            var input = _canvas.GetComponentInChildren<TMP_InputField>(true);
            Assert.IsNotNull(input, "保存模式应提供手动存档名输入框");
            Button saveButton = FindButtonByLabel("保存新档");
            Assert.IsNotNull(saveButton, "保存模式应提供「保存新档」按钮");
            var status = _canvas.transform.Find(
                "SaveLoadOverlay/Panel/ManualSaveStatus").GetComponent<TextMeshProUGUI>();

            input.text = "AutoSave";
            saveButton.onClick.Invoke();
            yield return null;
            Assert.IsNull(callbackName, "保留自动档名不得进入写盘回调");
            StringAssert.Contains("系统保留", status.text);

            input.text = successName;
            saveButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(successName, callbackName, "合法名称应原样传给保存回调");
            Assert.IsTrue(File.Exists(Path.Combine(SaveSystem.GetSaveDirectory(), successName + ".sav")));
            StringAssert.Contains("已保存", status.text);
            Assert.IsNotNull(FindSaveItem(successName), "保存成功后应刷新并显示新手动档");

            callbackName = null;
            input.text = successName;
            saveButton.onClick.Invoke();
            yield return null;
            Assert.IsNull(callbackName, "同名旧档第一次点击只能进入覆盖确认，不能立即写盘");
            StringAssert.Contains("确认覆盖", status.text);
            saveButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(successName, callbackName, "第二次点击才允许覆盖同名手动档");
            StringAssert.Contains("已保存", status.text);

            callbackName = null;
            input.text = successName.ToUpperInvariant();
            saveButton.onClick.Invoke();
            yield return null;
            Assert.IsNull(callbackName, "大小写变体在大小写不敏感文件系统上也应先确认覆盖");
            saveButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(successName.ToUpperInvariant(), callbackName,
                "第二次点击应沿用大小写不敏感的覆盖确认状态");

            input.text = failureName;
            saveButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(failureName, callbackName);
            StringAssert.Contains("写盘失败", status.text);
            StringAssert.Contains("旧存档保持不变", status.text);
            Assert.IsFalse(File.Exists(Path.Combine(SaveSystem.GetSaveDirectory(), failureName + ".sav")));
        }

        private sealed class FakeSaveSlots : ISaveSlotService
        {
            private readonly string _directory;
            private readonly List<string> _names;

            public FakeSaveSlots(string directory, List<string> names)
            {
                _directory = directory;
                _names = new List<string>(names);
            }

            public string AutoSaveSlotName => SaveSlotRules.AutoSaveSlotName;
            public string GetSaveDirectory() => _directory;
            public bool IsAutoSave(string saveName) => SaveSlotRules.IsAutoSave(saveName);
            public bool IsValidManualSaveName(string saveName) => SaveSlotRules.IsValidManualSaveName(saveName);
            public string[] ListSaves() => _names.ToArray();

            public bool DeleteSave(string saveName)
            {
                int index = _names.IndexOf(saveName);
                if (index < 0) return false;
                _names.RemoveAt(index);
                return true;
            }
        }
    }
}
