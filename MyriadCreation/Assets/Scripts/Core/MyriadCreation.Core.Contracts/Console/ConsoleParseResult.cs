namespace MyriadCreation.Core.Contracts.Console
{
    /// <summary>
    /// 控制台命令行分词结果：命令名、参数、保留原始参数文本。
    /// 语法只支持空白分隔与双引号分组（含 \" 与 \\ 转义），不是脚本语言。
    /// </summary>
    public sealed class ConsoleParseResult
    {
        public bool Success { get; internal set; }
        public bool IsEmpty { get; internal set; }
        public string Code { get; internal set; }
        public string Message { get; internal set; }
        public string RawInput { get; internal set; }
        public string CommandName { get; internal set; }
        public string[] Args { get; internal set; }
        public string RawArgs { get; internal set; }

        internal static ConsoleParseResult EmptyResult()
        {
            return new ConsoleParseResult
            {
                Success = true,
                IsEmpty = true,
                Code = "empty",
                Message = string.Empty,
                CommandName = string.Empty,
                Args = new string[0],
                RawArgs = string.Empty
            };
        }

        internal static ConsoleParseResult Error(string code, string message)
        {
            return new ConsoleParseResult
            {
                Success = false,
                IsEmpty = false,
                Code = code ?? "invalid_input",
                Message = message ?? string.Empty,
                CommandName = string.Empty,
                Args = new string[0],
                RawArgs = string.Empty
            };
        }
    }
}
