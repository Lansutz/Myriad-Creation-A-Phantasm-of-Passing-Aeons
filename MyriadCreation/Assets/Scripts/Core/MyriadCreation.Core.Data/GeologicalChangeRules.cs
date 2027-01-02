using System;

namespace MyriadCreation.Core.Data
{
    /// <summary>
    /// D263：长期地质变迁的纯标量规则（纳入 P7.5“极慢 tick：构造抬升/侵蚀/沉积/海平面”规划的第一步）。
    /// 本步只做可确定性验证的陆地高程演化：板块边界抬升、坡度×降水侵蚀、低地河流沉积；
    /// 海平面变化与板块漂移方向仍属 P7.5 后续阶段（见 D263 文档第 6 节），不在此处伪造。
    /// </summary>
    public static class GeologicalChangeRules
    {
        /// <summary>一个地质纪元 = 100 年；默认每 100 年最多推进一次，避免逐日全图改写。</summary>
        public const int EpochYears = 100;

        /// <summary>高程变化达到该阈值才标记气候脏块（1% 归一化高程以内的微小变化不重算全图气候）。</summary>
        public const float ClimateDirtyDelta = 0.0005f;

        public const float BoundaryUpliftPerCentury = 0.0015f;
        public const float ErosionPerCentury = 0.0007f;
        public const float RiverDepositionPerCentury = 0.0004f;
        public const float MinLandElevation01 = 0.02f;

        /// <summary>
        /// 计算一块陆地经过 years 年后的高程（0–1 归一化相对海平面高度，范围夹到 [0.02,1]）。
        /// 非陆地不应调用；板块边界抬升、侵蚀随坡度与降水增加、低地河流沉积在 elevation&lt;0.45 时生效。
        /// </summary>
        public static float NextLandElevation(float elevation01, float slopeDegree, float annualPrecipMm, bool isRiver, bool plateBoundary, int years)
        {
            if (years <= 0) return Clamp(elevation01, MinLandElevation01, 1f);
            float centuries = years / (float)EpochYears;
            float uplift = plateBoundary ? BoundaryUpliftPerCentury * centuries : 0f;
            float slopeFactor = Clamp(slopeDegree / 45f, 0f, 1f);
            float precipFactor = Clamp(annualPrecipMm / 1200f, 0.2f, 1.5f);
            float erosion = -ErosionPerCentury * slopeFactor * precipFactor * centuries;
            float deposition = isRiver && elevation01 < 0.45f ? RiverDepositionPerCentury * centuries : 0f;
            return Clamp(elevation01 + uplift + erosion + deposition, MinLandElevation01, 1f);
        }

        public static bool ShouldMarkClimateDirty(float oldElevation01, float newElevation01)
        {
            return Math.Abs(newElevation01 - oldElevation01) >= ClimateDirtyDelta;
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
