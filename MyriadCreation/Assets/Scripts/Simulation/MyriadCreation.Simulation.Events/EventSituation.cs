using System;
using System.Collections.Generic;

namespace MyriadCreation.Simulation.Events
{
    /// <summary>持续事态阶段阈值：达到该进度时触发一次对应事件（阈值严格位于 min..max 之间，按升序排列）。</summary>
    [Serializable]
    public sealed class SituationStageDefinition
    {
        public int threshold;
        public string eventId = string.Empty;
    }

    /// <summary>
    /// 持续事态定义（D240）：以进度钟（progress clock）表达需要时间与多方拉扯的过程/议题，
    /// 而非瞬时数值弹窗。进度在 min..max 间被每日漂移与事件/选项调整推动；
    /// 到达阈值触发阶段事件一次；到 max 解决，降到 min（若 min &lt; start）失败。
    /// </summary>
    [Serializable]
    public sealed class SituationDefinition
    {
        public string id = string.Empty;
        public float minProgress;
        public float maxProgress = 8f;
        public float startProgress;
        public float dailyDrift;
        public List<SituationStageDefinition> stages = new List<SituationStageDefinition>();

        public bool Validate(out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(id))
            {
                error = "situation id is required";
                return false;
            }
            if (float.IsNaN(minProgress) || float.IsInfinity(minProgress) || float.IsNaN(maxProgress)
                || float.IsInfinity(maxProgress) || float.IsNaN(startProgress) || float.IsInfinity(startProgress)
                || float.IsNaN(dailyDrift) || float.IsInfinity(dailyDrift))
            {
                error = "situation progress values must be finite";
                return false;
            }
            if (maxProgress <= minProgress)
            {
                error = "maxProgress must be greater than minProgress";
                return false;
            }
            if (startProgress < minProgress || startProgress > maxProgress)
            {
                error = "startProgress must lie within minProgress..maxProgress";
                return false;
            }
            if (stages != null)
            {
                int lastThreshold = int.MinValue;
                for (int i = 0; i < stages.Count; i++)
                {
                    SituationStageDefinition stage = stages[i];
                    if (stage == null)
                    {
                        error = "situation stage cannot be null";
                        return false;
                    }
                    if (stage.threshold <= minProgress || stage.threshold >= maxProgress)
                    {
                        error = "situation stage threshold must lie strictly within minProgress..maxProgress";
                        return false;
                    }
                    if (stage.threshold <= lastThreshold)
                    {
                        error = "situation stages must be strictly ascending";
                        return false;
                    }
                    lastThreshold = stage.threshold;
                }
            }
            return true;
        }
    }

    /// <summary>持续事态的运行状态（可序列化存档）。</summary>
    [Serializable]
    public sealed class SituationState
    {
        public string definitionId = string.Empty;
        public int realmId = -1;
        public float progress;
        public int lastTriggeredStage = -1;
        public int startedDay = -1;
        public int lastTickDay = -1;
        public bool isActive;
    }

    public enum SituationTransitionKind
    {
        Stage = 0,
        Resolved = 1,
        Failed = 2
    }

    /// <summary>事态推进产生的转变，由世界层转为延迟事件或编年史记录。</summary>
    public sealed class SituationTransition
    {
        public string definitionId = string.Empty;
        public int realmId = -1;
        public SituationTransitionKind kind;
        public int stageIndex = -1;
        public string eventId = string.Empty;
        public float progress;
        public int day;
    }

    /// <summary>
    /// 持续事态纯规则管理器（D240）：定义注册、按政权启动/调整、按日推进（漂移+阈值穿越/解决/失败）、
    /// 快照恢复。全部确定性，无随机；同一输入序列得到同一结果。
    /// </summary>
    public class EventSituationDirector
    {
        private readonly Dictionary<string, SituationDefinition> _definitions =
            new Dictionary<string, SituationDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, SituationState> _states =
            new Dictionary<string, SituationState>(StringComparer.Ordinal);
        private readonly List<string> _stateOrder = new List<string>();

        public int DefinitionCount => _definitions.Count;
        public int StateCount => _stateOrder.Count;

        public IReadOnlyDictionary<string, SituationDefinition> Definitions => _definitions;

        public bool Register(SituationDefinition definition, out string error)
        {
            error = string.Empty;
            if (definition == null)
            {
                error = "definition is null";
                return false;
            }
            if (!definition.Validate(out error)) return false;
            if (_definitions.ContainsKey(definition.id))
            {
                error = "duplicate situation definition id: " + definition.id;
                return false;
            }
            _definitions[definition.id] = definition;
            return true;
        }

        public bool TryGetDefinition(string definitionId, out SituationDefinition definition)
        {
            return _definitions.TryGetValue(definitionId ?? string.Empty, out definition);
        }

        public SituationState GetState(string definitionId, int realmId)
        {
            return _states.TryGetValue(Key(definitionId, realmId), out SituationState state) ? state : null;
        }

        public List<SituationState> GetStatesOfRealm(int realmId, bool includeInactive = false)
        {
            var result = new List<SituationState>();
            for (int i = 0; i < _stateOrder.Count; i++)
            {
                SituationState state = _states[_stateOrder[i]];
                if (state == null || state.realmId != realmId) continue;
                if (!state.isActive && !includeInactive) continue;
                result.Add(state);
            }
            return result;
        }

        public SituationState Start(string definitionId, int realmId, int day, float? initialProgress = null)
        {
            if (realmId < 0 || !_definitions.TryGetValue(definitionId ?? string.Empty, out SituationDefinition definition))
                return null;
            string key = Key(definitionId, realmId);
            if (_states.TryGetValue(key, out SituationState existing) && existing.isActive) return null;
            float progress = initialProgress.HasValue && !float.IsNaN(initialProgress.Value)
                && !float.IsInfinity(initialProgress.Value) ? initialProgress.Value : definition.startProgress;
            progress = Clamp(progress, definition.minProgress, definition.maxProgress);
            var state = new SituationState
            {
                definitionId = definition.id,
                realmId = realmId,
                progress = progress,
                lastTriggeredStage = FindInitialStageIndex(definition, progress),
                startedDay = day,
                lastTickDay = day,
                isActive = true
            };
            // 启动即处于边界时直接视为已解决/失败，但不重复生成阶段事件。
            if (progress >= definition.maxProgress)
            {
                state.isActive = false;
            }
            else if (definition.startProgress > definition.minProgress && progress <= definition.minProgress)
            {
                state.isActive = false;
            }
            _states[key] = state;
            if (!_stateOrder.Contains(key)) _stateOrder.Add(key);
            return state;
        }

        public List<SituationTransition> Adjust(string definitionId, int realmId, float delta)
        {
            var transitions = new List<SituationTransition>();
            if (float.IsNaN(delta) || float.IsInfinity(delta)) return transitions;
            if (!_states.TryGetValue(Key(definitionId, realmId), out SituationState state) || state == null
                || !state.isActive) return transitions;
            if (!_definitions.TryGetValue(state.definitionId, out SituationDefinition definition)) return transitions;
            state.progress = Clamp(state.progress + delta, definition.minProgress, definition.maxProgress);
            Evaluate(state, definition, state.lastTickDay, transitions);
            return transitions;
        }

        public List<SituationTransition> Tick(int day)
        {
            var transitions = new List<SituationTransition>();
            for (int i = 0; i < _stateOrder.Count; i++)
            {
                SituationState state = _states[_stateOrder[i]];
                if (state == null || !state.isActive) continue;
                if (!_definitions.TryGetValue(state.definitionId, out SituationDefinition definition)) continue;
                if (day <= state.lastTickDay)
                {
                    continue;
                }
                int elapsedDays = day - state.lastTickDay;
                state.lastTickDay = day;
                if (definition.dailyDrift != 0f)
                {
                    state.progress = Clamp(state.progress + definition.dailyDrift * elapsedDays,
                        definition.minProgress, definition.maxProgress);
                }
                Evaluate(state, definition, day, transitions);
            }
            return transitions;
        }

        private static void Evaluate(SituationState state, SituationDefinition definition, int day,
            List<SituationTransition> transitions)
        {
            if (state == null || definition == null || !state.isActive) return;
            if (definition.stages != null)
            {
                for (int i = state.lastTriggeredStage + 1; i < definition.stages.Count; i++)
                {
                    SituationStageDefinition stage = definition.stages[i];
                    if (stage == null || state.progress < stage.threshold) break;
                    state.lastTriggeredStage = i;
                    if (!string.IsNullOrEmpty(stage.eventId))
                    {
                        transitions.Add(new SituationTransition
                        {
                            definitionId = definition.id,
                            realmId = state.realmId,
                            kind = SituationTransitionKind.Stage,
                            stageIndex = i,
                            eventId = stage.eventId,
                            progress = state.progress,
                            day = day
                        });
                    }
                }
            }
            if (state.progress >= definition.maxProgress)
            {
                state.isActive = false;
                transitions.Add(new SituationTransition
                {
                    definitionId = definition.id,
                    realmId = state.realmId,
                    kind = SituationTransitionKind.Resolved,
                    stageIndex = -1,
                    eventId = string.Empty,
                    progress = state.progress,
                    day = day
                });
                return;
            }
            if (definition.startProgress > definition.minProgress && state.progress <= definition.minProgress)
            {
                state.isActive = false;
                transitions.Add(new SituationTransition
                {
                    definitionId = definition.id,
                    realmId = state.realmId,
                    kind = SituationTransitionKind.Failed,
                    stageIndex = -1,
                    eventId = string.Empty,
                    progress = state.progress,
                    day = day
                });
            }
        }

        private static int FindInitialStageIndex(SituationDefinition definition, float progress)
        {
            int index = -1;
            if (definition.stages == null) return index;
            for (int i = 0; i < definition.stages.Count; i++)
            {
                SituationStageDefinition stage = definition.stages[i];
                if (stage != null && progress >= stage.threshold) index = i;
            }
            return index;
        }

        public List<SituationState> Capture()
        {
            var result = new List<SituationState>();
            for (int i = 0; i < _stateOrder.Count; i++)
            {
                SituationState state = _states[_stateOrder[i]];
                if (state != null) result.Add(Clone(state));
            }
            return result;
        }

        public void Restore(List<SituationState> states)
        {
            Clear();
            if (states == null) return;
            for (int i = 0; i < states.Count; i++)
            {
                SituationState source = states[i];
                if (source == null || string.IsNullOrEmpty(source.definitionId) || source.realmId < 0) continue;
                string key = Key(source.definitionId, source.realmId);
                if (_states.ContainsKey(key)) continue;
                _states[key] = Clone(source);
                _stateOrder.Add(key);
            }
        }

        public void Clear()
        {
            _states.Clear();
            _stateOrder.Clear();
        }

        private static SituationState Clone(SituationState source)
        {
            return new SituationState
            {
                definitionId = source.definitionId ?? string.Empty,
                realmId = source.realmId,
                progress = source.progress,
                lastTriggeredStage = source.lastTriggeredStage,
                startedDay = source.startedDay,
                lastTickDay = source.lastTickDay,
                isActive = source.isActive
            };
        }

        private static string Key(string definitionId, int realmId)
        {
            return (definitionId ?? string.Empty) + "|" + realmId;
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
