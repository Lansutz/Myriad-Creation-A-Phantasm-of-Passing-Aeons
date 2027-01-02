using System;
using System.IO;
using System.Reflection;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;

namespace SeasonalClimateCheck
{
    internal static class Program
    {
        private static int _assertions;
        private static string _root;

        private static void Check(bool condition, string message)
        {
            _assertions++;
            if (!condition)
            {
                Console.Error.WriteLine("FAIL: " + message);
                Environment.Exit(1);
            }
        }

        private static void Near(float expected, float actual, float tolerance, string message)
        {
            Check(Math.Abs(expected - actual) <= tolerance,
                message + " (expected " + expected + ", got " + actual + ")");
        }

        private static string ReadSource(string relativePath)
        {
            string path = Path.Combine(_root, relativePath);
            Check(File.Exists(path), "缺少源码: " + relativePath);
            return File.ReadAllText(path);
        }

        private static void ThrowsArgumentException(Action action, string message)
        {
            bool thrown = false;
            try { action(); }
            catch (ArgumentException) { thrown = true; }
            Check(thrown, message);
        }

        private static float[] Const(float value)
        {
            float[] a = new float[12];
            for (int i = 0; i < 12; i++) a[i] = value;
            return a;
        }

        private static float[] UniformPrecip(float value)
        {
            return Const(value);
        }

        private static float[] Pattern(float summer, float winter)
        {
            // 北半球：4–9 月（索引 3..8）为夏；其余为冬。南半球调用方自行翻转后传入。
            float[] a = new float[12];
            for (int m = 0; m < 12; m++) a[m] = (m >= 3 && m <= 8) ? summer : winter;
            return a;
        }

        private static float[] PatternSouth(float summer, float winter)
        {
            float[] a = new float[12];
            for (int m = 0; m < 12; m++) a[m] = (m >= 9 || m <= 2) ? summer : winter;
            return a;
        }

        private static float Mean(float[] a)
        {
            float s = 0f;
            for (int i = 0; i < a.Length; i++) s += a[i];
            return s / a.Length;
        }

        private static float Range(float[] a)
        {
            float lo = a[0], hi = a[0];
            for (int i = 1; i < a.Length; i++)
            {
                if (a[i] < lo) lo = a[i];
                if (a[i] > hi) hi = a[i];
            }
            return hi - lo;
        }

        private static int ArgMax(float[] a)
        {
            int idx = 0;
            for (int i = 1; i < a.Length; i++) if (a[i] > a[idx]) idx = i;
            return idx;
        }

        private static int ArgMin(float[] a)
        {
            int idx = 0;
            for (int i = 1; i < a.Length; i++) if (a[i] < a[idx]) idx = i;
            return idx;
        }

        private static float Sum(float[] a)
        {
            float s = 0f;
            for (int i = 0; i < a.Length; i++) s += a[i];
            return s;
        }

        private static bool AllFinite(float[] a)
        {
            for (int i = 0; i < a.Length; i++)
                if (float.IsNaN(a[i]) || float.IsInfinity(a[i])) return false;
            return true;
        }

        private static void CheckKoppen(string expected, float[] temps, float[] precip, float lat, string label)
        {
            GameEnums.KoppenClimate actual = SeasonalClimateRules.ClassifyKoppen(temps, precip, lat);
            Check(actual.ToString() == expected, label + " 应为 " + expected + "，实际 " + actual);
        }

        private static void ValidateEnumsAndFields()
        {
            string[] koppen = Enum.GetNames(typeof(GameEnums.KoppenClimate));
            string[] expected = {
                "Af", "Am", "As", "Aw",
                "BWh", "BWk", "BSh", "BSk",
                "Csa", "Csb", "Csc", "Cwa", "Cwb", "Cwc", "Cfa", "Cfb", "Cfc",
                "Dsa", "Dsb", "Dsc", "Dsd", "Dwa", "Dwb", "Dwc", "Dwd", "Dfa", "Dfb", "Dfc", "Dfd",
                "ET", "EF"
            };
            Check(koppen.Length == 31, "KoppenClimate 应为 31 类（含第三字母）");
            for (int i = 0; i < expected.Length; i++)
            {
                Check(koppen[i] == expected[i], "KoppenClimate 顺序: " + i + " -> " + koppen[i]);
                Check((int)(GameEnums.KoppenClimate)Enum.Parse(typeof(GameEnums.KoppenClimate), expected[i]) == i,
                    "KoppenClimate 枚举值: " + expected[i]);
            }
            string[] arid = Enum.GetNames(typeof(GameEnums.AridityZone));
            string[] aridExpected = { "HyperArid", "Arid", "SemiArid", "DrySubhumid", "Humid" };
            Check(arid.Length == 5, "AridityZone 应为 5 级");
            for (int i = 0; i < aridExpected.Length; i++)
                Check(arid[i] == aridExpected[i] && (int)(GameEnums.AridityZone)i == i, "AridityZone 顺序: " + i);

            Type tileType = typeof(TileData);
            string[] floatFields = { "seasonalPrecipMm", "seasonalAridityIndex", "aridityIndex", "growingSeasonDays" };
            for (int i = 0; i < floatFields.Length; i++)
            {
                FieldInfo f = tileType.GetField(floatFields[i], BindingFlags.Public | BindingFlags.Instance);
                Check(f != null && f.FieldType == typeof(float), "TileData 应有 float 字段 " + floatFields[i]);
            }
            FieldInfo kf = tileType.GetField("koppenClimate", BindingFlags.Public | BindingFlags.Instance);
            Check(kf != null && kf.FieldType == typeof(GameEnums.KoppenClimate), "TileData 应有 Köppen 字段");
            FieldInfo sf = tileType.GetField("seasonalClimateInitialized", BindingFlags.Public | BindingFlags.Instance);
            Check(sf != null && sf.FieldType == typeof(bool), "TileData 应有 seasonalClimateInitialized 字段");
        }

        private static void ValidateConstants()
        {
            Check(SeasonalClimateRules.Months == 12, "Months = 12");
            Near(0.4712f, SeasonalClimateRules.SummerSolsticeNorth, 1e-6f, "夏至日序常数");
            Near(5f, SeasonalClimateRules.GrowingSeasonThresholdC, 1e-6f, "生长季 5℃");
            Near(10f, SeasonalClimateRules.WarmSeasonThresholdC, 1e-6f, "暖季 10℃");
            Near(0f, SeasonalClimateRules.ColdMonthBoundaryC, 1e-6f, "Beck 2018 C/D 0℃ 界线");
            Near(0.05f, SeasonalClimateRules.HyperAridThreshold, 1e-6f, "UNEP 极旱 0.05");
            Near(0.20f, SeasonalClimateRules.AridThreshold, 1e-6f, "UNEP 干旱 0.20");
            Near(0.50f, SeasonalClimateRules.SemiAridThreshold, 1e-6f, "UNEP 半干旱 0.50");
            Near(0.65f, SeasonalClimateRules.DrySubhumidThreshold, 1e-6f, "UNEP 半湿润干旱 0.65");
            Near(1.5f, SeasonalClimateRules.BaseAmplitudeC, 1e-6f, "基础年温振幅 1.5℃");
            Near(18f, SeasonalClimateRules.LatitudeAmplitudeC, 1e-6f, "纬度振幅项 18℃");
            Check(SeasonalClimateRules.InlandAmplitudeScale > SeasonalClimateRules.CoastAmplitudeScale &&
                  SeasonalClimateRules.CoastAmplitudeScale > SeasonalClimateRules.OceanAmplitudeScale,
                "热容量振幅缩放：内陆 > 海岸 > 海洋");
            Check(SeasonalClimateRules.OceanLagDays > SeasonalClimateRules.CoastLagDays &&
                  SeasonalClimateRules.CoastLagDays > SeasonalClimateRules.InlandLagDays,
                "热惯性相位滞后：海洋 > 海岸 > 内陆");
            Check(SeasonalClimateRules.MinPrecipWeight > 0f && SeasonalClimateRules.MinPrecipWeight < 0.2f, "最小月降水权重合理");
        }

        private static void ValidateTemperature()
        {
            float[] dest = new float[12];
            (float temp, float lat, bool land, bool coast)[] samples = {
                (20f, 0f, true, false), (20f, 0f, false, false),
                (20f, 15f, true, false), (20f, 15f, true, true), (20f, 15f, false, false),
                (20f, 30f, true, false), (20f, 30f, true, true), (20f, 30f, false, false),
                (10f, 45f, true, false), (10f, 45f, true, true), (10f, 45f, false, false),
                (-5f, 60f, true, false), (-5f, 60f, false, false),
                (15f, -35f, true, false), (15f, -35f, false, false),
                (-20f, 90f, true, false), (-20f, -90f, true, false)
            };
            for (int s = 0; s < samples.Length; s++)
            {
                var q = samples[s];
                SeasonalClimateRules.FillMonthlyTemperatures(q.temp, q.lat, q.land, q.coast, 365, dest);
                Check(AllFinite(dest), "月温有限: " + s);
                Near(q.temp, Mean(dest), 0.01f, "月温年均守恒大样本 " + s);
                for (int m = 0; m < 12; m++)
                    Check(dest[m] >= q.temp - 35f && dest[m] <= q.temp + 35f, "月温物理范围 " + s + "/" + m);
            }

            SeasonalClimateRules.FillMonthlyTemperatures(20f, 30f, true, false, 365, dest);
            Check(ArgMax(dest) == 6, "北纬 30° 内陆最暖月应为 7 月索引 6");
            Check(ArgMin(dest) == 0, "北纬 30° 内陆最冷月应为 1 月索引 0");
            SeasonalClimateRules.FillMonthlyTemperatures(20f, 30f, false, false, 365, dest);
            Check(ArgMax(dest) == 7, "北纬 30° 海洋最暖月应为 8 月索引 7（55 日滞后）");
            Check(ArgMin(dest) == 1, "北纬 30° 海洋最冷月应为 2 月索引 1");

            SeasonalClimateRules.FillMonthlyTemperatures(20f, -30f, true, false, 365, dest);
            Check(ArgMax(dest) == 0 && ArgMin(dest) == 6, "南纬 30° 内陆 7 月最冷、1 月最暖");

            SeasonalClimateRules.FillMonthlyTemperatures(20f, 30f, true, false, 365, dest);
            float inlandRange = Range(dest);
            SeasonalClimateRules.FillMonthlyTemperatures(20f, 30f, true, true, 365, dest);
            float coastRange = Range(dest);
            SeasonalClimateRules.FillMonthlyTemperatures(20f, 30f, false, false, 365, dest);
            float oceanRange = Range(dest);
            Check(inlandRange > coastRange && coastRange > oceanRange, "北纬 30° 气温年较差：内陆 > 海岸 > 海洋");
            Near(inlandRange, 2f * (1.5f + 18f * 30f / 90f) * 1.15f * MathF.Cos(MathF.PI * 0.0417f), 0.15f,
                "内陆年较差量级");

            SeasonalClimateRules.FillMonthlyTemperatures(15f, 45f, true, false, 365, dest);
            Check(dest[6] - 15f > 5f && dest[0] - 15f < -5f, "北纬 45° 内陆 7 月偏暖、1 月偏冷");
            SeasonalClimateRules.FillMonthlyTemperatures(15f, -45f, true, false, 365, dest);
            Check(dest[6] - 15f < -5f && dest[0] - 15f > 5f, "南纬 45° 内陆 7 月偏冷、1 月偏暖");

            SeasonalClimateRules.FillMonthlyTemperatures(20f, 30f, true, false, 360, dest);
            Check(AllFinite(dest), "360 日历法有限");
            Near(20f, Mean(dest), 0.01f, "360 日历法年均守恒");

            float[] copy = SeasonalClimateRules.MonthlyTemperatures(20f, 30f, true, false, 365);
            Check(copy.Length == 12 && AllFinite(copy), "MonthlyTemperatures 返回 12 个有限值");
            float[] dest2 = new float[12];
            SeasonalClimateRules.FillMonthlyTemperatures(20f, 30f, true, false, 365, dest2);
            for (int m = 0; m < 12; m++) Near(copy[m], dest2[m], 1e-5f, "MonthlyTemperatures 与 Fill 一致 " + m);

            var nullDest = (float[])null;
            ThrowsArgumentException(() => SeasonalClimateRules.FillMonthlyTemperatures(20f, 30f, true, false, 365, nullDest),
                "FillMonthlyTemperatures 空 dest 应抛 ArgumentException");
            ThrowsArgumentException(() => SeasonalClimateRules.FillMonthlyTemperatures(20f, 30f, true, false, 365, new float[11]),
                "FillMonthlyTemperatures 长度不足应抛 ArgumentException");
        }

        private static void ValidatePrecipitation()
        {
            float[] dest = new float[12];
            float[] annuals = { 0f, 50f, 400f, 1200f, 3000f };
            float[] lats = { 0f, 8f, 18f, 30f, 50f, 70f, -18f, -30f, -50f, -70f };
            bool[] landStates = { true, false };
            bool[] coastStates = { true, false };
            int combos = 0;
            foreach (float annual in annuals)
                foreach (float lat in lats)
                    foreach (bool land in landStates)
                        foreach (bool coast in coastStates)
                        {
                            if (!land && coast) continue;
                            SeasonalClimateRules.FillMonthlyPrecipitation(annual, lat, land, coast, dest);
                            Check(AllFinite(dest), "月降水有限 " + combos);
                            float sum = Sum(dest);
                            Near(annual, sum, Math.Max(0.05f, Math.Abs(annual) * 0.0005f), "月降水总和=年降水 " + combos);
                            for (int m = 0; m < 12; m++) Check(dest[m] >= 0f, "月降水非负 " + combos);
                            combos++;
                        }
            Check(combos == 5 * 10 * 3, "月降水组合覆盖 150 组");

            SeasonalClimateRules.FillMonthlyPrecipitation(0f, 30f, true, false, dest);
            for (int m = 0; m < 12; m++) Check(dest[m] == 0f, "年降水 0 各月为 0");
            SeasonalClimateRules.FillMonthlyPrecipitation(-100f, 30f, true, false, dest);
            for (int m = 0; m < 12; m++) Check(dest[m] == 0f, "负年降水按 0 处理");

            SeasonalClimateRules.FillMonthlyPrecipitation(1200f, 18f, true, false, dest);
            Check(dest[6] > dest[0] * 2f, "北纬 18° 热带季风 7 月降水远大于 1 月");
            SeasonalClimateRules.FillMonthlyPrecipitation(1200f, -18f, true, false, dest);
            Check(dest[6] < dest[0] / 2f, "南纬 18° 热带季风 7 月降水远小于 1 月");

            SeasonalClimateRules.FillMonthlyPrecipitation(800f, 30f, true, true, dest);
            Check(dest[0] > dest[6] * 1.5f, "北纬 30° 地中海岸冬雨大于夏雨");
            SeasonalClimateRules.FillMonthlyPrecipitation(800f, -30f, true, true, dest);
            Check(dest[6] > dest[0] * 1.5f, "南纬 30° 地中海岸 7 月冬雨大于 1 月");

            SeasonalClimateRules.FillMonthlyPrecipitation(800f, 50f, true, false, dest);
            Check(dest[6] > dest[0] * 1.2f, "北纬 50° 内陆对流夏雨大于冬雨");
            SeasonalClimateRules.FillMonthlyPrecipitation(800f, 80f, true, false, dest);
            float ratio = Range(dest) / Mean(dest);
            Check(ratio > 0.15f && ratio < 0.35f, "北纬 80° 降水分配近均匀（振幅 0.12）");

            float[] copy = SeasonalClimateRules.MonthlyPrecipitation(900f, 35f, true, false);
            float[] dest2 = new float[12];
            SeasonalClimateRules.FillMonthlyPrecipitation(900f, 35f, true, false, dest2);
            for (int m = 0; m < 12; m++) Near(copy[m], dest2[m], 1e-5f, "MonthlyPrecipitation 与 Fill 一致 " + m);

            ThrowsArgumentException(() => SeasonalClimateRules.FillMonthlyPrecipitation(900f, 35f, true, false, new float[5]),
                "FillMonthlyPrecipitation 长度不足应抛 ArgumentException");
        }

        private static void ValidateGrowingSeason()
        {
            Check(SeasonalClimateRules.GrowingSeasonDays(Const(20f), 365) == 365f, "全年 20℃ 生长季 365 天");
            Check(SeasonalClimateRules.GrowingSeasonDays(Const(5f), 365) == 365f, "恰 5℃ 计入生长季");
            Check(SeasonalClimateRules.GrowingSeasonDays(Const(4.99f), 365) == 0f, "4.99℃ 不计入生长季");
            Check(SeasonalClimateRules.GrowingSeasonDays(Const(5f), 360) == 360f, "360 日历年生长季 360 天");
            Check(SeasonalClimateRules.GrowingSeasonDays(Const(15f), 365, 10f) == 365f, "自定义 10℃ 阈值");
            Check(SeasonalClimateRules.GrowingSeasonDays(Const(9.99f), 365, 10f) == 0f, "9.99℃ 不达 10℃ 阈值");

            float[] split = Const(0f);
            split[0] = 10f;
            split[6] = 10f;
            Check(SeasonalClimateRules.GrowingSeasonDays(split, 365) == 61f, "365 天余数优先给前 5 个月：月0(31)+月6(30)=61");
            Check(SeasonalClimateRules.GrowingSeasonDays(split, 360) == 60f, "360 天整除：月0(30)+月6(30)=60");

            float[] firstFive = Const(0f);
            for (int m = 0; m < 5; m++) firstFive[m] = 8f;
            Check(SeasonalClimateRules.GrowingSeasonDays(firstFive, 365) == 155f, "前 5 个月生长季 = 5×31 = 155");
            float[] lastOnly = Const(0f);
            lastOnly[11] = 8f;
            Check(SeasonalClimateRules.GrowingSeasonDays(lastOnly, 365) == 30f, "仅第 12 月生长季 = 30 天");

            Check(SeasonalClimateRules.GrowingSeasonDays(Const(20f), 5) == 12f, "daysPerYear<12 按 12 下限");
            Check(SeasonalClimateRules.GrowingSeasonDays(null, 365) == 0f, "空数组生长季 0");
            Check(SeasonalClimateRules.GrowingSeasonDays(new float[11], 365) == 0f, "短数组生长季 0");
        }

        private static void ValidateWarmMonths()
        {
            Check(SeasonalClimateRules.WarmMonthCount(Const(10.01f)) == 12, "10.01℃ 12 个暖月");
            Check(SeasonalClimateRules.WarmMonthCount(Const(10f)) == 0, "严格大于 10℃：恰 10℃ 不计");
            Check(SeasonalClimateRules.WarmMonthCount(new float[12]) == 0, "0℃ 无暖月");
            float[] five = Const(0f);
            five[0] = 11f; five[2] = 12f; five[4] = 15f; five[6] = 20f; five[8] = 13f;
            Check(SeasonalClimateRules.WarmMonthCount(five) == 5, "5 个 >10℃ 月份");
            Check(SeasonalClimateRules.WarmMonthCount(null) == 0, "空数组暖月 0");
            Check(SeasonalClimateRules.WarmMonthCount(new float[3]) == 0, "短数组暖月 0");
        }

        private static void ValidateAridity()
        {
            Near(0f, SeasonalClimateRules.AridityIndex(0f, -5f), 1e-6f, "负温无降水 AI=0");
            Near(10f, SeasonalClimateRules.AridityIndex(100f, -5f), 1e-6f, "负温有降水 AI=10 上限");
            Near(10f, SeasonalClimateRules.AridityIndex(50f, 0f), 1e-6f, "0℃ PET=0 有降水 AI=10");
            Near(0f, SeasonalClimateRules.AridityIndex(0f, 10f), 1e-6f, "10℃ 无降水 AI=0");
            Near(1f, SeasonalClimateRules.AridityIndex(500f, 10f), 1e-6f, "10℃ 500mm AI=1");
            Near(0.5f, SeasonalClimateRules.AridityIndex(750f, 30f), 1e-6f, "30℃ 750mm AI=0.5");
            Near(1f, SeasonalClimateRules.AridityIndex(1500f, 40f), 1e-6f, ">30℃ 按 30℃ PET=1500 上限");
            Near(0f, SeasonalClimateRules.AridityIndex(0f, 30f), 1e-6f, "30℃ 无降水 AI=0");
            Near(0f, SeasonalClimateRules.AridityIndex(-200f, 20f), 1e-6f, "负降水按 0 处理");
            Near(0.25f, SeasonalClimateRules.AridityIndex(250f, 20f), 1e-6f, "20℃ 250mm AI=0.25");

            Check(SeasonalClimateRules.ClassifyAridity(0f) == GameEnums.AridityZone.HyperArid, "AI 0 极旱");
            Check(SeasonalClimateRules.ClassifyAridity(0.0499f) == GameEnums.AridityZone.HyperArid, "AI 0.0499 极旱");
            Check(SeasonalClimateRules.ClassifyAridity(0.05f) == GameEnums.AridityZone.Arid, "AI 0.05 干旱");
            Check(SeasonalClimateRules.ClassifyAridity(0.1999f) == GameEnums.AridityZone.Arid, "AI 0.1999 干旱");
            Check(SeasonalClimateRules.ClassifyAridity(0.20f) == GameEnums.AridityZone.SemiArid, "AI 0.20 半干旱");
            Check(SeasonalClimateRules.ClassifyAridity(0.4999f) == GameEnums.AridityZone.SemiArid, "AI 0.4999 半干旱");
            Check(SeasonalClimateRules.ClassifyAridity(0.50f) == GameEnums.AridityZone.DrySubhumid, "AI 0.50 半湿润干旱");
            Check(SeasonalClimateRules.ClassifyAridity(0.6499f) == GameEnums.AridityZone.DrySubhumid, "AI 0.6499 半湿润干旱");
            Check(SeasonalClimateRules.ClassifyAridity(0.65f) == GameEnums.AridityZone.Humid, "AI 0.65 湿润");
            Check(SeasonalClimateRules.ClassifyAridity(2.5f) == GameEnums.AridityZone.Humid, "AI 2.5 湿润");
            float[] zoneSamples = { 0.03f, 0.10f, 0.30f, 0.55f, 0.80f };
            for (int i = 0; i < zoneSamples.Length; i++)
                Check((int)SeasonalClimateRules.ClassifyAridity(zoneSamples[i]) == i, "干旱分级单调 " + i);
        }

        private static void ValidateKoppenAllClasses()
        {
            float[] tTropical = Const(26f);
            float[] pAf = Const(200f);
            CheckKoppen("Af", tTropical, pAf, 5f, "Af 热带雨林");

            float[] pAm = Const(250f);
            pAm[0] = 30f;
            CheckKoppen("Am", tTropical, pAm, 5f, "Am 热带季风");

            CheckKoppen("Aw", tTropical, Pattern(200f, 5f), 10f, "Aw 热带干冬");
            CheckKoppen("As", tTropical, Pattern(5f, 200f), 10f, "As 热带干夏");

            CheckKoppen("BWh", Const(30f), UniformPrecip(10f), 25f, "BWh 热带沙漠");
            CheckKoppen("BWk", Const(15f), UniformPrecip(10f), 35f, "BWk 寒沙漠");
            CheckKoppen("BSh", Const(20f), UniformPrecip(30f), 20f, "BSh 热带半干旱");
            CheckKoppen("BSk", Const(12f), UniformPrecip(25f), 40f, "BSk 寒半干旱");

            float[] hotTemps = { 5, 7, 12, 18, 23, 27, 28, 27, 23, 17, 11, 6 };
            float[] warmTemps = { 5, 6, 9, 13, 16, 19, 21, 20, 17, 12, 8, 6 };
            float[] coolTemps = { 3, 4, 5, 7, 9, 11, 13, 12, 9, 7, 5, 4 };
            float[] warmLongTemps = { 6, 7, 9, 12, 15, 18, 20, 19, 16, 12, 9, 7 };

            CheckKoppen("Csa", hotTemps, Pattern(10f, 100f), 35f, "Csa 地中海热夏");
            CheckKoppen("Csb", warmLongTemps, Pattern(10f, 100f), 35f, "Csb 地中海暖夏");
            CheckKoppen("Csc", coolTemps, Pattern(10f, 100f), 35f, "Csc 地中海凉夏");

            CheckKoppen("Cwa", hotTemps, Pattern(120f, 10f), 30f, "Cwa 温带干冬热夏");
            CheckKoppen("Cwb", warmTemps, Pattern(120f, 10f), 30f, "Cwb 温带干冬暖夏");
            CheckKoppen("Cwc", coolTemps, Pattern(120f, 10f), 30f, "Cwc 温带干冬凉夏");

            CheckKoppen("Cfa", hotTemps, UniformPrecip(80f), 30f, "Cfa 湿润副热带热夏");
            CheckKoppen("Cfb", warmLongTemps, UniformPrecip(80f), 40f, "Cfb 海洋性暖夏");
            CheckKoppen("Cfc", coolTemps, UniformPrecip(80f), 50f, "Cfc 海洋性凉夏");

            float[] coldHotTemps = { -5, -3, 2, 9, 15, 20, 24, 23, 18, 11, 4, -2 };
            float[] coldWarmTemps = { -4, -2, 3, 8, 13, 17, 20, 19, 15, 9, 3, -2 };
            float[] coldCoolTemps = { -6, -4, 0, 5, 8, 11, 13, 12, 9, 5, 0, -4 };
            float[] coldSevereTemps = { -45, -40, -30, -15, -2, 7, 12, 10, 3, -8, -20, -35 };

            CheckKoppen("Dsa", coldHotTemps, Pattern(5f, 100f), 45f, "Dsa 大陆干夏热夏");
            CheckKoppen("Dsb", coldWarmTemps, Pattern(5f, 100f), 45f, "Dsb 大陆干夏暖夏");
            CheckKoppen("Dsc", coldCoolTemps, Pattern(5f, 100f), 50f, "Dsc 大陆干夏凉夏");
            CheckKoppen("Dsd", coldSevereTemps, Pattern(5f, 100f), 65f, "Dsd 大陆干夏极寒冬");

            CheckKoppen("Dwa", coldHotTemps, Pattern(120f, 10f), 40f, "Dwa 大陆干冬热夏");
            CheckKoppen("Dwb", coldWarmTemps, Pattern(120f, 10f), 45f, "Dwb 大陆干冬暖夏");
            CheckKoppen("Dwc", coldCoolTemps, Pattern(120f, 10f), 55f, "Dwc 大陆干冬凉夏");
            CheckKoppen("Dwd", coldSevereTemps, Pattern(120f, 10f), 65f, "Dwd 大陆干冬极寒冬");

            CheckKoppen("Dfa", coldHotTemps, UniformPrecip(80f), 45f, "Dfa 湿润大陆热夏");
            CheckKoppen("Dfb", coldWarmTemps, UniformPrecip(80f), 50f, "Dfb 湿润大陆暖夏");
            CheckKoppen("Dfc", coldCoolTemps, UniformPrecip(80f), 55f, "Dfc 湿润大陆凉夏");
            CheckKoppen("Dfd", coldSevereTemps, UniformPrecip(80f), 65f, "Dfd 湿润大陆极寒冬");

            float[] etTemps = { -10, -8, -5, 0, 3, 7, 9, 8, 5, 1, -3, -8 };
            CheckKoppen("ET", etTemps, UniformPrecip(30f), 70f, "ET 苔原");
            float[] efTemps = { -30, -32, -28, -20, -12, -5, -2, -3, -8, -15, -22, -28 };
            CheckKoppen("EF", efTemps, UniformPrecip(30f), 80f, "EF 冰原");
        }

        private static void ValidateKoppenBoundaries()
        {
            // 1) C/D 界线：最冷月恰 0℃ → D（Beck 2018），>0℃ → C。
            float[] boundary = { 0, 2, 4, 6, 8, 10, 12, 11, 8, 5, 2, 0 };
            CheckKoppen("Dfc", boundary, UniformPrecip(80f), 50f, "最冷月 0℃ 归 D");
            float[] boundaryWarm = new float[12];
            for (int i = 0; i < 12; i++) boundaryWarm[i] = boundary[i] + 0.1f;
            CheckKoppen("Cfc", boundaryWarm, UniformPrecip(80f), 50f, "最冷月 0.1℃ 归 C");

            // 2) B 的 MAT=18℃ 热/寒边界（MAT 恰 18 → BSh；17.9 → BSk）。
            CheckKoppen("BSh", Const(18f), UniformPrecip(30f), 20f, "MAT=18℃ 半干旱热型");
            CheckKoppen("BSk", Const(17.9f), UniformPrecip(30f), 30f, "MAT=17.9℃ 半干旱寒型");

            // 3) E 的 0℃ 界线：最热月恰 0℃ 归 EF。
            float[] zeroHot = Const(-20f);
            zeroHot[6] = 0f;
            CheckKoppen("EF", zeroHot, UniformPrecip(10f), 85f, "最热月 0℃ 归 EF");
            zeroHot[6] = 0.1f;
            CheckKoppen("ET", zeroHot, UniformPrecip(10f), 85f, "最热月 0.1℃ 归 ET");

            // 4) A 的 Af/Am 界线：最干月恰 60mm 归 Af。
            float[] tTropical = Const(26f);
            float[] afBoundary = Pattern(200f, 60f);
            CheckKoppen("Af", tTropical, afBoundary, 5f, "最干月 60mm 归 Af");
            float[] amBelow = Pattern(200f, 59f);
            CheckKoppen("Am", tTropical, amBelow, 5f, "最干月 59mm 且 ≥100-P/25 归 Am");

            // 5) 南半球季节翻转：南半球夏季（10–3 月）湿、冬季（4–9 月）干 → Aw；反向 → As。
            CheckKoppen("Aw", tTropical, PatternSouth(200f, 5f), -10f, "南半球热带干冬 Aw");
            CheckKoppen("As", tTropical, PatternSouth(5f, 200f), -10f, "南半球热带干夏 As");

            // 6) 半球对称性：同一组结构镜像后分类主字母应一致。
            float[] nTemps = { 5, 7, 12, 18, 23, 27, 28, 27, 23, 17, 11, 6 };
            float[] sTemps = new float[12];
            for (int i = 0; i < 12; i++) sTemps[i] = nTemps[(i + 6) % 12];
            float[] nPrecip = Pattern(10f, 100f);
            float[] sPrecip = new float[12];
            for (int i = 0; i < 12; i++) sPrecip[i] = nPrecip[(i + 6) % 12];
            CheckKoppen("Csa", nTemps, nPrecip, 35f, "北半球 Csa");
            CheckKoppen("Csa", sTemps, sPrecip, -35f, "南半球镜像 Csa");

            // 7) 异常输入：null/短数组返回 EF；负降水按 0 处理。
            Check(SeasonalClimateRules.ClassifyKoppen(null, null, 0f) == GameEnums.KoppenClimate.EF, "null 输入回退 EF");
            Check(SeasonalClimateRules.ClassifyKoppen(new float[5], new float[5], 0f) == GameEnums.KoppenClimate.EF, "短数组回退 EF");
            float[] zeroPrecip = UniformPrecip(0f);
            Check(SeasonalClimateRules.ClassifyKoppen(Const(26f), zeroPrecip, 0f) == GameEnums.KoppenClimate.BWh,
                "热带零降水归 BWh（B 先于 A）");
            float[] negPrecip = UniformPrecip(-100f);
            Check(SeasonalClimateRules.ClassifyKoppen(Const(26f), negPrecip, 0f) == GameEnums.KoppenClimate.BWh,
                "负降水按 0 归 BWh");
        }

        private static void ValidateTileDefaults()
        {
            TileData t = default;
            Check(t.seasonalPrecipMm == 0f && t.seasonalAridityIndex == 0f && t.aridityIndex == 0f &&
                  t.growingSeasonDays == 0f && !t.seasonalClimateInitialized, "TileData 默认值中性");
            Check((int)t.koppenClimate == 0, "TileData Köppen 默认枚举 0（初始化前由 seasonalClimateInitialized 区分）");
        }

        private static void ValidateSourceWiring()
        {
            string sim = ReadSource("MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Climate/PlanetClimateSimulator.cs");
            Check(sim.Contains("_monthlyTempBuffer = new float[SeasonalClimateRules.Months]"), "模拟器复用 12 月温度缓冲");
            Check(sim.Contains("_monthlyPrecipBuffer = new float[SeasonalClimateRules.Months]"), "模拟器复用 12 月降水缓冲");
            int scratchAlloc = CountOccurrences(sim, "new float[SeasonalClimateRules.Months]");
            Check(scratchAlloc == 2, "季节缓冲只分配 2 个（月度 12 元素），不按地块分配，实际 " + scratchAlloc);
            Check(sim.Contains("ApplySeasonalClimate(i);"), "换季循环调用 ApplySeasonalClimate");
            Check(sim.Contains("BuildSeasonalClimatology(ref tile, index, ResolveDaysPerYear());"), "年度与懒初始化共用画像构建");
            int buildCalls = CountOccurrences(sim, "BuildSeasonalClimatology(ref tile, index");
            Check(buildCalls == 2, "BuildSeasonalClimatology 两处调用（年度/换季旧档懒补齐），实际 " + buildCalls);
            Check(sim.Contains("SeasonalClimateRules.FillMonthlyTemperatures("), "接入 FillMonthlyTemperatures");
            Check(sim.Contains("SeasonalClimateRules.FillMonthlyPrecipitation("), "接入 FillMonthlyPrecipitation");
            Check(sim.Contains("SeasonalClimateRules.GrowingSeasonDays("), "接入 GrowingSeasonDays");
            Check(sim.Contains("SeasonalClimateRules.AridityIndex("), "接入 AridityIndex");
            Check(sim.Contains("SeasonalClimateRules.ClassifyKoppen("), "接入 ClassifyKoppen");
            Check(sim.Contains("tile.growingSeasonDays ="), "写入 growingSeasonDays");
            Check(sim.Contains("tile.aridityIndex ="), "写入 aridityIndex");
            Check(sim.Contains("tile.koppenClimate ="), "写入 koppenClimate");
            Check(sim.Contains("tile.seasonalPrecipMm = _circulation.Precipitation[index];"), "当季降水写入 seasonalPrecipMm");
            Check(sim.Contains("tile.seasonalAridityIndex = SeasonalClimateRules.AridityIndex(tile.seasonalPrecipMm, tile.currentTemp);"),
                "当季干旱指数用当季降水与 currentTemp");
            Check(sim.Contains("if (!tile.seasonalClimateInitialized)"), "旧档懒初始化判断");
            Check(sim.Contains("tile.seasonalClimateInitialized = true;"), "画像完成置位");
            Check(!sim.Contains("tile.annualPrecipMm = SeasonalClimateRules"), "季节规则不改写 annualPrecipMm 基准");

            string tile = ReadSource("MyriadCreation/Assets/Scripts/Core/MyriadCreation.Core.Data/TileData.cs");
            foreach (string token in new[] { "seasonalPrecipMm", "seasonalAridityIndex", "aridityIndex", "growingSeasonDays",
                "koppenClimate", "seasonalClimateInitialized" })
                Check(tile.Contains("public ") && tile.Contains(token), "TileData 声明字段: " + token);

            string enums = ReadSource("MyriadCreation/Assets/Scripts/Core/MyriadCreation.Core.Enums/GameEnums.cs");
            Check(enums.Contains("public enum KoppenClimate"), "GameEnums 声明 KoppenClimate");
            Check(enums.Contains("public enum AridityZone"), "GameEnums 声明 AridityZone");

            string meta = ReadSource("MyriadCreation/Assets/Scripts/Core/MyriadCreation.Core.Data/SeasonalClimateRules.cs.meta");
            Check(meta.Contains("d265a1b2c3d44e5f8a9b0c1d2e3f4a01"), "SeasonalClimateRules.cs.meta guid 正确");
        }

        private static int CountOccurrences(string text, string token)
        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(token, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += token.Length;
            }
            return count;
        }

        private static int Main(string[] args)
        {
            _root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
            if (string.IsNullOrEmpty(_root)) _root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
            Check(Directory.Exists(Path.Combine(_root, "MyriadCreation")), "PROJECT_ROOT 指向仓库根目录");

            ValidateEnumsAndFields();
            ValidateConstants();
            ValidateTileDefaults();
            ValidateTemperature();
            ValidatePrecipitation();
            ValidateGrowingSeason();
            ValidateWarmMonths();
            ValidateAridity();
            ValidateKoppenAllClasses();
            ValidateKoppenBoundaries();
            ValidateSourceWiring();

            Console.WriteLine("SEASONAL_CLIMATE_CHECK_OK assertions=" + _assertions);
            return 0;
        }
    }
}
