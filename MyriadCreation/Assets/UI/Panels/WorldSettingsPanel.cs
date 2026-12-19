using System;
using System.Collections.Generic;
using MyriadCreation.App.Contracts;
using MyriadCreation.Core.Data;
using MyriadCreation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MyriadCreation.UI.Panels
{
    /// <summary>
    /// 当前世界的局内设置。只经 IGameSession 读写 Core DTO，不接触 Simulation 可变状态，
    /// 也不把世界规则写入 PlayerPrefs。
    /// </summary>
    public sealed class WorldSettingsPanel : MonoBehaviour
    {
        private const float PanelWidth = 760f;
        private const float ContentHeight = 620f;

        private GameObject _root;
        private Action _onClose;
        private ScrollRect _scroll;
        private TMP_InputField _settlementBuildings;
        private TMP_InputField _settlementFacilities;
        private TMP_InputField _districtBuildings;
        private TMP_InputField _districtFacilities;
        private TextMeshProUGUI _hint;
        private Button _applyButton;
        private Button _resetButton;

        public void Build(Transform parent, Action onClose)
        {
            _onClose = onClose;
            if (_root != null) DestroyImmediate(_root);

            var overlay = new GameObject("WorldSettingsOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            _root = overlay;
            overlay.transform.SetParent(parent, false);
            var overlayRect = overlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

            var viewport = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
            viewport.transform.SetParent(overlay.transform, false);
            var viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = new Vector2(0.5f, 0f);
            viewportRect.anchorMax = new Vector2(0.5f, 1f);
            viewportRect.offsetMin = new Vector2(-PanelWidth * 0.5f, 24f);
            viewportRect.offsetMax = new Vector2(PanelWidth * 0.5f, -24f);
            viewport.GetComponent<Image>().color = new Color(0.10f, 0.11f, 0.14f, 0.98f);

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0.5f, 1f);
            contentRect.anchorMax = new Vector2(0.5f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(PanelWidth, ContentHeight);
            _scroll = viewport.AddComponent<ScrollRect>();
            _scroll.viewport = viewportRect;
            _scroll.content = contentRect;
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 32f;

            float y = -30f;
            CreateText(content.transform, "Title", "局内设置", 32,
                new Color(0.88f, 0.75f, 0.45f), FontStyles.Bold,
                new Vector2(0f, y), new Vector2(460f, 42f));
            y -= 48f;
            CreateText(content.transform, "Scope", "仅作用于当前世界与当前存档，不改变其他存档或应用偏好。", 15,
                new Color(0.68f, 0.71f, 0.76f), FontStyles.Normal,
                new Vector2(0f, y), new Vector2(PanelWidth - 70f, 38f));
            y -= 56f;

            _settlementBuildings = CreateInput(content.transform, "聚落建筑上限", "SettlementBuildingLimit", ref y);
            _settlementFacilities = CreateInput(content.transform, "聚落设施上限", "SettlementFacilityLimit", ref y);
            _districtBuildings = CreateInput(content.transform, "单区划建筑上限", "DistrictBuildingLimit", ref y);
            _districtFacilities = CreateInput(content.transform, "单区划设施上限", "DistrictFacilityLimit", ref y);

            CreateText(content.transform, "CapacityRule",
                $"范围 0–{WorldRuleSettings.MaxStructureLimit}；0 禁止继续新建。调低上限不会删除既有建筑或设施。",
                14, new Color(0.68f, 0.71f, 0.76f), FontStyles.Normal,
                new Vector2(0f, y), new Vector2(PanelWidth - 70f, 44f));
            y -= 58f;
            _hint = CreateText(content.transform, "Hint", string.Empty, 15,
                new Color(0.82f, 0.72f, 0.46f), FontStyles.Normal,
                new Vector2(0f, y), new Vector2(PanelWidth - 70f, 42f));
            y -= 58f;

            _applyButton = CreateButton(content.transform, "应用局内设置", new Vector2(-240f, y), Apply);
            _resetButton = CreateButton(content.transform, "恢复局内默认", new Vector2(0f, y), ResetDefaults);
            CreateButton(content.transform, "返回", new Vector2(240f, y), () => _onClose?.Invoke());
            Refresh();
            _root.SetActive(false);
        }

        public void Show()
        {
            if (_root == null) return;
            UiSfx.PlayOpen();
            Refresh();
            if (_scroll != null) _scroll.verticalNormalizedPosition = 1f;
            _root.SetActive(true);
        }

        public void Hide()
        {
            if (_root != null && _root.activeSelf)
            {
                UiSfx.PlayClose();
                _root.SetActive(false);
            }
        }

        private void Refresh()
        {
            WorldRuleSettings rules = AppServices.GameSession?.GetWorldRuleSettings();
            bool hasWorld = rules != null;
            if (!hasWorld) rules = WorldRuleSettings.CreateDefault();
            SetValue(_settlementBuildings, rules.settlementBuildingLimit);
            SetValue(_settlementFacilities, rules.settlementFacilityLimit);
            SetValue(_districtBuildings, rules.districtBuildingLimit);
            SetValue(_districtFacilities, rules.districtFacilityLimit);
            if (_applyButton != null) _applyButton.interactable = hasWorld;
            if (_resetButton != null) _resetButton.interactable = hasWorld;
            if (_hint != null) _hint.text = hasWorld
                ? "修改后立即作用于当前世界；保存游戏时随世界写入。"
                : "当前没有已加载的世界，局内设置不可用。";
        }

        private void Apply()
        {
            IGameSession session = AppServices.GameSession;
            if (session == null || !session.HasWorld)
            {
                if (_hint != null) _hint.text = "当前没有可修改的世界。";
                return;
            }
            var rules = new WorldRuleSettings
            {
                settlementBuildingLimit = ReadValue(_settlementBuildings),
                settlementFacilityLimit = ReadValue(_settlementFacilities),
                districtBuildingLimit = ReadValue(_districtBuildings),
                districtFacilityLimit = ReadValue(_districtFacilities)
            };
            rules.Normalize();
            if (!session.TryUpdateWorldRuleSettings(rules))
            {
                if (_hint != null) _hint.text = "局内设置应用失败，原世界规则未改变。";
                return;
            }
            UiSfx.PlayClick();
            if (_hint != null) _hint.text = "局内规则已应用；保存游戏后写入当前存档。";
            Refresh();
            if (_hint != null) _hint.text = "局内规则已应用；保存游戏后写入当前存档。";
        }

        private void ResetDefaults()
        {
            IGameSession session = AppServices.GameSession;
            if (session == null || !session.TryUpdateWorldRuleSettings(WorldRuleSettings.CreateDefault())) return;
            UiSfx.PlayClick();
            Refresh();
            if (_hint != null) _hint.text = "已恢复当前世界的默认局内规则。";
        }

        private static int ReadValue(TMP_InputField input)
        {
            return input != null && int.TryParse(input.text, out int value) ? value : 0;
        }

        private static void SetValue(TMP_InputField input, int value)
        {
            if (input != null) input.text = value.ToString();
        }

        private TMP_InputField CreateInput(Transform parent, string label, string objectName, ref float y)
        {
            CreateText(parent, objectName + "Label", label, 18, Color.white, FontStyles.Normal,
                new Vector2(-170f, y), new Vector2(300f, 36f));
            var field = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_InputField));
            field.transform.SetParent(parent, false);
            var rect = field.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(210f, y);
            rect.sizeDelta = new Vector2(170f, 38f);
            field.GetComponent<Image>().color = new Color(0.16f, 0.17f, 0.21f);
            var input = field.GetComponent<TMP_InputField>();
            input.contentType = TMP_InputField.ContentType.IntegerNumber;
            input.characterLimit = 4;
            var text = CreateText(field.transform, "Text", "0", 18, Color.white, FontStyles.Normal,
                Vector2.zero, new Vector2(150f, 34f));
            input.textComponent = text;
            input.text = "0";
            y -= 52f;
            return input;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string value, int size,
            Color color, FontStyles style, Vector2 position, Vector2 dimensions)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            var text = obj.GetComponent<TextMeshProUGUI>();
            text.font = TMPFontUtility.GetChineseFont();
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.fontStyle = style;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(Transform parent, string label, Vector2 position, Action onClick)
        {
            var obj = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(200f, 44f);
            obj.GetComponent<Image>().color = new Color(0.17f, 0.18f, 0.22f);
            var button = obj.GetComponent<Button>();
            button.onClick.AddListener(() => onClick?.Invoke());
            var text = CreateText(obj.transform, "Label", label, 16, Color.white, FontStyles.Normal,
                Vector2.zero, new Vector2(190f, 40f));
            text.raycastTarget = false;
            return button;
        }
    }
}
