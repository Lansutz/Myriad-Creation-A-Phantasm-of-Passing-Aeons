using System;
using MyriadCreation.Core.Enums;

namespace MyriadCreation.Core.Data
{
    /// <summary>
    /// D265：季节气候纯规则（无 Unity 依赖）。
    /// 月度温度采用 North, Mengel &amp; Short (1983) 季节能量平衡的直观近似：
    /// 太阳辐射季节强迫按纬度缩放，陆地/海岸/海洋按热容量取不同振幅与相位滞后（海洋滞后大于陆地）；
    /// 月度降水把年降水分配到 12 个月（热带季风、地中海冬雨、内陆对流、均匀海洋等少量气候型），
    /// 再据 Beck et al. (2018) 更新 Köppen-Geiger 判据（C/D 以最冷月 0℃ 为界）、UNEP 干旱指数
    /// （AI = P/PET，PET 采用 Holdridge 的 clamp(T,0,30)×50mm）与 ≥5℃/≥10℃ 生长季天数给出季节气候画像。
    /// 全部方法确定性、无随机、无分配（Fill* 由气候模拟器复用缓冲区，避免每地块 GC）。
    /// </summary>
    public static class SeasonalClimateRules
    {
        public const int Months = 12;

        /// <summary>北半球夏至日序/年长（约 172/365）；南半球加 0.5。</summary>
        public const float SummerSolsticeNorth = 0.4712f;

        /// <summary>生长季（喜凉作物/一般植被）阈值 5℃；喜温作物阈值 10℃。</summary>
        public const float GrowingSeasonThresholdC = 5f;
        public const float WarmSeasonThresholdC = 10f;

        /// <summary>Beck et al. (2018) 更新 Köppen：C/D 以最冷月 &gt; 0℃ / ≤ 0℃ 区分（不再是旧 Kottek 的 −3℃）。</summary>
        public const float ColdMonthBoundaryC = 0f;

        public const float HyperAridThreshold = 0.05f;
        public const float AridThreshold = 0.20f;
        public const float SemiAridThreshold = 0.50f;
        public const float DrySubhumidThreshold = 0.65f;

        /// <summary>年温振幅基础：1.5℃ + 18℃×|lat|/90，再按下垫面热容量缩放（内陆 &gt; 海岸 &gt; 海洋）。</summary>
        public const float BaseAmplitudeC = 1.5f;
        public const float LatitudeAmplitudeC = 18f;
        public const float InlandAmplitudeScale = 1.15f;
        public const float CoastAmplitudeScale = 0.68f;
        public const float OceanAmplitudeScale = 0.51f;

        /// <summary>相位滞后日数：太阳辐射峰值到气温峰值（内陆 25 日、海岸 35 日、海洋 55 日）。</summary>
        public const float InlandLagDays = 25f;
        public const float CoastLagDays = 35f;
        public const float OceanLagDays = 55f;

        public const float MinPrecipWeight = 0.05f;

        /// <summary>按月份填充 12 个月平均气温（℃）。dest 长度至少 12。</summary>
        public static void FillMonthlyTemperatures(float annualTempC, float latitudeDeg, bool isLand, bool isCoast,
            int daysPerYear, float[] dest)
        {
            if (dest == null || dest.Length < Months) throw new ArgumentException("dest 至少需要 12 个元素", nameof(dest));
            int days = Math.Max(12, daysPerYear);
            float latAbs = Math.Min(90f, Math.Abs(latitudeDeg));
            float latFactor = latAbs / 90f;
            float amplitude = (BaseAmplitudeC + LatitudeAmplitudeC * latFactor) *
                (!isLand ? OceanAmplitudeScale : (isCoast ? CoastAmplitudeScale : InlandAmplitudeScale));
            float lagDays = !isLand ? OceanLagDays : (isCoast ? CoastLagDays : InlandLagDays);
            float solstice = latitudeDeg >= 0f ? SummerSolsticeNorth : SummerSolsticeNorth + 0.5f;
            float peak = solstice + lagDays / days;
            double twoPi = Math.PI * 2.0;
            for (int m = 0; m < Months; m++)
            {
                double fraction = (m + 0.5) / 12.0;
                dest[m] = annualTempC + amplitude * (float)Math.Cos(twoPi * (fraction - peak));
            }
        }

        public static float[] MonthlyTemperatures(float annualTempC, float latitudeDeg, bool isLand, bool isCoast,
            int daysPerYear = 365)
        {
            float[] result = new float[Months];
            FillMonthlyTemperatures(annualTempC, latitudeDeg, isLand, isCoast, daysPerYear, result);
            return result;
        }

        /// <summary>
        /// 按气候型把年降水分配到 12 个月（单位 mm/月），总和不超出浮点误差。
        /// 热带季风（|lat| 12–25）夏雨集中；副热带海岸（25–42）地中海式冬雨；
        /// 中纬内陆（42–65）对流夏雨；其余近似均匀（海洋振幅更小）。
        /// </summary>
        public static void FillMonthlyPrecipitation(float annualPrecipMm, float latitudeDeg, bool isLand, bool isCoast,
            float[] dest)
        {
            if (dest == null || dest.Length < Months) throw new ArgumentException("dest 至少需要 12 个元素", nameof(dest));
            if (annualPrecipMm <= 0f)
            {
                for (int m = 0; m < Months; m++) dest[m] = 0f;
                return;
            }
            float latAbs = Math.Min(90f, Math.Abs(latitudeDeg));
            float summerPeak = latitudeDeg >= 0f ? 0.542f : 0.042f; // 7 月中旬 / 1 月中旬
            float winterPeak = summerPeak >= 0.5f ? summerPeak - 0.5f : summerPeak + 0.5f;
            float amplitude;
            float peak;
            if (latAbs < 12f)
            {
                amplitude = 0.35f;
                peak = summerPeak;
            }
            else if (latAbs < 25f)
            {
                amplitude = 0.65f * (isLand && !isCoast ? 0.85f : 1f);
                peak = summerPeak;
            }
            else if (latAbs < 42f && (isCoast || !isLand))
            {
                amplitude = 0.55f;
                peak = winterPeak;
            }
            else if (latAbs < 65f && isLand && !isCoast)
            {
                amplitude = 0.30f;
                peak = summerPeak;
            }
            else
            {
                amplitude = 0.12f;
                peak = summerPeak;
            }
            double twoPi = Math.PI * 2.0;
            float totalWeight = 0f;
            for (int m = 0; m < Months; m++)
            {
                double fraction = (m + 0.5) / 12.0;
                float weight = 1f + amplitude * (float)Math.Cos(twoPi * (fraction - peak));
                if (weight < MinPrecipWeight) weight = MinPrecipWeight;
                dest[m] = weight;
                totalWeight += weight;
            }
            float scale = annualPrecipMm / Math.Max(0.0001f, totalWeight);
            for (int m = 0; m < Months; m++) dest[m] *= scale;
        }

        public static float[] MonthlyPrecipitation(float annualPrecipMm, float latitudeDeg, bool isLand, bool isCoast)
        {
            float[] result = new float[Months];
            FillMonthlyPrecipitation(annualPrecipMm, latitudeDeg, isLand, isCoast, result);
            return result;
        }

        /// <summary>按日历天数等分 12 个月后，达到 threshold 的月份天数之和（默认 ≥5℃ 生长季）。</summary>
        public static float GrowingSeasonDays(float[] monthlyTemps, int daysPerYear, float threshold = GrowingSeasonThresholdC)
        {
            if (monthlyTemps == null || monthlyTemps.Length < Months) return 0f;
            int days = Math.Max(12, daysPerYear);
            int baseDays = days / 12;
            int remainder = days % 12;
            float total = 0f;
            for (int m = 0; m < Months; m++)
            {
                if (monthlyTemps[m] >= threshold) total += baseDays + (m < remainder ? 1 : 0);
            }
            return total;
        }

        /// <summary>达到 ≥10℃ 的月份数（Köppen 第三字母 Tmon10 与喜温作物季）。</summary>
        public static int WarmMonthCount(float[] monthlyTemps)
        {
            if (monthlyTemps == null || monthlyTemps.Length < Months) return 0;
            int count = 0;
            for (int m = 0; m < Months; m++)
            {
                if (monthlyTemps[m] > WarmSeasonThresholdC) count++;
            }
            return count;
        }

        /// <summary>UNEP 干旱指数 AI = P / PET；PET 沿用 Holdridge 口径 clamp(T,0,30)×50mm。</summary>
        public static float AridityIndex(float precipitationMm, float temperatureC)
        {
            float clamped = temperatureC < 0f ? 0f : (temperatureC > 30f ? 30f : temperatureC);
            float pet = clamped * 50f;
            float precip = precipitationMm > 0f ? precipitationMm : 0f;
            if (pet <= 0.01f) return precip > 0f ? 10f : 0f;
            return precip / pet;
        }

        public static GameEnums.AridityZone ClassifyAridity(float aridityIndex)
        {
            if (aridityIndex < HyperAridThreshold) return GameEnums.AridityZone.HyperArid;
            if (aridityIndex < AridThreshold) return GameEnums.AridityZone.Arid;
            if (aridityIndex < SemiAridThreshold) return GameEnums.AridityZone.SemiArid;
            if (aridityIndex < DrySubhumidThreshold) return GameEnums.AridityZone.DrySubhumid;
            return GameEnums.AridityZone.Humid;
        }

        /// <summary>
        /// Beck et al. (2018) / Kottek et al. (2006) 更新 Köppen-Geiger 主气候分类（31 类，含第三字母）。
        /// 判据顺序：E 极地 → B 干旱 → A 热带 → C/D 温带/寒带；C/D 以最冷月 0℃ 分界；a/b/c/d 按最热月与 ≥10℃ 月数。
        /// </summary>
        public static GameEnums.KoppenClimate ClassifyKoppen(float[] monthlyTempC, float[] monthlyPrecipMm, float latitudeDeg)
        {
            if (monthlyTempC == null || monthlyPrecipMm == null ||
                monthlyTempC.Length < Months || monthlyPrecipMm.Length < Months)
                return GameEnums.KoppenClimate.EF;

            float tCold = monthlyTempC[0];
            float tHot = monthlyTempC[0];
            float mat = 0f;
            float map = 0f;
            int tMon10 = 0;
            float pDry = float.MaxValue;
            bool north = latitudeDeg >= 0f;
            float pSummerDry = float.MaxValue, pSummerWet = float.MinValue;
            float pWinterDry = float.MaxValue, pWinterWet = float.MinValue;
            float pSummerTotal = 0f, pWinterTotal = 0f;
            for (int m = 0; m < Months; m++)
            {
                float t = monthlyTempC[m];
                float p = Math.Max(0f, monthlyPrecipMm[m]);
                mat += t;
                map += p;
                if (t < tCold) tCold = t;
                if (t > tHot) tHot = t;
                if (t > WarmSeasonThresholdC) tMon10++;
                if (m == 0 || p < pDry) pDry = p;
                bool summer = north ? (m >= 3 && m <= 8) : (m >= 9 || m <= 2);
                if (summer)
                {
                    pSummerTotal += p;
                    if (p < pSummerDry) pSummerDry = p;
                    if (p > pSummerWet) pSummerWet = p;
                }
                else
                {
                    pWinterTotal += p;
                    if (p < pWinterDry) pWinterDry = p;
                    if (p > pWinterWet) pWinterWet = p;
                }
            }
            mat /= Months;
            if (pDry == float.MaxValue) pDry = 0f;

            // 1) 极地 E：最热月 ≤10℃；ET 最热月 >0℃，否则 EF。
            if (tHot <= 10f) return tHot <= 0f ? GameEnums.KoppenClimate.EF : GameEnums.KoppenClimate.ET;

            // 2) 干旱 B：Pann < 10×Pth；夏季（或冬季）降水占 ≥70% 时阈值更高。
            //    Pth = 2×MAT + (冬季主导? 0 : 夏季主导? 28 : 14)。
            float pth = 2f * mat;
            if (map <= 0.001f) pth += 14f;
            else if (pWinterTotal > 0.7f * map) pth += 0f;
            else if (pSummerTotal > 0.7f * map) pth += 28f;
            else pth += 14f;
            if (map < 10f * pth)
            {
                bool hot = mat >= 18f;
                if (map < 5f * pth) return hot ? GameEnums.KoppenClimate.BWh : GameEnums.KoppenClimate.BWk;
                return hot ? GameEnums.KoppenClimate.BSh : GameEnums.KoppenClimate.BSk;
            }

            // 3) 热带 A：最冷月 ≥18℃。
            if (tCold >= 18f)
            {
                if (pDry >= 60f) return GameEnums.KoppenClimate.Af;
                if (pDry >= 100f - map / 25f) return GameEnums.KoppenClimate.Am;
                return pSummerDry < pWinterDry ? GameEnums.KoppenClimate.As : GameEnums.KoppenClimate.Aw;
            }

            // 4) C 温带 / D 寒带：最热月 >10℃；C 的最冷月 >0℃。
            bool isC = tCold > ColdMonthBoundaryC;
            int season = 0; // 0=f, 1=s, 2=w
            if (pWinterDry < pSummerWet * 0.1f) season = 2;
            else if (pSummerDry < 40f && pSummerDry < pWinterWet / 3f) season = 1;
            int thermal; // 0=a, 1=b, 2=c, 3=d
            if (tHot >= 22f) thermal = 0;
            else if (tMon10 >= 4) thermal = 1;
            else if (!isC && tCold < -38f) thermal = 3;
            else thermal = 2;

            if (isC)
            {
                switch (season)
                {
                    case 2:
                        return thermal == 0 ? GameEnums.KoppenClimate.Cwa : (thermal == 1 ? GameEnums.KoppenClimate.Cwb : GameEnums.KoppenClimate.Cwc);
                    case 1:
                        return thermal == 0 ? GameEnums.KoppenClimate.Csa : (thermal == 1 ? GameEnums.KoppenClimate.Csb : GameEnums.KoppenClimate.Csc);
                    default:
                        return thermal == 0 ? GameEnums.KoppenClimate.Cfa : (thermal == 1 ? GameEnums.KoppenClimate.Cfb : GameEnums.KoppenClimate.Cfc);
                }
            }
            switch (season)
            {
                case 2:
                    if (thermal == 0) return GameEnums.KoppenClimate.Dwa;
                    if (thermal == 1) return GameEnums.KoppenClimate.Dwb;
                    if (thermal == 2) return GameEnums.KoppenClimate.Dwc;
                    return GameEnums.KoppenClimate.Dwd;
                case 1:
                    if (thermal == 0) return GameEnums.KoppenClimate.Dsa;
                    if (thermal == 1) return GameEnums.KoppenClimate.Dsb;
                    if (thermal == 2) return GameEnums.KoppenClimate.Dsc;
                    return GameEnums.KoppenClimate.Dsd;
                default:
                    if (thermal == 0) return GameEnums.KoppenClimate.Dfa;
                    if (thermal == 1) return GameEnums.KoppenClimate.Dfb;
                    if (thermal == 2) return GameEnums.KoppenClimate.Dfc;
                    return GameEnums.KoppenClimate.Dfd;
            }
        }
    }
}
