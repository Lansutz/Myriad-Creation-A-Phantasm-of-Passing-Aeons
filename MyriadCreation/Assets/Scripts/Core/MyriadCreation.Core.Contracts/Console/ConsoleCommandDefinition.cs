using System;
using System.Collections.Generic;

namespace MyriadCreation.Core.Contracts.Console
{
    /// <summary>
    /// 一条控制台命令的元数据与处理器。由 App/Simulation 层注册，核心只负责解析、校验与分派。
    /// 命令名/别名允许字母开头，后续可含字母、数字、下划线、连字符与点（命名空间风格）。
    /// </summary>
    public sealed class ConsoleCommandDefinition
    {
        public string Name { get; set; }
        public string[] Aliases { get; set; }
        public string Usage { get; set; }
        public string Summary { get; set; }
        public string Category { get; set; }
        public ConsoleCommandFlags Flags { get; set; }
        public int MinArgs { get; set; }
        /// <summary>最大参数数；-1 表示不限制。</summary>
        public int MaxArgs { get; set; } = -1;
        public Func<ConsoleCall, ConsoleCommandResult> Handler { get; set; }
        /// <summary>可选参数补全器：参数为当前调用与正在补全的参数下标（0 起）。</summary>
        public Func<ConsoleCall, int, IReadOnlyList<string>> ArgumentSuggestions { get; set; }
    }
}
