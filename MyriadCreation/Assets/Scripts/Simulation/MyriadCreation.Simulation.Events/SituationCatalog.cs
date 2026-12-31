using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Core;
using UnityEngine;

namespace MyriadCreation.Simulation.Events
{
    /// <summary>
    /// 持续事态定义目录（D241）：加载 StreamingAssets/Base/Events/Situations.json，
    /// 再加载 Mods 同名文件按 situation id 覆盖；坏定义告警并跳过，不阻断启动。
    /// </summary>
    public static class SituationCatalog
    {
        public const string RelativePath = "Events/Situations.json";

        private static readonly Dictionary<string, SituationDefinition> _situations =
            new Dictionary<string, SituationDefinition>(StringComparer.Ordinal);

        public static bool IsLoaded { get; private set; }
        public static int Count => _situations.Count;
        public static IReadOnlyDictionary<string, SituationDefinition> All => _situations;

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
            Debug.Log($"[SituationCatalog] 加载 {_situations.Count} 条持续事态定义");
        }

        public static void Reset()
        {
            _situations.Clear();
            IsLoaded = false;
        }

        public static bool TryGet(string situationId, out SituationDefinition definition)
        {
            return _situations.TryGetValue(situationId ?? string.Empty, out definition);
        }

        [Serializable]
        private sealed class SituationDefinitionCollection
        {
            public List<SituationDefinition> situations = new List<SituationDefinition>();
        }

        private static void ValidateReferences()
        {
            foreach (SituationDefinition definition in _situations.Values)
            {
                if (definition == null || definition.stages == null) continue;
                for (int i = 0; i < definition.stages.Count; i++)
                {
                    SituationStageDefinition stage = definition.stages[i];
                    if (stage == null || string.IsNullOrEmpty(stage.eventId)) continue;
                    if (!EventCatalog.TryGet(stage.eventId, out _))
                    {
                        Debug.LogWarning("[SituationCatalog] 事态 " + definition.id + " 阶段 " + i
                            + " 引用了不存在的事件：" + stage.eventId);
                    }
                }
            }
        }

        private static void LoadFile(string path)
        {
            if (!File.Exists(path)) return;
            try
            {
                SituationDefinitionCollection collection =
                    JsonUtility.FromJson<SituationDefinitionCollection>(File.ReadAllText(path));
                if (collection?.situations == null) return;
                for (int i = 0; i < collection.situations.Count; i++)
                {
                    SituationDefinition definition = collection.situations[i];
                    if (!definition.Validate(out string error))
                    {
                        Debug.LogWarning("[SituationCatalog] 跳过无效事态定义 " + path + "：" + error);
                        continue;
                    }
                    _situations[definition.id] = definition;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SituationCatalog] 读取异常 " + path + ": " + ex.Message);
            }
        }
    }
}
