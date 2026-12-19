using System;

namespace MyriadCreation.App.Settings
{
    /// <summary>自动存档现实时间档位；非法旧值回退默认 10 分钟。</summary>
    public static class AutoSaveIntervalPolicy
    {
        public const int DefaultMinutes = 10;
        public static readonly int[] AllowedMinutes = { 3, 5, 10, 20, 30 };

        public static int Clamp(int minutes)
        {
            return Array.IndexOf(AllowedMinutes, minutes) >= 0 ? minutes : DefaultMinutes;
        }

        public static int IndexOf(int minutes)
        {
            return Array.IndexOf(AllowedMinutes, Clamp(minutes));
        }
    }
}
