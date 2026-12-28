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

        public static bool IsLoaded { get; private set; }
        public static int Count => _events.Count;
        public static IReadOnlyDictionary<string, EventDefinition> All => _events;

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
            IsLoaded = true;
            Debug.Log($"[EventCatalog] 加载 {_events.Count} 条事件定义");
        }

        public static void Reset()
        {
            _events.Clear();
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
        }

        private static void LoadFile(string path)
        {
            if (!File.Exists(path)) return;
            try
            {
                EventDefinitionCollection collection = JsonUtility.FromJson<EventDefinitionCollection>(File.ReadAllText(path));
                if (collection?.events == null) return;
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