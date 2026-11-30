using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using MyriadCreation.App.Settings;
using MyriadCreation.Core.Data;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.Units;
using MyriadCreation.Simulation.WorldState;
using MyriadCreation.UI.Common;
using MyriadCreation.UI.Panels;
using MyriadCreation.World.Generation;
using MyriadCreation.World.Settlement;

namespace MyriadCreation.Tests
{
    /// <summary>
    /// 聚落详情面板 PlayMode 冒烟（UI 2 / task-56）：直接构造含聚落的小世界 →
    /// Build 默认隐藏 → Show(anchorId) 面板激活且标题含聚落名、正文含人口/财富/市场库存等字段 →
    /// Hide 后不可见 → 不存在的 anchorId 不抛异常并显示"无数据"。
    /// 同时验证自建 Canvas 挂了 UiScaleBinder（动态 Canvas 应用已保存 UI 缩放）。
    /// </summary>
    public class SettlementDetailPanelPlayModeTests
    {
        private GameObject _worldGo;
        private GameWorld _world;
        private GameObject _panelGo;
        private SettlementDetailPanel _panel;

        [TearDown]
        public void TearDown()
        {
            SettingsModel.DeleteSaved();
            if (_panelGo != null)
            {
                Object.DestroyImmediate(_panelGo);
            }
            if (_worldGo != null)
            {
                Object.DestroyImmediate(_worldGo);
            }
            MapUnitRegistry.Clear();
            CharacterKnowledgeRegistry.Clear();
            RelationRegistry.Clear();
            ContractRegistry.Clear();
            System.GC.Collect();
        }

        [UnityTest]
        public IEnumerator SettlementDetailPanel_ShowHide_AndInvalidAnchorIsSafe()
        {
            // 构造最小世界（Minimal：1 政权 + 5 聚落），不加载 Main 场景，避免 PlayMode 场景时序 flaky。
            _worldGo = new GameObject("SettlementDetailTestWorld");
            _world = _worldGo.AddComponent<GameWorld>();
            _world.mapWidth = 64;
            _world.mapHeight = 32;
            _world.randomSeed = 12345;
            _world.SetupOptions = WorldSetupOptions.Create(InitialContentMode.Minimal);
            _world.InitializeWorld();
            _world.GenerateTerrain(12345);
            yield return null;

            Assert.IsNotNull(_world.settlements, "世界应有聚落字典");
            Assert.Greater(_world.settlements.Count, 0, "前置：小世界应生成聚落（否则详情面板无从验证）");

            SettlementData target = null;
            int anchorId = -1;
            foreach (var pair in _world.settlements)
            {
                if (pair.Value != null && !string.IsNullOrEmpty(pair.Value.siteName))
                {
                    target = pair.Value;
                    anchorId = pair.Key;
                    break;
                }
            }
            Assert.IsNotNull(target, "前置：应至少有一个带名称的聚落");
            Assert.GreaterOrEqual(anchorId, 0, "锚点 id 应有效");

            _panelGo = new GameObject("SettlementDetailPanelTest");
            _panel = _panelGo.AddComponent<SettlementDetailPanel>();
            _panel.BindWorld(new WorldReadModel(_world));
            _panel.Build(null);

            Assert.IsFalse(_panel.IsOpen, "Build 后面板默认应隐藏");
            Assert.IsNotNull(_panelGo.GetComponentInChildren<UiScaleBinder>(true),
                "面板自建 Canvas 应挂 UiScaleBinder（动态 Canvas 应用已保存 UI 缩放）");

            _panel.Show(anchorId);
            yield return null;

            Assert.IsTrue(_panel.IsOpen, "Show(有效 anchorId) 后面板应打开");
            Assert.AreEqual(anchorId, _panel.CurrentAnchorId);
            StringAssert.Contains(target.siteName, _panel.TitleText, "标题应显示聚落名称");
            StringAssert.Contains("所属政权", _panel.BodyText, "正文应显示所属政权");
            StringAssert.Contains("守军", _panel.BodyText, "正文应显示守军");
            StringAssert.Contains("首都", _panel.BodyText, "正文应显示首都是否");
            StringAssert.Contains("形态：", _panel.BodyText, "正文应显示可读聚落形态");
            Assert.IsTrue(_panel.BodyText.Contains("城市") || _panel.BodyText.Contains("村镇"),
                "聚落形态不得显示为枚举整数");

            _panel.Hide();
            yield return null;
            Assert.IsFalse(_panel.IsOpen, "Hide 后面板应不可见");

            // 不存在的 anchorId：不抛异常，打开并显示"无数据"
            Assert.DoesNotThrow(() => _panel.Show(-999), "不存在的 anchorId 不应抛异常");
            yield return null;
            Assert.IsTrue(_panel.IsOpen, "无效 anchorId 也应打开面板显示无数据");
            StringAssert.Contains("未找到", _panel.BodyText, "无效 anchorId 应显示无数据提示");

            _panel.Hide();
            yield return null;
            Assert.IsFalse(_panel.IsOpen, "再次 Hide 后面板应不可见");
        }

        [UnityTest]
        public IEnumerator SettlementDetailPanel_DistrictStructurePeopleClickChain_AndDisplayLimit()
        {
            SettingsModel.DeleteSaved();
            _worldGo = new GameObject("SettlementInteriorTestWorld");
            _world = _worldGo.AddComponent<GameWorld>();
            _world.mapWidth = 64;
            _world.mapHeight = 32;
            _world.randomSeed = 12345;
            _world.SetupOptions = WorldSetupOptions.Create(InitialContentMode.Minimal);
            _world.InitializeWorld();
            _world.GenerateTerrain(12345);
            yield return null;

            SettlementData target = null;
            int anchorId = -1;
            foreach (var pair in _world.settlements)
            {
                if (pair.Value != null)
                {
                    target = pair.Value;
                    anchorId = pair.Key;
                    break;
                }
            }
            Assert.IsNotNull(target, "前置：小世界应生成聚落");

            SettlementBlock district = target.AddBlock(SettlementBlockKind.District);
            district.districtType = CityDistrictType.Commercial;
            target.districts.Add(new CityDistrict
            {
                districtType = CityDistrictType.Commercial,
                districtName = "测试区"
            });
            SettlementBlock market = district.AddChild(SettlementBlockKind.Market);
            market.displayName = "测试市场";
            market.containmentKind = ContainmentKind.Duty;
            market.containmentCapacity = 40;

            CharacterManager manager = _world.Characters;
            Assert.IsNotNull(manager, "测试前置：人物管理器应已初始化");
            var charsField = typeof(CharacterManager).GetField("_characters",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(charsField, "测试前置：人物字典字段应存在");
            var chars = (System.Collections.Generic.Dictionary<int, CharacterData>)charsField.GetValue(manager);
            Assert.IsNotNull(chars, "测试前置：人物字典应已初始化");
            for (int i = 0; i < 30; i++)
            {
                int id = 5000 + i;
                chars[id] = new CharacterData
                {
                    characterId = id,
                    firstName = "居民",
                    lastName = i.ToString("00"),
                    age = 20 + i,
                    isMale = i % 2 == 0,
                    deathDay = -1,
                    currentSettlementAnchorId = anchorId,
                    currentBlockId = market.blockId
                };
            }

            _panelGo = new GameObject("SettlementInteriorPanelTest");
            _panel = _panelGo.AddComponent<SettlementDetailPanel>();
            _panel.BindWorld(new WorldReadModel(_world));
            _panel.Build(null);
            _panel.Show(anchorId);
            yield return null;

            Button districtButton = FindButton("District_" + district.blockId);
            Assert.IsNotNull(districtButton, "聚落概要应列出真实区划按钮");
            districtButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(district.blockId, _panel.CurrentDistrictId);

            Button structureButton = FindButton("Structure_" + market.blockId);
            Assert.IsNotNull(structureButton, "区划页应列出真实市场按钮");
            structureButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(market.blockId, _panel.CurrentStructureId);
            StringAssert.Contains("建筑内共 30 人", _panel.BodyText);
            StringAssert.Contains("当前显示 25 人", _panel.BodyText);
            Assert.AreEqual(25, _panel.VisibleListItemCount, "默认只构造 25 个人物行");
            Assert.IsNotNull(FindNamedObject("Character_5000"));
            Assert.IsNotNull(FindNamedObject("Character_5024"));
            Assert.IsNull(FindNamedObject("Character_5025"), "第 26 行不得进入 DTO/UI");

            PlayerPrefs.SetInt(SettingsModel.KeySettlementStructureDisplayLimit, 10);
            PlayerPrefs.Save();
            _panel.RefreshAfterSettingsChanged();
            yield return null;
            StringAssert.Contains("建筑内共 30 人", _panel.BodyText, "改显示上限不得改变真实总人数");
            StringAssert.Contains("当前显示 10 人", _panel.BodyText);
            Assert.AreEqual(10, _panel.VisibleListItemCount);
            Assert.IsNotNull(FindNamedObject("Character_5009"));
            Assert.IsNull(FindNamedObject("Character_5010"));

            _panel.Back();
            yield return null;
            Assert.AreEqual(district.blockId, _panel.CurrentDistrictId);
            Assert.AreEqual("", _panel.CurrentStructureId);
            Assert.IsNotNull(FindButton("Structure_" + market.blockId), "建筑页应能返回区划页");

            _panel.ShowStructure("missing-structure");
            yield return null;
            Assert.AreEqual("", _panel.CurrentStructureId);
            Assert.AreEqual(district.blockId, _panel.CurrentDistrictId);
            StringAssert.Contains("未找到设施或建筑", _panel.BodyText);
            Assert.IsNotNull(FindButton("Structure_" + market.blockId),
                "无效建筑页仍应重建区划列表，避免返回层级错乱");

            _panel.Back();
            yield return null;
            Assert.AreEqual("", _panel.CurrentDistrictId);
            Assert.IsNotNull(FindButton("District_" + district.blockId), "区划页应能返回聚落概要");
            SettingsModel.DeleteSaved();
        }

        private Button FindButton(string objectName)
        {
            Button[] buttons = _panelGo.GetComponentsInChildren<Button>(true);
            foreach (Button button in buttons)
            {
                if (button.gameObject.name == objectName) return button;
            }
            return null;
        }

        private Transform FindNamedObject(string objectName)
        {
            Transform[] transforms = _panelGo.GetComponentsInChildren<Transform>(true);
            foreach (Transform item in transforms)
            {
                if (item.gameObject.name == objectName) return item;
            }
            return null;
        }
    }
}
