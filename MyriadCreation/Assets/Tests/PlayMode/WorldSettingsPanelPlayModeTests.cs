using System;
using System.Collections;
using MyriadCreation.App.Contracts;
using MyriadCreation.Core.Contracts;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.UI.Panels;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MyriadCreation.Tests.PlayMode
{
    public sealed class WorldSettingsPanelPlayModeTests
    {
        private GameObject _canvas;
        private FakeSession _session;

        [SetUp]
        public void SetUp()
        {
            AppServices.Reset();
            _session = new FakeSession();
            AppServices.RegisterGameSession(_session);
            _canvas = new GameObject("WorldSettingsTestCanvas", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var panelObject = new GameObject("WorldSettingsPanel", typeof(RectTransform));
            panelObject.transform.SetParent(_canvas.transform, false);
            var panel = panelObject.AddComponent<WorldSettingsPanel>();
            panel.Build(_canvas.transform, () => { });
            panel.Show();
        }

        [TearDown]
        public void TearDown()
        {
            if (_canvas != null) UnityEngine.Object.DestroyImmediate(_canvas);
            AppServices.Reset();
        }

        [UnityTest]
        public IEnumerator Apply_ChangesOnlyCurrentWorldRules_AndResetRestoresDefaults()
        {
            yield return null;
            SetText("SettlementBuildingLimit", "17");
            SetText("SettlementFacilityLimit", "18");
            SetText("DistrictBuildingLimit", "3");
            SetText("DistrictFacilityLimit", "4");
            FindButton("应用局内设置").onClick.Invoke();
            yield return null;
            Assert.AreEqual(17, _session.Rules.settlementBuildingLimit);
            Assert.AreEqual(18, _session.Rules.settlementFacilityLimit);
            Assert.AreEqual(3, _session.Rules.districtBuildingLimit);
            Assert.AreEqual(4, _session.Rules.districtFacilityLimit);
            Assert.IsFalse(PlayerPrefs.HasKey("MyriadCreation.Settings.SettlementBuildingLimit"),
                "世界规则不得混入应用 PlayerPrefs");

            SetText("SettlementBuildingLimit", "99999");
            FindButton("应用局内设置").onClick.Invoke();
            Assert.AreEqual(WorldRuleSettings.MaxStructureLimit, _session.Rules.settlementBuildingLimit);
            FindButton("恢复局内默认").onClick.Invoke();
            yield return null;
            Assert.AreEqual(WorldRuleSettings.DefaultSettlementBuildingLimit,
                _session.Rules.settlementBuildingLimit);
            Assert.AreEqual(WorldRuleSettings.DefaultDistrictFacilityLimit,
                _session.Rules.districtFacilityLimit);
            var scroll = _canvas.GetComponentInChildren<ScrollRect>(true);
            Assert.IsNotNull(scroll);
            Assert.IsTrue(scroll.vertical);
        }

        private TMP_InputField Field(string name)
        {
            foreach (var field in _canvas.GetComponentsInChildren<TMP_InputField>(true))
                if (field.gameObject.name == name) return field;
            throw new AssertionException("Missing input: " + name);
        }

        private void SetText(string name, string value) => Field(name).text = value;

        private Button FindButton(string label)
        {
            foreach (var button in _canvas.GetComponentsInChildren<Button>(true))
            {
                var text = button.GetComponentInChildren<TMP_Text>(true);
                if (text != null && text.text == label) return button;
            }
            throw new AssertionException("Missing button: " + label);
        }

        private sealed class FakeSession : IGameSession
        {
            public WorldRuleSettings Rules = WorldRuleSettings.CreateDefault();
            public bool HasWorld => true;
            public bool IsPlaying => true;
            public bool IsPaused => false;
            public float GameSpeed => 1f;
            public GameState CurrentState => GameState.Paused;
            public event Action<GameState> OnGameStateChanged { add { } remove { } }
            public void ConfigureNewGameDefaults(int mapWidth, int mapHeight, int seed, MapWrapMode wrapMode) { }
            public void StartNewGame(NewGameRequestDto request) { }
            public void StartNewGameAsync(NewGameRequestDto request, Action onComplete) { }
            public void StartNewGameAsync(Action onComplete) { }
            public void SaveGame(string saveName) { }
            public bool TrySaveGame(string saveName) => true;
            public void LoadGame(string saveName) { }
            public void SetGameSpeed(float speed) { }
            public void ChangeState(GameState state) { }
            public void ReturnToMainMenu() { }
            public WorldRuleSettings GetWorldRuleSettings() => Rules.Clone();
            public bool TryUpdateWorldRuleSettings(WorldRuleSettings settings)
            {
                Rules = WorldRuleSettings.NormalizeOrDefault(settings);
                return true;
            }
        }
    }
}
