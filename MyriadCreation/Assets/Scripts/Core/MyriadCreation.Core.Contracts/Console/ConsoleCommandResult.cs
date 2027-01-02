namespace MyriadCreation.Core.Contracts.Console
{
    /// <summary>
    /// 控制台命令结果。Output 为面向玩家/开发者的文本；Code 为稳定的机器码。
    /// </summary>
    public sealed class ConsoleCommandResult
    {
        public bool Success { get; private set; }
        public bool IsEmpty { get; private set; }
        public string Code { get; private set; }
        public string Output { get; private set; }
        public bool ClearOutput { get; private set; }
        public bool CloseConsole { get; private set; }

        private ConsoleCommandResult(bool success, bool isEmpty, string code, string output, bool clearOutput, bool closeConsole)
        {
            Success = success;
            IsEmpty = isEmpty;
            Code = code ?? string.Empty;
            Output = output ?? string.Empty;
            ClearOutput = clearOutput;
            CloseConsole = closeConsole;
        }

        public static ConsoleCommandResult Ok(string output = "")
        {
            return new ConsoleCommandResult(true, false, "ok", output, false, false);
        }

        public static ConsoleCommandResult Empty()
        {
            return new ConsoleCommandResult(true, true, "empty", string.Empty, false, false);
        }

        public static ConsoleCommandResult Fail(string code, string message = null)
        {
            string normalizedCode = string.IsNullOrEmpty(code) ? "error" : code;
            string text = string.IsNullOrEmpty(message) ? normalizedCode : message;
            return new ConsoleCommandResult(false, false, normalizedCode, text, false, false);
        }

        public ConsoleCommandResult WithClearOutput()
        {
            return new ConsoleCommandResult(Success, IsEmpty, Code, Output, true, CloseConsole);
        }

        public ConsoleCommandResult WithCloseConsole()
        {
            return new ConsoleCommandResult(Success, IsEmpty, Code, Output, ClearOutput, true);
        }
    }
}
