using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

using MyriadCreation.App.Contracts;
using MyriadCreation.UI.Common;
namespace MyriadCreation.UI.Panels
{
    /// <summary>统一列出 SaveSlots 的 .sav/.bak 档，支持手动命名保存、回调加载与垂直滚动；不依赖预制体。</summary>
    public class SaveLoadPanel : MonoBehaviour
    {
        [SerializeField] private Color panelBg = new Color(0.08f, 0.09f, 0.12f, 0.98f);
        [SerializeField] private Color titleColor = new Color(0.88f, 0.75f, 0.45f, 1f);
        [SerializeField] private Color itemBg = new Color(0.14f, 0.15f, 0.19f, 0.9f);
        [SerializeField] private Color itemHover = new Color(0.20f, 0.22f, 0.28f, 1f);
        [SerializeField] private Color itemText = new Color(0.85f, 0.85f, 0.88f, 1f);
        [SerializeField] private Color subText = new Color(0.55f, 0.55f, 0.60f, 1f);
        [SerializeField] private Color lineColor = new Color(0.35f, 0.35f, 0.40f, 1f);
        [SerializeField] private Color dangerColor = new Color(0.92f, 0.42f, 0.38f, 1f);

        private const string DeleteLabelText = "删除";
        private const string ConfirmDeleteLabelText = "确认删除";

        private GameObject _root;
        private Transform _listContent;
        private Action<string> _onSelectSave;
        private Action _onClose;
        private Func<string, bool> _onSaveManual;
        private TMP_InputField _saveNameInput;
        private TextMeshProUGUI _saveStatusText;
        private string _pendingOverwriteName;
        // 删除二次确认状态：同一条目点两次才真正删除；换条目/刷新/开关面板都会复位。
        private string _pendingDeleteName;
        private readonly Dictionary<string, TextMeshProUGUI> _deleteLabels = new Dictionary<string, TextMeshProUGUI>();

 /// <summary>构建存档选择面板</summary>
        public void Build(Transform parent, Action<string> onSelectSave, Action onClose,
            Func<string, bool> onSaveManual = null)
        {
            _onSelectSave = onSelectSave;
            _onClose = onClose;
            _onSaveManual = onSaveManual;

 // 半透明遮罩
            var overlayObj = new GameObject("SaveLoadOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlayObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            var ort = overlayObj.GetComponent<RectTransform>();
            ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one;
            ort.offsetMin = Vector2.zero; ort.offsetMax = Vector2.zero;
            overlayObj.transform.SetParent(parent, false);
            _root = overlayObj;

 // 主面板
            var panelObj = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelObj.GetComponent<Image>().color = panelBg;
            var prt = panelObj.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0.5f); prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(560, _onSaveManual != null ? 620 : 520);
            panelObj.transform.SetParent(overlayObj.transform, false);

 // 标题
            var titleObj = CreateText("Title", _onSaveManual != null ? "保存 / 加载世界" : "加载世界",
                28, titleColor, FontStyles.Bold);
            var trt = titleObj.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 1f); trt.anchoredPosition = new Vector2(0, -20);
            trt.sizeDelta = new Vector2(0, 40);
            titleObj.transform.SetParent(panelObj.transform, false);

 // 标题下划线
            var lineObj = new GameObject("TitleLine", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            lineObj.GetComponent<Image>().color = lineColor;
            var lrt = lineObj.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.5f, 1f); lrt.anchorMax = new Vector2(0.5f, 1f);
            lrt.pivot = new Vector2(0.5f, 1f); lrt.anchoredPosition = new Vector2(0, -65);
            lrt.sizeDelta = new Vector2(480, 1);
            lineObj.transform.SetParent(panelObj.transform, false);

 // 滚动列表视口
            var viewportObj = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
            viewportObj.GetComponent<Image>().color = new Color(0.10f, 0.11f, 0.14f, 0.6f);
            var vrt = viewportObj.GetComponent<RectTransform>();
            vrt.anchorMin = new Vector2(0f, 0f); vrt.anchorMax = new Vector2(1f, 1f);
            vrt.pivot = new Vector2(0.5f, 0.5f);
            vrt.offsetMin = new Vector2(30, _onSaveManual != null ? 172 : 80);
            vrt.offsetMax = new Vector2(-30, -80);
            viewportObj.transform.SetParent(panelObj.transform, false);

 // 列表内容
            var contentObj = new GameObject("Content", typeof(RectTransform));
            _listContent = contentObj.transform;
            var crt = contentObj.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(0, 0);
            contentObj.transform.SetParent(viewportObj.transform, false);

            // 真正的滚动绑定：大量手动档可滚动访问，而不是只被 Mask 裁切。
            var scrollRect = viewportObj.AddComponent<ScrollRect>();
            scrollRect.viewport = vrt;
            scrollRect.content = crt;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 32f;

            if (_onSaveManual != null) BuildManualSaveControls(panelObj.transform);

 // 关闭按钮
            var closeBtn = CreateButton("关闭", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 20), new Vector2(160, 44), () => { _onClose?.Invoke(); Hide(); });
            closeBtn.transform.SetParent(panelObj.transform, false);

            RefreshList();
        }

        private void BuildManualSaveControls(Transform panel)
        {
            var label = CreateText("ManualSaveLabel", "新存档名", 16, itemText, FontStyles.Normal);
            var lrt = label.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.zero; lrt.pivot = Vector2.zero;
            lrt.anchoredPosition = new Vector2(30, 126); lrt.sizeDelta = new Vector2(120, 32);
            label.transform.SetParent(panel, false);

            var inputObj = new GameObject("ManualSaveName", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image), typeof(TMP_InputField));
            var irt = inputObj.GetComponent<RectTransform>();
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.zero; irt.pivot = Vector2.zero;
            irt.anchoredPosition = new Vector2(145, 124); irt.sizeDelta = new Vector2(240, 36);
            inputObj.GetComponent<Image>().color = new Color(0.10f, 0.11f, 0.14f, 1f);
            inputObj.transform.SetParent(panel, false);

            var text = CreateText("Text", "", 16, itemText, FontStyles.Normal).GetComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.transform.SetParent(inputObj.transform, false);
            var trt = text.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10, 2); trt.offsetMax = new Vector2(-10, -2);

            var placeholder = CreateText("Placeholder", "输入手动存档名", 15, subText, FontStyles.Normal)
                .GetComponent<TextMeshProUGUI>();
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            placeholder.transform.SetParent(inputObj.transform, false);
            var prt = placeholder.GetComponent<RectTransform>();
            prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one;
            prt.offsetMin = new Vector2(10, 2); prt.offsetMax = new Vector2(-10, -2);

            _saveNameInput = inputObj.GetComponent<TMP_InputField>();
            _saveNameInput.textComponent = text;
            _saveNameInput.placeholder = placeholder;
            _saveNameInput.characterLimit = 64;
            _saveNameInput.lineType = TMP_InputField.LineType.SingleLine;
            _saveNameInput.onValueChanged.AddListener(_ => _pendingOverwriteName = null);
            _saveNameInput.text = SuggestManualSaveName();

            var saveButton = CreateButton("保存新档", new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-105, 144), new Vector2(150, 40), OnManualSaveClicked);
            saveButton.transform.SetParent(panel, false);

            _saveStatusText = CreateText("ManualSaveStatus", "手动档数量仅受磁盘空间限制；自动存档位由系统保留。",
                13, subText, FontStyles.Normal).GetComponent<TextMeshProUGUI>();
            _saveStatusText.alignment = TextAlignmentOptions.MidlineLeft;
            var srt = _saveStatusText.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.pivot = new Vector2(0.5f, 0);
            srt.anchoredPosition = new Vector2(0, 88); srt.sizeDelta = new Vector2(-60, 30);
            _saveStatusText.transform.SetParent(panel, false);
        }

        private static string SuggestManualSaveName()
        {
            return "manual_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
        }

        private void OnManualSaveClicked()
        {
            UiSfx.PlayClick();
            if (_saveNameInput == null || _onSaveManual == null) return;
            string saveName = (_saveNameInput.text ?? string.Empty).Trim();
            var slots = AppServices.SaveSlots;
            if (slots == null)
            {
                SetSaveStatus("存档服务尚未就绪。", dangerColor);
                return;
            }
            if (slots.IsAutoSave(saveName))
            {
                SetSaveStatus("autosave 是系统保留的自动存档位，请使用其他名称。", dangerColor);
                return;
            }
            if (!slots.IsValidManualSaveName(saveName))
            {
                SetSaveStatus("存档名不能为空，也不能包含路径分隔符、.. 或非法字符。", dangerColor);
                return;
            }

            bool overwriteExists = false;
            string[] existingNames = slots.ListSaves();
            for (int i = 0; existingNames != null && i < existingNames.Length; i++)
            {
                if (string.Equals(existingNames[i], saveName, StringComparison.OrdinalIgnoreCase))
                {
                    overwriteExists = true;
                    break;
                }
            }
            if (overwriteExists && !string.Equals(_pendingOverwriteName, saveName, StringComparison.OrdinalIgnoreCase))
            {
                _pendingOverwriteName = saveName;
                SetSaveStatus("同名手动档已存在；再次点击“保存新档”确认覆盖，写盘失败时旧档不变。", dangerColor);
                return;
            }

            _pendingOverwriteName = null;
            bool saved = _onSaveManual(saveName);
            if (!saved)
            {
                SetSaveStatus("写盘失败，旧存档保持不变；请检查游戏目录是否可写及磁盘空间。", dangerColor);
                return;
            }

            SetSaveStatus("已保存：" + saveName, itemText);
            RefreshList();
            _saveNameInput.text = SuggestManualSaveName();
        }

        private void SetSaveStatus(string message, Color color)
        {
            if (_saveStatusText == null) return;
            _saveStatusText.text = message;
            _saveStatusText.color = color;
        }

        /// <summary>刷新存档列表（以 SaveSystem 的存档目录/命名为唯一事实来源）。</summary>
        public void RefreshList()
        {
            // 列表重建：删除按钮的二次确认态一并复位。
            _pendingDeleteName = null;
            _deleteLabels.Clear();

 // 清空旧列表
            var contentRect = _listContent.GetComponent<RectTransform>();
            contentRect.anchoredPosition = Vector2.zero; // 刷新后回到顶部，固定自动档立即可见。
            for (int i = _listContent.childCount - 1; i >= 0; i--)
                Destroy(_listContent.GetChild(i).gameObject);

            // 目录、旧档迁移、保留栏位与命名规则统一由 SaveSlots 服务提供；
            // UI 不自行扫描另一套路径，也不再引用已废弃的 MapSaves/*.json 格式。
            string saveDir = AppServices.SaveSlots != null ? AppServices.SaveSlots.GetSaveDirectory() : "";
            string[] names = AppServices.SaveSlots != null ? AppServices.SaveSlots.ListSaves() : new string[0];
            if (names == null || names.Length == 0)
            {
                ShowEmptyHint("暂无存档");
                return;
            }

            // 自动档固定置顶，其余按最近写入时间倒序；时间只读取一次，避免排序比较器反复做文件 IO。
            var timestamps = new Dictionary<string, DateTime>(StringComparer.Ordinal);
            for (int i = 0; i < names.Length; i++) timestamps[names[i]] = GetSaveTimestamp(saveDir, names[i]);
            Array.Sort(names, (a, b) =>
            {
                bool aAuto = IsAutoSave(a);
                bool bAuto = IsAutoSave(b);
                if (aAuto != bAuto) return aAuto ? -1 : 1;
                int byTime = timestamps[b].CompareTo(timestamps[a]);
                return byTime != 0 ? byTime : string.CompareOrdinal(a, b);
            });

            float itemHeight = 72f;
            float spacing = 8f;
            float totalHeight = names.Length * (itemHeight + spacing);
            _listContent.GetComponent<RectTransform>().sizeDelta = new Vector2(0, totalHeight);

            for (int i = 0; i < names.Length; i++)
            {
                string fileName = names[i];
                DateTime modTime = timestamps[fileName];
                long size = GetSaveFileSize(saveDir, fileName);

                var item = CreateSaveItem(fileName, modTime, size, i, itemHeight, spacing);
                item.transform.SetParent(_listContent, false);
            }
        }

        private static bool IsAutoSave(string saveName)
        {
            return AppServices.SaveSlots != null && AppServices.SaveSlots.IsAutoSave(saveName);
        }

        /// <summary>存档文件时间：优先 .sav，其次 .bak（待恢复档）。</summary>
        private static DateTime GetSaveTimestamp(string dir, string saveName)
        {
            DateTime time = DateTime.MinValue;
            string savPath = Path.Combine(dir, saveName + ".sav");
            if (File.Exists(savPath)) time = File.GetLastWriteTime(savPath);
            string bakPath = savPath + ".bak";
            if (File.Exists(bakPath))
            {
                DateTime bakTime = File.GetLastWriteTime(bakPath);
                if (bakTime > time) time = bakTime;
            }
            return time;
        }

        private static long GetSaveFileSize(string dir, string saveName)
        {
            string savPath = Path.Combine(dir, saveName + ".sav");
            if (File.Exists(savPath)) return new FileInfo(savPath).Length;
            string bakPath = savPath + ".bak";
            return File.Exists(bakPath) ? new FileInfo(bakPath).Length : 0;
        }

        private void ShowEmptyHint(string text)
        {
            var hintObj = CreateText("EmptyHint", text, 18, subText, FontStyles.Normal);
            var hrt = hintObj.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.5f, 0.5f); hrt.anchorMax = new Vector2(0.5f, 0.5f);
            hrt.pivot = new Vector2(0.5f, 0.5f); hrt.anchoredPosition = Vector2.zero;
            hrt.sizeDelta = new Vector2(300, 30);
            hintObj.transform.SetParent(_listContent, false);
            _listContent.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 100);
        }

        private GameObject CreateSaveItem(string fileName, DateTime modTime, long sizeBytes, int index, float height, float spacing)
        {
            var itemObj = new GameObject($"SaveItem_{index}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            itemObj.GetComponent<Image>().color = itemBg;
            var irt = itemObj.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0f, 1f); irt.anchorMax = new Vector2(1f, 1f);
            irt.pivot = new Vector2(0.5f, 1f);
            irt.anchoredPosition = new Vector2(0, -index * (height + spacing));
            irt.sizeDelta = new Vector2(0, height);

            var btn = itemObj.GetComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = itemHover;
            colors.pressedColor = new Color(0.25f, 0.27f, 0.33f, 1f);
            colors.fadeDuration = 0.1f;
            btn.colors = colors;
            btn.onClick.AddListener(() =>
            {
                UiSfx.PlayClick();
                _onSelectSave?.Invoke(fileName);
                Hide();
            });

 // 存档名
            string displayName = IsAutoSave(fileName) ? "自动存档" : fileName;
            var nameObj = CreateText("Name", displayName, 20, itemText, FontStyles.Bold);
            var nrt = nameObj.GetComponent<RectTransform>();
            nrt.anchorMin = new Vector2(0f, 1f); nrt.anchorMax = new Vector2(1f, 1f);
            nrt.pivot = new Vector2(0f, 1f); nrt.anchoredPosition = new Vector2(16, -10);
            nrt.sizeDelta = new Vector2(-140, 28); // 右侧留出删除按钮空间
            nameObj.GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.TopLeft;
            nameObj.transform.SetParent(itemObj.transform, false);

 // 时间和大小
            string sizeStr = sizeBytes < 1024 ? $"{sizeBytes} B" :
                              sizeBytes < 1048576 ? $"{sizeBytes / 1024} KB" :
                              $"{sizeBytes / 1048576}.{(sizeBytes % 1048576) / 104858} MB";
            string info = $"{modTime:yyyy-MM-dd HH:mm}  |  {sizeStr}";
            var infoObj = CreateText("Info", info, 14, subText, FontStyles.Normal);
            var ifrt = infoObj.GetComponent<RectTransform>();
            ifrt.anchorMin = new Vector2(0f, 0f); ifrt.anchorMax = new Vector2(1f, 0f);
            ifrt.pivot = new Vector2(0f, 0f); ifrt.anchoredPosition = new Vector2(16, 10);
            ifrt.sizeDelta = new Vector2(-140, 20); // 右侧留出删除按钮空间
            infoObj.GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.BottomLeft;
            infoObj.transform.SetParent(itemObj.transform, false);

 // 删除按钮（红色小字；点一次进入确认态，再点一次才真正删除）
            var deleteObj = new GameObject("Delete", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            // 固定自动存档位只由后续自动保存覆盖，不提供手动删除入口。
            deleteObj.SetActive(!IsAutoSave(fileName));
            deleteObj.GetComponent<Image>().color = new Color(0.30f, 0.12f, 0.12f, 0.85f);
            var drt = deleteObj.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(1f, 0.5f); drt.anchorMax = new Vector2(1f, 0.5f);
            drt.pivot = new Vector2(1f, 0.5f);
            drt.anchoredPosition = new Vector2(-16f, 0f);
            drt.sizeDelta = new Vector2(88f, 34f);
            var deleteBtn = deleteObj.GetComponent<Button>();
            var deleteColors = deleteBtn.colors;
            deleteColors.highlightedColor = new Color(0.55f, 0.18f, 0.18f, 1f);
            deleteColors.pressedColor = new Color(0.70f, 0.22f, 0.22f, 1f);
            deleteColors.fadeDuration = 0.08f;
            deleteBtn.colors = deleteColors;
            var deleteLabel = CreateText("Label", DeleteLabelText, 14, dangerColor, FontStyles.Bold);
            deleteLabel.GetComponent<TextMeshProUGUI>().raycastTarget = false;
            var dlrt = deleteLabel.GetComponent<RectTransform>();
            dlrt.anchorMin = Vector2.zero; dlrt.anchorMax = Vector2.one;
            dlrt.offsetMin = Vector2.zero; dlrt.offsetMax = Vector2.zero;
            deleteLabel.transform.SetParent(deleteObj.transform, false);
            deleteBtn.onClick.AddListener(() =>
                OnDeleteClicked(fileName, deleteLabel.GetComponent<TextMeshProUGUI>()));
            _deleteLabels[fileName] = deleteLabel.GetComponent<TextMeshProUGUI>();
            deleteObj.transform.SetParent(itemObj.transform, false);

 // 底部细线
            var lineObj = new GameObject("Line", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            lineObj.GetComponent<Image>().color = new Color(0.25f, 0.25f, 0.30f, 0.5f);
            var lrt = lineObj.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0f, 0f); lrt.anchorMax = new Vector2(1f, 0f);
            lrt.pivot = new Vector2(0.5f, 0f); lrt.anchoredPosition = Vector2.zero;
            lrt.sizeDelta = new Vector2(0, 1);
            lineObj.transform.SetParent(itemObj.transform, false);

            return itemObj;
        }

        private GameObject CreateText(string name, string text, int fontSize, Color color, FontStyles style)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var tmp = obj.GetComponent<TextMeshProUGUI>();
            // 运行时动态创建的文本不会走 UIManager 启动时的一次性字体应用，必须显式赋字体，
            // 否则 TMP 默认字体缺失时存档列表/提示文字不可见。
            TMP_FontAsset font = TMPFontUtility.GetChineseFont();
            if (font != null) tmp.font = font;
            tmp.text = text; tmp.fontSize = fontSize; tmp.color = color;
            tmp.fontStyle = style; tmp.alignment = TextAlignmentOptions.Center; tmp.raycastTarget = false;
            return obj;
        }

        private GameObject CreateButton(string label, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 size, Action onClick)
        {
            var btnObj = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnObj.GetComponent<Image>().color = new Color(0.15f, 0.16f, 0.20f, 0.95f);
            var brt = btnObj.GetComponent<RectTransform>();
            brt.anchorMin = anchorMin; brt.anchorMax = anchorMax;
            brt.pivot = new Vector2(0.5f, 0.5f); brt.anchoredPosition = anchoredPos;
            brt.sizeDelta = size;
            btnObj.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());

            var textObj = CreateText("Label", label, 18, new Color(0.85f, 0.85f, 0.88f, 1f), FontStyles.Normal);
            var trt = textObj.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            textObj.transform.SetParent(btnObj.transform, false);

            return btnObj;
        }

        /// <summary>
        /// 删除按钮点击：第一次点击进入确认态（该按钮文案变为“确认删除”），
        /// 同一条目再点一次才真正删除；删除失败只 LogWarning，并刷新列表与磁盘状态对齐。
        /// </summary>
        private void OnDeleteClicked(string saveName, TextMeshProUGUI label)
        {
            if (string.IsNullOrEmpty(saveName)) return;

            if (_pendingDeleteName != saveName)
            {
                ResetPendingDelete();
                _pendingDeleteName = saveName;
                if (label != null) label.text = ConfirmDeleteLabelText;
                return;
            }

            _pendingDeleteName = null;
            bool deleted = AppServices.SaveSlots != null && AppServices.SaveSlots.DeleteSave(saveName);
            if (!deleted)
                Debug.LogWarning($"[SaveLoadPanel] 删除存档失败（可能已不存在）: {saveName}");

            // 无论成功与否都刷新：成功移除条目，失败则按磁盘真实状态重建列表。
            RefreshList();
        }

        /// <summary>复位删除二次确认态（不影响列表内容）。</summary>
        private void ResetPendingDelete()
        {
            _pendingDeleteName = null;
            foreach (var pair in _deleteLabels)
            {
                if (pair.Value != null) pair.Value.text = DeleteLabelText;
            }
        }

        public void Show()
        {
            ResetPendingDelete();
            _pendingOverwriteName = null;
            if (_root != null) _root.SetActive(true);
        }

        public void Hide()
        {
            ResetPendingDelete();
            _pendingOverwriteName = null;
            if (_root != null) _root.SetActive(false);
        }
        public bool IsVisible => _root != null && _root.activeSelf;
    }
}
