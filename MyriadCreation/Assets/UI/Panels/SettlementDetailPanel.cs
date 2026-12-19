using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MyriadCreation.Core.Contracts;
using MyriadCreation.Core.Data;
using MyriadCreation.UI.Common;
using MyriadCreation.UI.Presentation;
using MyriadCreation.App.Settings;
using MyriadCreation.App.Contracts;
using MyriadCreation.Core.Enums;

namespace MyriadCreation.UI.Panels
{
public partial class SettlementDetailPanel : MonoBehaviour, ISettlementDetailUi, IUserInterfacePanel
{
        private const float PanelWidth = 640f;
        private const float PanelHeight = 700f;
        private GameObject _canvasObj;
        private GameObject _root;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _subtitleText;
        private TextMeshProUGUI _bodyText;
        private RectTransform _listContent;
        private Button _cityViewButton;
        private Button _backButton;
        private bool _built;
        private int _currentAnchorId = -1;
        private string _currentDistrictId = "";
        private string _currentStructureId = "";
        private NavigationLevel _navigationLevel;

        private enum NavigationLevel
        {
            Settlement,
            District,
            Structure
        }

        // 4d：契约入口（不再保留 GameWorld fallback）
        private ISettlementQuery _settlementQuery;

        public void SetSettlementQuery(ISettlementQuery query)
        {
            _settlementQuery = query;
        }

        /// <summary>ISettlementDetailUi 新签名：绑定聚合只读视图。</summary>
        public void BindWorld(IWorldReadModel view)
        {
            _settlementQuery = view;
            if (IsOpen) Show(_currentAnchorId);
        }

        public ISettlementQuery SettlementQuery => _settlementQuery;

        /// <summary>面板是否打开（根遮罩激活）。</summary>
        public bool IsOpen => _root != null && _root.activeSelf;

        public string PanelId => "settlement-detail";

        /// <summary>注册表入口：重开最近一次选中的聚落；尚无选择时保持关闭。</summary>
        void IUserInterfacePanel.Show()
        {
            if (_currentAnchorId >= 0) Show(_currentAnchorId);
        }

        /// <summary>当前显示的聚落锚点 id（无效 id 时也会记录，用于排错；-1 表示尚未 Show）。</summary>
        public int CurrentAnchorId => _currentAnchorId;

        public string CurrentDistrictId => _currentDistrictId;

        public string CurrentStructureId => _currentStructureId;

        public int VisibleListItemCount => _listContent != null ? _listContent.childCount : 0;

        /// <summary>当前标题文本（测试/调试用）。</summary>
        public string TitleText => _titleText != null ? _titleText.text : string.Empty;

        /// <summary>当前正文文本（测试/调试用）。</summary>
        public string BodyText => _bodyText != null ? _bodyText.text : string.Empty;

        /// <summary>一次性构建 Canvas/根面板（默认隐藏）。parent 为空时挂在本组件所在对象下。</summary>
        public void Build(Transform parent)
        {
            if (_built)
            {
                return;
            }
            Transform host = parent != null ? parent : transform;

            // 自带 Canvas：不依赖宿主已有 Canvas，便于图标层/GameManager 任意入口创建。
            _canvasObj = new GameObject("SettlementDetailCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvasObj.transform.SetParent(host, false);
            var canvas = _canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // 层级约定：游戏 HUD 0-399；政府/法律面板 500；聚落详情 600（模态栈上应覆盖政府面板）；
            // 主菜单/设置等独立全屏 Canvas 1000+。新增模态面板请按此栈分配 sortingOrder。
            canvas.sortingOrder = 600;
            var scaler = _canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(SettingsService.BaseReferenceWidth, SettingsService.BaseReferenceHeight);
            scaler.matchWidthOrHeight = 0.5f;
            // 动态 Canvas 在 Bootstrap 应用设置之后才创建：由绑定器补应用已保存的 UI 缩放。
            UiScaleBinder.Attach(_canvasObj);

            // 半透明遮罩（根）
            var overlayObj = new GameObject("SettlementDetailOverlay",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlayObj.transform.SetParent(_canvasObj.transform, false);
            var ort = overlayObj.GetComponent<RectTransform>();
            ort.anchorMin = Vector2.zero;
            ort.anchorMax = Vector2.one;
            ort.offsetMin = Vector2.zero;
            ort.offsetMax = Vector2.zero;
            overlayObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);
            _root = overlayObj;

            // 主面板
            var panelObj = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelObj.transform.SetParent(overlayObj.transform, false);
            var prt = panelObj.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0.5f);
            prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = Vector2.zero;
            prt.sizeDelta = new Vector2(PanelWidth, PanelHeight);
            panelObj.GetComponent<Image>().color = new Color(0.09f, 0.10f, 0.13f, 0.98f);
            Transform panel = panelObj.transform;

            // 标题（聚落名）
            _titleText = CreateText(panel, "Title", "聚落详情", 30,
                new Color(0.88f, 0.75f, 0.45f, 1f), FontStyles.Bold, TextAlignmentOptions.Center);
            var titleRt = _titleText.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0, -24);
            titleRt.sizeDelta = new Vector2(-48, 42);

            // 副标题（类型/标签）
            _subtitleText = CreateText(panel, "Subtitle", "", 18,
                new Color(0.70f, 0.74f, 0.80f, 1f), FontStyles.Normal, TextAlignmentOptions.Center);
            var subtitleRt = _subtitleText.GetComponent<RectTransform>();
            subtitleRt.anchorMin = new Vector2(0f, 1f);
            subtitleRt.anchorMax = new Vector2(1f, 1f);
            subtitleRt.pivot = new Vector2(0.5f, 1f);
            subtitleRt.anchoredPosition = new Vector2(0, -72);
            subtitleRt.sizeDelta = new Vector2(-48, 28);

            // 分隔线
            var lineObj = new GameObject("TitleLine", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            lineObj.transform.SetParent(panel, false);
            var lrt = lineObj.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.5f, 1f);
            lrt.anchorMax = new Vector2(0.5f, 1f);
            lrt.pivot = new Vector2(0.5f, 1f);
            lrt.anchoredPosition = new Vector2(0, -108);
            lrt.sizeDelta = new Vector2(PanelWidth - 64, 1);
            lineObj.GetComponent<Image>().color = new Color(0.30f, 0.31f, 0.36f, 1f);
            lineObj.GetComponent<Image>().raycastTarget = false;

            // 概要/当前层级说明；下方滚动列表承载区划→结构→人物的下钻。
            _bodyText = CreateText(panel, "Body", "", 17, Color.white, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            var bodyRt = _bodyText.GetComponent<RectTransform>();
            bodyRt.anchorMin = new Vector2(0f, 1f);
            bodyRt.anchorMax = new Vector2(1f, 1f);
            bodyRt.pivot = new Vector2(0.5f, 1f);
            bodyRt.anchoredPosition = new Vector2(0f, -122f);
            bodyRt.sizeDelta = new Vector2(-72f, 88f);
            BuildNavigationList(panel);

            // 城市俯视图入口（P4.2）：独立面板，由 UIManager 注册与开关。
            _cityViewButton = CreateButton(panel, "城市视图", new Vector2(-200f, 20f), new Vector2(180, 44), OpenCityView);
            _backButton = CreateButton(panel, "返回", new Vector2(-200f, 20f), new Vector2(180, 44), Back);

            // 关闭按钮
            Button closeButton = CreateButton(panel, "关闭", new Vector2(0f, 20f), new Vector2(170, 44), Hide);
            closeButton.transform.SetParent(panel, false);

            // ESC 提示
            TextMeshProUGUI escHint = CreateText(panel, "EscHint", "ESC 返回 / 关闭", 13,
                new Color(0.55f, 0.57f, 0.62f, 1f), FontStyles.Normal, TextAlignmentOptions.MidlineRight);
            var hintRt = escHint.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(1f, 0f);
            hintRt.anchorMax = new Vector2(1f, 0f);
            hintRt.pivot = new Vector2(1f, 0f);
            hintRt.anchoredPosition = new Vector2(-24f, 28f);
            hintRt.sizeDelta = new Vector2(140f, 22f);

            _root.SetActive(false);
            // 若 UIManager 已注入聚合视图，新面板自取只读契约入口。
            if (_settlementQuery == null)
            {
                var ui = FindAnyObjectByType<MyriadCreation.UI.Common.UIManager>(FindObjectsInactive.Include);
                if (ui != null) _settlementQuery = ui.WorldReadModel;
            }
            _built = true;
            UpdateNavigationButtons();
        }

        /// <summary>打开并显示指定锚点聚落的详情；聚落不存在时显示"无数据"（不抛异常）。</summary>
        public void Show(int settlementAnchorId)
        {
            if (!_built)
            {
                Build(null);
            }
            _currentAnchorId = settlementAnchorId;
            _currentDistrictId = "";
            _currentStructureId = "";
            _navigationLevel = NavigationLevel.Settlement;
            if (_settlementQuery != null)
            {
                RefreshContentFromQuery(settlementAnchorId);
            }
            else
            {
                ClearList();
                SetTexts("聚落详情", "无数据", "聚落查询未注入");
            }
            UpdateNavigationButtons();
            if (_root != null)
            {
                _root.SetActive(true);
            }
        }

        /// <summary>聚落概要层：只读 DTO 渲染，并在同一面板列出城市区划。</summary>
        private void RefreshContentFromQuery(int anchorId)
        {
            if (_titleText == null || _subtitleText == null || _bodyText == null)
            {
                return;
            }
            _navigationLevel = NavigationLevel.Settlement;
            _currentDistrictId = "";
            _currentStructureId = "";
            ClearList();
            SettlementSnapshotDto settlement = _settlementQuery.GetSettlement(anchorId);
            if (settlement == null)
            {
                SetTexts("聚落详情", "无数据", $"未找到聚落（anchorId = {anchorId}）");
                UpdateNavigationButtons();
                return;
            }
            string name = SettlementName(settlement);
            string subtitle = $"等级 {settlement.constructionTier} · 人口 {settlement.population:N0} · 财富 {settlement.wealth:F0}";
            var sb = new StringBuilder();
            sb.Append("所属政权：").Append(settlement.realmId >= 0 ? settlement.realmId.ToString() : "无").Append('\n');
            sb.Append("守军：").Append(settlement.garrison.ToString()).Append("（素质 ").Append(settlement.garrisonQuality.ToString("F2")).Append("）\n");
            sb.Append("首都：").Append(settlement.isCapital ? "是" : "否").Append(" | 港口：").Append(settlement.isPort ? "是" : "否").Append('\n');
            sb.Append("形态：").Append(SettlementFormLabel(settlement.settlementForm))
                .Append(" | 等级：").Append(SettlementLevelLabel(settlement.settlementLevel));
            SetTexts(name, subtitle, sb.ToString());

            IReadOnlyList<SettlementDistrictRowDto> districts = _settlementQuery.GetSettlementDistricts(anchorId);
            if (districts == null || districts.Count == 0)
            {
                AddListMessage("暂无区划或设施记录");
            }
            else
            {
                for (int i = 0; i < districts.Count; i++)
                {
                    SettlementDistrictRowDto district = districts[i];
                    if (district == null || string.IsNullOrEmpty(district.districtId))
                    {
                        continue;
                    }
                    string id = district.districtId;
                    AddListButton("District_" + id, district.districtName + " · 查看设施与建筑", () => ShowDistrict(id));
                }
            }
            UpdateNavigationButtons();
        }

        /// <summary>区划层：列出真实 SettlementBlock 与 FacilityData，不创建或分配人物。</summary>
        public void ShowDistrict(string districtId)
        {
            if (!_built) Build(null);
            if (_settlementQuery == null || string.IsNullOrEmpty(districtId))
            {
                return;
            }
            SettlementDistrictRowDto selected = null;
            IReadOnlyList<SettlementDistrictRowDto> districts = _settlementQuery.GetSettlementDistricts(_currentAnchorId);
            if (districts != null)
            {
                foreach (SettlementDistrictRowDto district in districts)
                {
                    if (district != null && district.districtId == districtId)
                    {
                        selected = district;
                        break;
                    }
                }
            }
            SettlementSnapshotDto settlement = _settlementQuery.GetSettlement(_currentAnchorId);
            if (selected == null || settlement == null)
            {
                _navigationLevel = NavigationLevel.Settlement;
                _currentDistrictId = "";
                _currentStructureId = "";
                ClearList();
                SetTexts("区划详情", "无数据", $"未找到区划（districtId = {districtId}）");
                UpdateNavigationButtons();
                return;
            }

            _navigationLevel = NavigationLevel.District;
            _currentDistrictId = districtId;
            _currentStructureId = "";
            ClearList();
            SetTexts(selected.districtName, SettlementName(settlement) + " / 区划", "设施与建筑");
            IReadOnlyList<SettlementStructureRowDto> structures =
                _settlementQuery.GetSettlementStructures(_currentAnchorId, districtId);
            if (structures == null || structures.Count == 0)
            {
                AddListMessage("该区划暂无设施或建筑记录");
            }
            else
            {
                foreach (SettlementStructureRowDto structure in structures)
                {
                    if (structure == null || string.IsNullOrEmpty(structure.structureId))
                    {
                        continue;
                    }
                    string id = structure.structureId;
                    string label = structure.displayName + " · " + structure.kindLabel;
                    if (!string.IsNullOrEmpty(structure.organizationName))
                    {
                        label += " · " + structure.organizationName
                            + (structure.organizationIsActive ? "（活跃）" : "（非活跃）");
                    }
                    if (structure.supportsOccupants)
                    {
                        label += " · " + structure.occupantCount + " 人";
                        if (structure.containmentCapacity > 0)
                        {
                            label += " / 容量 " + structure.containmentCapacity;
                        }
                    }
                    if (!structure.enabled)
                    {
                        label += " · 停用";
                    }
                    AddListButton("Structure_" + id, label, () => ShowStructure(id));
                }
            }
            UpdateNavigationButtons();
            if (_root != null) _root.SetActive(true);
        }

        /// <summary>结构层：总人数来自真实位置对账，角色行数只受 UI 设置限制。</summary>
        public void ShowStructure(string structureId)
        {
            if (!_built) Build(null);
            if (_settlementQuery == null || string.IsNullOrEmpty(structureId)
                || string.IsNullOrEmpty(_currentDistrictId))
            {
                return;
            }
            int limit = SettingsModel.LoadSettlementStructureDisplayLimit();
            SettlementStructureOccupantsDto occupants = _settlementQuery.GetSettlementStructureOccupants(
                _currentAnchorId, structureId, limit);
            SettlementSnapshotDto settlement = _settlementQuery.GetSettlement(_currentAnchorId);
            if (occupants == null || settlement == null)
            {
                _currentStructureId = "";
                if (settlement != null && !string.IsNullOrEmpty(_currentDistrictId))
                {
                    // 重建当前区划列表，使无效建筑页的“返回”仍只返回聚落概要一级。
                    ShowDistrict(_currentDistrictId);
                }
                else
                {
                    RefreshContentFromQuery(_currentAnchorId);
                }
                SetTexts("建筑详情", "无数据", $"未找到设施或建筑（structureId = {structureId}）");
                return;
            }

            _navigationLevel = NavigationLevel.Structure;
            _currentStructureId = structureId;
            ClearList();
            string structureDetails = occupants.supportsOccupants
                ? $"建筑内共 {occupants.totalCount} 人\n当前显示 {occupants.characters.Count} 人 · 显示上限 {limit} 人"
                : "该设施没有块级人物容纳关系，不显示虚构人物。";
            if (!string.IsNullOrEmpty(occupants.organizationName))
            {
                structureDetails = $"组织：{occupants.organizationName} · "
                    + (occupants.organizationIsActive ? "活跃" : "非活跃") + "\n" + structureDetails;
            }
            SetTexts(occupants.displayName, SettlementName(settlement) + " / 建筑内人物", structureDetails);
            if (occupants.supportsOccupants && occupants.characters.Count == 0)
            {
                AddListMessage("当前没有人物位于此处");
            }
            foreach (CharacterRowDto character in occupants.characters)
            {
                if (character == null)
                {
                    continue;
                }
                string name = string.IsNullOrEmpty(character.name) ? "人物 #" + character.characterId : character.name;
                AddListMessage("Character_" + character.characterId,
                    name + " · " + character.age + " 岁 · " + (character.isMale ? "男" : "女"));
            }
            UpdateNavigationButtons();
            if (_root != null) _root.SetActive(true);
        }

        public void Back()
        {
            if (_navigationLevel == NavigationLevel.Structure && !string.IsNullOrEmpty(_currentDistrictId))
            {
                ShowDistrict(_currentDistrictId);
            }
            else if (_navigationLevel == NavigationLevel.District)
            {
                RefreshContentFromQuery(_currentAnchorId);
            }
        }

        public void RefreshAfterSettingsChanged()
        {
            if (IsOpen && _navigationLevel == NavigationLevel.Structure && !string.IsNullOrEmpty(_currentStructureId))
            {
                ShowStructure(_currentStructureId);
            }
        }

        private void UpdateNavigationButtons()
        {
            bool settlementLevel = _navigationLevel == NavigationLevel.Settlement;
            if (_cityViewButton != null) _cityViewButton.gameObject.SetActive(settlementLevel);
            if (_backButton != null) _backButton.gameObject.SetActive(!settlementLevel);
        }

        public void Hide()
        {
            if (_root != null && _root.activeSelf)
            {
                UiSfx.PlayClose();
                _root.SetActive(false);
            }
        }

        private void Update()
        {
            // 下钻时 ESC 返回上一层；聚落概要层才关闭面板。
            if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                if (_navigationLevel == NavigationLevel.Settlement) Hide();
                else Back();
            }
        }

        private void SetTexts(string title, string subtitle, string body)
        {
            if (_titleText != null)
            {
                _titleText.text = title;
            }
            if (_subtitleText != null)
            {
                _subtitleText.text = subtitle;
            }
            if (_bodyText != null)
            {
                _bodyText.text = body;
            }
        }

        private static string YesNo(bool value)
        {
            return value ? "是" : "否";
        }

        private string SettlementName(SettlementSnapshotDto settlement)
        {
            return !string.IsNullOrEmpty(settlement.settlementName)
                ? settlement.settlementName
                : $"聚落 #{_currentAnchorId}";
        }

        private static string SettlementFormLabel(int value)
        {
            switch ((SettlementForm)value)
            {
                case SettlementForm.Village: return "村镇";
                case SettlementForm.City: return "城市";
                default: return "未知";
            }
        }

        private static string SettlementLevelLabel(int value)
        {
            switch ((SettlementLevel)value)
            {
                case SettlementLevel.LevelI: return "Ⅰ级";
                case SettlementLevel.LevelII: return "Ⅱ级";
                case SettlementLevel.LevelIII: return "Ⅲ级";
                case SettlementLevel.LevelIV: return "Ⅳ级";
                case SettlementLevel.LevelV: return "Ⅴ级";
                default: return "未知";
            }
        }

        private void BuildNavigationList(Transform panel)
        {
            var listObj = new GameObject("NavigationList",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            listObj.transform.SetParent(panel, false);
            var listRt = listObj.GetComponent<RectTransform>();
            listRt.anchorMin = new Vector2(0f, 0f);
            listRt.anchorMax = new Vector2(1f, 1f);
            listRt.offsetMin = new Vector2(36f, 92f);
            listRt.offsetMax = new Vector2(-36f, -220f);
            listObj.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.07f, 0.32f);

            var contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentObj.transform.SetParent(listObj.transform, false);
            _listContent = contentObj.GetComponent<RectTransform>();
            _listContent.anchorMin = new Vector2(0f, 1f);
            _listContent.anchorMax = new Vector2(1f, 1f);
            _listContent.pivot = new Vector2(0.5f, 1f);
            _listContent.anchoredPosition = Vector2.zero;
            _listContent.sizeDelta = Vector2.zero;
            var layout = contentObj.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 6, 6);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            contentObj.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = listObj.GetComponent<ScrollRect>();
            scroll.viewport = listRt;
            scroll.content = _listContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
        }

        private void ClearList()
        {
            if (_listContent == null)
            {
                return;
            }
            for (int i = _listContent.childCount - 1; i >= 0; i--)
            {
                GameObject child = _listContent.GetChild(i).gameObject;
                child.transform.SetParent(null, false);
                Destroy(child);
            }
        }

        private void AddListButton(string objectName, string label, System.Action onClick)
        {
            var obj = new GameObject(objectName,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            obj.transform.SetParent(_listContent, false);
            obj.GetComponent<Image>().color = new Color(0.18f, 0.19f, 0.23f, 1f);
            obj.GetComponent<LayoutElement>().preferredHeight = 42f;
            Button button = obj.GetComponent<Button>();
            button.onClick.AddListener(() => onClick?.Invoke());
            obj.AddComponent<UIButtonHover>();
            TextMeshProUGUI text = CreateText(obj.transform, "Label", label, 16,
                new Color(0.88f, 0.82f, 0.66f, 1f), FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            var rt = text.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(14f, 0f);
            rt.offsetMax = new Vector2(-14f, 0f);
        }

        private void AddListMessage(string text)
        {
            AddListMessage("Message", text);
        }

        private void AddListMessage(string objectName, string text)
        {
            var obj = new GameObject(objectName, typeof(RectTransform), typeof(LayoutElement));
            obj.transform.SetParent(_listContent, false);
            obj.GetComponent<LayoutElement>().preferredHeight = 36f;
            TextMeshProUGUI label = CreateText(obj.transform, "Label", text, 16,
                Color.white, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            var rt = label.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(12f, 0f);
            rt.offsetMax = new Vector2(-12f, 0f);
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string text, int fontSize, Color color,
            FontStyles style, TextAlignmentOptions align)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var tmp = obj.GetComponent<TextMeshProUGUI>();
            // 运行时动态文本必须显式赋中文字体（TMP 默认字体资产缺失时否则不可见）。
            TMP_FontAsset font = TMPFontUtility.GetChineseFont();
            if (font != null)
            {
                tmp.font = font;
            }
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            obj.transform.SetParent(parent, false);
            return tmp;
        }

        private void OpenCityView()
        {
            var ui = FindAnyObjectByType<MyriadCreation.UI.Common.UIManager>(FindObjectsInactive.Include);
            ui?.OpenCityView(_currentAnchorId);
        }

        private static Button CreateButton(Transform parent, string label, Vector2 anchoredPos, Vector2 size, System.Action onClick)
        {
            var btnObj = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            btnObj.GetComponent<Image>().color = new Color(0.30f, 0.25f, 0.12f, 1f);
            var button = btnObj.GetComponent<Button>();
            button.onClick.AddListener(() => onClick?.Invoke());
            TextMeshProUGUI labelText = CreateText(btnObj.transform, "Label", label, 18,
                new Color(0.88f, 0.75f, 0.45f, 1f), FontStyles.Bold, TextAlignmentOptions.Center);
            var labelRt = labelText.GetComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;
            btnObj.transform.SetParent(parent, false);
            return button;
        }
}
}
