namespace MyriadCreation.Core.Contracts.Console
{
    /// <summary>控制台一次执行的输出记录；供 UI 回放/滚动显示。</summary>
    public sealed class ConsoleTranscriptEntry
    {
        public string Input { get; private set; }
        public string Output { get; private set; }
        public string Code { get; private set; }
        public bool Success { get; private set; }

        public ConsoleTranscriptEntry(string input, string output, string code, bool success)
        {
            Input = input ?? string.Empty;
            Output = output ?? string.Empty;
            Code = code ?? string.Empty;
            Success = success;
        }
    }
}
