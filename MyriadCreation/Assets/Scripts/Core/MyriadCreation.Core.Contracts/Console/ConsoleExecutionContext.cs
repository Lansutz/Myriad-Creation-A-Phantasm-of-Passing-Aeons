namespace MyriadCreation.Core.Contracts.Console
{
    /// <summary>
    /// 一次控制台调用的执行上下文。由 App/UI 层按当前会话状态填充，核心只做权限判定。
    /// </summary>
    public struct ConsoleExecutionContext
    {
        public bool HasWorld;
        public bool IsDeveloper;
        public bool CheatsEnabled;

        public static ConsoleExecutionContext Create(bool hasWorld, bool isDeveloper, bool cheatsEnabled)
        {
            return new ConsoleExecutionContext
            {
                HasWorld = hasWorld,
                IsDeveloper = isDeveloper,
                CheatsEnabled = cheatsEnabled
            };
        }

        /// <summary>沙盒/调试默认上下文：有世界、开发者模式、允许作弊。</summary>
        public static ConsoleExecutionContext Sandbox(bool hasWorld = true)
        {
            return Create(hasWorld, true, true);
        }

        /// <summary>普通玩家上下文：只看只读/公开命令。</summary>
        public static ConsoleExecutionContext Player(bool hasWorld = true)
        {
            return Create(hasWorld, false, false);
        }
    }
}
