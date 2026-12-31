using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Core;
using UnityEngine;

namespace MyriadCreation.Simulation.Events
{
    /// <summary>
    /// 事件定义目录（D217）：加载 StreamingAssets/Base/Events/Events.json，再加载 Mods 同名文件按 eventId 覆盖。
    /// 只解析纯数据定义；定义校验失败只告警并跳过，不让坏内容阻断整个游戏启动。
    /// </summary>
    public static class EventCatalog
    {
        public const string RelativePath = "Events/Events.json";

        private static readonly Dictionary<string, EventDefinition> _events = new Dictionary<string, EventDefinition>(StringComparer.Ordinal);
        private static EventSaliencePolicy _saliencePolicy = new EventSaliencePolicy();

        public static bool IsLoaded { get; private set; }
        public static int Count => _events.Count;
        public static IReadOnlyDictionary<string, EventDefinition> All => _events;
        /// <summary>D245：当前生效的事件显著性策略；Base 的 Events.json 可配置，Mod 同名文件可覆盖，坏配置告警并保留旧值。</summary>
        public static EventSaliencePolicy SaliencePolicy => _saliencePolicy;

        public static void Initialize(string streamingAssetsRoot)
        {
            Reset();
            if (string.IsNullOrEmpty(streamingAssetsRoot) || !Directory.Exists(streamingAssetsRoot))
            {
                IsLoaded = true;
                return;
            }
            LoadFile(ContentPaths.BasePath(streamingAssetsRoot, RelativePath));
            LoadFile(ContentPaths.ModsPath(streamingAssetsRoot, RelativePath));
            ValidateReferences();
            IsLoaded = true;
            Debug.Log($"[EventCatalog] 加载 {_events.Count} 条事件定义");
        }

        public static void Reset()
        {
            _events.Clear();
            _saliencePolicy = new EventSaliencePolicy();
            IsLoaded = false;
        }

        public static bool TryGet(string eventId, out EventDefinition definition)
        {
            return _events.TryGetValue(eventId ?? string.Empty, out definition);
        }

        [Serializable]
        private sealed class EventDefinitionCollection
        {
            public List<EventDefinition> events = new List<EventDefinition>();
            public EventSaliencePolicy saliencePolicy;
        }

        /// <summary>跨定义校验：延迟后续事件引用的 eventId 必须存在；缺失只告警不阻断加载。</summary>
        private static void ValidateReferences()
        {
            foreach (EventDefinition definition in _events.Values)
            {
                if (definition == null || definition.options == null) continue;
                for (int i = 0; i < definition.options.Count; i++)
                {
                    EventOptionDefinition option = definition.options[i];
                    if (option == null || option.effects == null) continue;
                    for (int j = 0; j < option.effects.Count; j++)
                    {
                        EventEffectDefinition effect = option.effects[j];
                        if (effect != null && effect.kind == EventEffectKind.ScheduleEvent
                            && !string.IsNullOrEmpty(effect.detail) && !_events.ContainsKey(effect.detail))
                        {
                            Debug.LogWarning("[EventCatalog] 事件 " + definition.id + " 选项 " + option.optionId
                                + " 引用了不存在的后续事件：" + effect.detail);
                        }
                    }
                }
            }
        }

        private static void LoadFile(string path)
        {
            if (!File.Exists(path)) return;
            try
            {
                EventDefinitionCollection collection = JsonUtility.FromJson<EventDefinitionCollection>(File.ReadAllText(path));
                if (collection == null) return;
                if (collection.saliencePolicy != null)
                {
                    if (collection.saliencePolicy.Validate(out string policyError))
                    {
                        _saliencePolicy = collection.saliencePolicy.Clone();
                    }
                    else
                    {
                        Debug.LogWarning("[EventCatalog] 跳过无效显著性策略 " + path + "：" + policyError);
                    }
                }
                if (collection.events == null) return;
                for (int i = 0; i < collection.events.Count; i++)
                {
                    EventDefinition definition = collection.events[i];
                    if (!definition.Validate(out string error))
                    {
                        Debug.LogWarning("[EventCatalog] 跳过无效事件定义 " + path + "：" + error);
                        continue;
                    }
                    _events[definition.id] = definition;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[EventCatalog] 读取异常 " + path + ": " + ex.Message);
            }
        }
    }
}