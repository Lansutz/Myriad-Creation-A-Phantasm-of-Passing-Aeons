using System;

namespace MyriadCreation.Core.Contracts.Console
{
    /// <summary>
    /// 控制台命令的权限与可见性标记。控制台只做命令分派，不执行任意脚本代码。
    /// </summary>
    [Flags]
    public enum ConsoleCommandFlags
    {
        None = 0,
        /// <summary>执行时要求当前会话已加载世界。</summary>
        RequiresWorld = 1,
        /// <summary>执行时要求当前世界/开局设置允许作弊命令。</summary>
        RequiresCheats = 2,
        /// <summary>执行时要求开发者模式；普通玩家界面不开放。</summary>
        RequiresDeveloper = 4,
        /// <summary>默认不出现在 commands 列表，但仍可通过 help 查询与执行。</summary>
        Hidden = 8
    }
}
