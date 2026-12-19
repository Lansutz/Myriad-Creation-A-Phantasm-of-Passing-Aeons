using MyriadCreation.App.Settings;

namespace MyriadCreation.App
{
    /// <summary>
    /// 自动存档计时器：只累计实际游戏进行中的现实时间；暂停/主菜单清空本轮计时。
    /// 设置档位变化时重新计时；单帧超长卡顿最多触发一次，不连续补写多个相同栏位。
    /// </summary>
    public sealed class AutoSaveScheduler
    {
        private float _elapsedSeconds;
        private int _intervalMinutes = AutoSaveIntervalPolicy.DefaultMinutes;

        public float ElapsedSeconds => _elapsedSeconds;

        public void Reset()
        {
            _elapsedSeconds = 0f;
        }

        public bool Advance(float unscaledDeltaSeconds, int intervalMinutes, bool canSave)
        {
            int clampedMinutes = AutoSaveIntervalPolicy.Clamp(intervalMinutes);
            if (clampedMinutes != _intervalMinutes)
            {
                _intervalMinutes = clampedMinutes;
                _elapsedSeconds = 0f;
            }

            if (!canSave)
            {
                _elapsedSeconds = 0f;
                return false;
            }
            if (float.IsNaN(unscaledDeltaSeconds) || float.IsInfinity(unscaledDeltaSeconds)
                || unscaledDeltaSeconds <= 0f)
            {
                return false;
            }

            _elapsedSeconds += unscaledDeltaSeconds;
            if (_elapsedSeconds < _intervalMinutes * 60f) return false;

            _elapsedSeconds = 0f;
            return true;
        }
    }
}
