using System;
using System.Globalization;

namespace MyriadCreation.Core.Contracts.Console
{
    /// <summary>
    /// 传给命令处理器的只读调用信息。参数在构造时固定，处理器不得改写。
    /// </summary>
    public sealed class ConsoleCall
    {
        public string RawInput { get; private set; }
        public string Name { get; private set; }
        public string[] Args { get; private set; }
        public string RawArgs { get; private set; }
        public ConsoleExecutionContext Context { get; private set; }

        public ConsoleCall(string rawInput, string name, string[] args, string rawArgs, ConsoleExecutionContext context)
        {
            RawInput = rawInput ?? string.Empty;
            Name = name ?? string.Empty;
            if (args == null)
            {
                Args = new string[0];
            }
            else
            {
                Args = (string[])args.Clone();
            }
            RawArgs = rawArgs ?? string.Empty;
            Context = context;
        }

        public int ArgCount
        {
            get { return Args.Length; }
        }

        public string Arg(int index)
        {
            return index >= 0 && index < Args.Length ? Args[index] : string.Empty;
        }

        public bool TryGetInt(int index, out int value)
        {
            value = 0;
            if (index < 0 || index >= Args.Length)
            {
                return false;
            }
            return int.TryParse(Args[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        public bool TryGetFloat(int index, out float value)
        {
            value = 0f;
            if (index < 0 || index >= Args.Length)
            {
                return false;
            }
            return float.TryParse(Args[index], NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
    }
}
