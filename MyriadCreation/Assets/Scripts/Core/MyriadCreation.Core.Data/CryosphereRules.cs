using System;

namespace MyriadCreation.Core.Data
{
    /// <summary>D263：水面类型（用于河湖/海洋封冻差异）。</summary>
    public enum WaterBodyKind
    {
        None = 0,
        River = 1,
        Lake = 2,
        Sea = 3
    }

    /// <summary>
    /// D263：季节封冻/积雪纯规则（无 Unity 依赖，供 PlanetClimateSimulator、Army/TerrainConditions 与 v91 共用）。
    /// 设计依据：EU5 的冬季河流/湖泊/海域结冰与解冻（Tinto Talks #28）以及湖冰/河冰物候研究
    /// （冬季封冻、春季解冻；持续低温累积成冰、温度回升消融）。游戏用“离散冰盖 0–1 + 阈值封冻”而非连续热力学，
    /// 换取确定性、可存档与 tooltip 可审计；效果不是简单的“冬季全图封冻”，而是由年温、季节温度与水体类型共同决定。
    /// </summary>
    public static class CryosphereRules
    {
        /// <summary>水面封冻阈值：冰盖覆盖 ≥ 50% 视为封冻（河流可涉水/湖泊可通行冰面）。</summary>
        public const float FreezeCoverThreshold = 0.5f;

        /// <summary>河流封冻需要更低气温（流动水体散热/扰动更大）；湖泊居中；海洋受盐度与热容量影响最深。</summary>
        public const float RiverFreezingPointC = -2.5f;
        public const float LakeFreezingPointC = -0.5f;
        public const float SeaFreezingPointC = -1.8f;

        public const float FreezeRatePerDay = 0.05f;
        public const float ThawRatePerDay = 0.08f;
        public const float SnowMeltRatePerDay = 0.07f;
        public const float SnowAccumRatePerDay = 0.06f;

        /// <summary>季节温度：annualTemp + 振幅×cos(2π(dayFraction - 峰值))；北半球峰值约 0.55（7 月下旬），南半球相反。</summary>
        public static float SeasonalTemperature(float annualTemp, float latitudeDeg, float dayFraction, bool isLand, bool isCoast)
        {
            float latAbs = Math.Abs(latitudeDeg);
            float amplitude = 2f + latAbs / 90f * 18f + (isLand && !isCoast ? 4f : 0f);
            float peak = latitudeDeg >= 0f ? 0.55f : 0.05f;
            double phase = 2.0 * Math.PI * (dayFraction - peak);
            return annualTemp + amplitude * (float)Math.Cos(phase);
        }

        public static float FreezingPoint(WaterBodyKind kind)
        {
            switch (kind)
            {
                case WaterBodyKind.River: return RiverFreezingPointC;
                case WaterBodyKind.Lake: return LakeFreezingPointC;
                case WaterBodyKind.Sea: return SeaFreezingPointC;
                default: return 0f;
            }
        }

        public static WaterBodyKind ClassifyWaterBody(bool isRiver, bool isLand, bool isLake)
        {
            if (isRiver) return WaterBodyKind.River;
            if (isLand) return WaterBodyKind.None;
            return isLake ? WaterBodyKind.Lake : WaterBodyKind.Sea;
        }

        /// <summary>初始化/年度气候重算时的基准冰盖（无季节相位；之后由 UpdateForSeason 推进）。</summary>
        public static float InitialIceCover(float annualTemp, WaterBodyKind kind)
        {
            if (kind == WaterBodyKind.None) return 0f;
            float point = FreezingPoint(kind);
            if (annualTemp >= point) return 0f;
            return Clamp01((point - annualTemp) / 10f);
        }

        /// <summary>
        /// 推进水面冰盖：目标冰盖由当前气温与封冻阈值决定（低于阈值越深越厚），
        /// 冻结有滞后（冰盖增长慢于消退），按 stepDays 线性逼近目标。返回 0..1 冰盖。
        /// </summary>
        public static float AdvanceIceCover(float currentIce, float currentTemp, float annualTemp, WaterBodyKind kind, float stepDays)
        {
            if (kind == WaterBodyKind.None) return 0f;
            currentIce = Clamp01(currentIce);
            float point = FreezingPoint(kind);
            float target = currentTemp < point ? Clamp01((point - currentTemp) / 10f) : 0f;
            // 海洋热容量大：年均温温和的海洋即使寒潮短时低于阈值也不封冻；
            if (kind == WaterBodyKind.Sea && annualTemp > 6f) target = 0f;
            float rate = target > currentIce ? FreezeRatePerDay : ThawRatePerDay;
            return MoveTowards(currentIce, target, rate * Math.Max(0f, stepDays));
        }

        public static bool IsFrozen(float iceCover01)
        {
            return iceCover01 >= FreezeCoverThreshold;
        }

        public static float InitialSnowCover(float annualTemp, float precipitationMm, bool isLand)
        {
            if (!isLand) return 0f;
            if (annualTemp >= 2f) return 0f;
            float snow = Clamp01((2f - annualTemp) / 12f);
            if (precipitationMm < 100f) snow *= 0.5f;
            return snow;
        }

        /// <summary>推进陆地积雪：气温 &lt; 2℃ 开始积雪（降水越少上限越低），≥2℃ 积雪消融；河流不积雪（水面由冰盖表示）。</summary>
        public static float AdvanceSnowCover(float currentSnow, float currentTemp, float precipitationMm, bool isLand, float stepDays)
        {
            if (!isLand) return 0f;
            currentSnow = Clamp01(currentSnow);
            float target = currentTemp < 2f ? Clamp01((2f - currentTemp) / 12f) : 0f;
            if (precipitationMm < 100f) target *= 0.5f;
            float rate = target > currentSnow ? SnowAccumRatePerDay : SnowMeltRatePerDay;
            return MoveTowards(currentSnow, target, rate * Math.Max(0f, stepDays));
        }

        /// <summary>面向 UI/测试的稳定中文状态摘要。</summary>
        public static string DescribeState(float currentTemp, float snowCover01, float iceCover01, WaterBodyKind kind)
        {
            string state;
            if (kind != WaterBodyKind.None)
            {
                state = IsFrozen(iceCover01) ? "封冻" : (iceCover01 > 0.05f ? "初冻/融冰" : "开阔水面");
            }
            else
            {
                state = snowCover01 >= 0.5f ? "积雪" : (snowCover01 > 0.05f ? "薄雪" : "无雪");
            }
            return "气温" + currentTemp.ToString("0.0") + "℃ 积雪" + (snowCover01 * 100f).ToString("0") + "% 冰盖" + (iceCover01 * 100f).ToString("0") + "% " + state;
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
