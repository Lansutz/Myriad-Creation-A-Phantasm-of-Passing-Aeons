using System;
using System.Collections.Generic;

namespace MyriadCreation.Simulation.Planning
{
    /// <summary>D251 单条优势/劣势来源：来源 id 仅用于解释与审计，不参与结算。</summary>
    [Serializable]
    public sealed class TabletopRollModeSource
    {
        public string sourceId = string.Empty;
        public TabletopRollMode mode = TabletopRollMode.Normal;
    }

    /// <summary>D251 多来源优势/劣势的合并结论。</summary>
    [Serializable]
    public sealed class TabletopRollModeResolution
    {
        public TabletopRollMode mode = TabletopRollMode.Normal;
        public bool hasAdvantageSource;
        public bool hasDisadvantageSource;
        public bool cancelled;
        public string reason = "normal";
        public List<string> advantageSourceIds = new List<string>();
        public List<string> disadvantageSourceIds = new List<string>();
    }

    /// <summary>
    /// D251 优势/劣势来源合并（参考 D&amp;D 5e/2024：多来源优势不叠加；只要同时存在优势与劣势来源，
    /// 无论各有几条，一律互相抵消为普通掷骰）。注意该规则不是逐条左右折叠的二元运算——
    /// 两条劣势夹一条优势时逐条折叠会得到不同结果，因此这里显式按“是否出现过两类来源”判定。
    /// </summary>
    public static class TabletopRollModeRules
    {
        public static TabletopRollModeResolution Resolve(IEnumerable<TabletopRollMode> modes)
        {
            List<TabletopRollModeSource> sources = null;
            if (modes != null)
            {
                sources = new List<TabletopRollModeSource>();
                int index = 0;
                foreach (TabletopRollMode mode in modes)
                {
                    if (mode == TabletopRollMode.Normal) { index++; continue; }
                    sources.Add(new TabletopRollModeSource { sourceId = "source_" + index, mode = mode });
                    index++;
                }
            }
            return Resolve(sources);
        }

        public static TabletopRollModeResolution Resolve(IEnumerable<TabletopRollModeSource> sources)
        {
            var result = new TabletopRollModeResolution();
            if (sources != null)
            {
                foreach (TabletopRollModeSource source in sources)
                {
                    if (source == null) continue;
                    if (source.mode == TabletopRollMode.Advantage)
                    {
                        result.hasAdvantageSource = true;
                        result.advantageSourceIds.Add(source.sourceId ?? string.Empty);
                    }
                    else if (source.mode == TabletopRollMode.Disadvantage)
                    {
                        result.hasDisadvantageSource = true;
                        result.disadvantageSourceIds.Add(source.sourceId ?? string.Empty);
                    }
                }
            }
            if (result.hasAdvantageSource && result.hasDisadvantageSource)
            {
                result.mode = TabletopRollMode.Normal;
                result.cancelled = true;
                result.reason = "cancelled_advantage_and_disadvantage";
            }
            else if (result.hasAdvantageSource)
            {
                result.mode = TabletopRollMode.Advantage;
                result.reason = "advantage";
            }
            else if (result.hasDisadvantageSource)
            {
                result.mode = TabletopRollMode.Disadvantage;
                result.reason = "disadvantage";
            }
            else
            {
                result.mode = TabletopRollMode.Normal;
                result.reason = "normal";
            }
            return result;
        }

        /// <summary>把显式 rollMode 也视作一条来源（Normal 忽略），与来源列表合并。</summary>
        public static TabletopRollModeResolution Resolve(TabletopRollMode explicitMode, IEnumerable<TabletopRollMode> additionalModes)
        {
            var list = new List<TabletopRollMode>();
            if (explicitMode != TabletopRollMode.Normal) list.Add(explicitMode);
            if (additionalModes != null) list.AddRange(additionalModes);
            return Resolve(list);
        }
    }
}
