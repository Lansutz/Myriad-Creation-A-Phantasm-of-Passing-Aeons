using System;
using System.Collections.Generic;
using System.Text;

namespace MyriadCreation.Core.Contracts.Console
{
    /// <summary>
    /// 控制台会话：组合分派器、输入历史与输出记录，并注册 history/clear/exit 等会话内元命令。
    /// 不依赖 Unity；UI 只需把输入文本交给 Execute 并渲染 Transcript。
    /// </summary>
    public sealed class ConsoleSession
    {
        private readonly List<ConsoleTranscriptEntry> _transcript = new List<ConsoleTranscriptEntry>();

        public ConsoleCommandRegistry Registry { get; private set; }
        public ConsoleCommandDispatcher Dispatcher { get; private set; }
        public ConsoleHistory History { get; private set; }
        public int TranscriptCapacity { get; private set; }
        public ConsoleCommandResult LastResult { get; private set; }

        public ConsoleSession(ConsoleCommandRegistry registry, string appVersion = "2.0",
            int historyCapacity = 100, int transcriptCapacity = 200)
        {
            if (registry == null)
            {
                throw new ArgumentNullException("registry");
            }
            if (transcriptCapacity < 1)
            {
                throw new ArgumentOutOfRangeException("transcriptCapacity");
            }
            Registry = registry;
            Dispatcher = new ConsoleCommandDispatcher(registry);
            History = new ConsoleHistory(historyCapacity);
            TranscriptCapacity = transcriptCapacity;
            ConsoleBuiltInCommands.Register(registry, appVersion);
            RegisterSessionCommands();
        }

        public IReadOnlyList<ConsoleTranscriptEntry> Transcript
        {
            get { return _transcript.AsReadOnly(); }
        }

        public ConsoleCommandResult Execute(string input, ConsoleExecutionContext context)
        {
            ConsoleCommandResult result = Dispatcher.Execute(input, context);
            LastResult = result;
            if (result.IsEmpty)
            {
                return result;
            }

            History.Add(input);
            if (result.ClearOutput)
            {
                _transcript.Clear();
                if (result.Output.Length > 0)
                {
                    AppendTranscript(input, result);
                }
                return result;
            }

            AppendTranscript(input, result);
            return result;
        }

        public IReadOnlyList<string> GetCompletions(string input, int maxResults = 20)
        {
            return Dispatcher.GetCompletions(input, maxResults);
        }

        public void ClearTranscript()
        {
            _transcript.Clear();
        }

        private void AppendTranscript(string input, ConsoleCommandResult result)
        {
            if (_transcript.Count >= TranscriptCapacity)
            {
                _transcript.RemoveAt(0);
            }
            _transcript.Add(new ConsoleTranscriptEntry(input, result.Output, result.Code, result.Success));
        }

        private void RegisterSessionCommands()
        {
            RegisterIfMissing(new ConsoleCommandDefinition
            {
                Name = "clear",
                Usage = "clear",
                Summary = "清空控制台当前输出记录。",
                Category = "基础",
                MinArgs = 0,
                MaxArgs = 0,
                Handler = delegate(ConsoleCall call)
                {
                    return ConsoleCommandResult.Ok(string.Empty).WithClearOutput();
                }
            });

            RegisterIfMissing(new ConsoleCommandDefinition
            {
                Name = "history",
                Usage = "history [条数]",
                Summary = "显示最近执行过的命令。",
                Category = "基础",
                MinArgs = 0,
                MaxArgs = 1,
                Handler = delegate(ConsoleCall call)
                {
                    int requested = 20;
                    if (call.ArgCount == 1)
                    {
                        if (!call.TryGetInt(0, out requested) || requested <= 0)
                        {
                            return ConsoleCommandResult.Fail("invalid_arguments", "用法：" + "history [条数]，条数必须为正整数。");
                        }
                    }
                    IReadOnlyList<string> entries = History.Entries;
                    if (entries.Count == 0)
                    {
                        return ConsoleCommandResult.Ok("（无历史命令）");
                    }
                    int take = Math.Min(requested, entries.Count);
                    int start = entries.Count - take + 1;
                    var builder = new StringBuilder();
                    for (int i = entries.Count - take; i < entries.Count; i++)
                    {
                        if (builder.Length > 0)
                        {
                            builder.Append('\n');
                        }
                        builder.Append(start + (i - (entries.Count - take))).Append(". ").Append(entries[i]);
                    }
                    return ConsoleCommandResult.Ok(builder.ToString());
                }
            });

            RegisterIfMissing(new ConsoleCommandDefinition
            {
                Name = "exit",
                Aliases = new[] { "close" },
                Usage = "exit",
                Summary = "关闭控制台窗口（不退出游戏）。",
                Category = "基础",
                MinArgs = 0,
                MaxArgs = 0,
                Handler = delegate(ConsoleCall call)
                {
                    return ConsoleCommandResult.Ok(string.Empty).WithCloseConsole();
                }
            });
        }

        private void RegisterIfMissing(ConsoleCommandDefinition definition)
        {
            if (Registry.Resolve(definition.Name) != null)
            {
                return;
            }
            string error;
            if (!Registry.TryRegister(definition, out error))
            {
                throw new InvalidOperationException(error);
            }
        }
    }
}
