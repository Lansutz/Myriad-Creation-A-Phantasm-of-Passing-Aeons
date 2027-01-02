using System;
using System.Collections.Generic;

namespace MyriadCreation.Core.Contracts.Console
{
    /// <summary>
    /// 解析并分派控制台命令：校验权限/参数数，捕获处理器异常并转为稳定错误结果。
    /// 不依赖 Unity，不执行文件/网络/反射求值。
    /// </summary>
    public sealed class ConsoleCommandDispatcher
    {
        private readonly ConsoleCommandRegistry _registry;

        public ConsoleCommandDispatcher(ConsoleCommandRegistry registry)
        {
            if (registry == null)
            {
                throw new ArgumentNullException("registry");
            }
            _registry = registry;
        }

        public ConsoleCommandRegistry Registry
        {
            get { return _registry; }
        }

        public ConsoleCommandResult Execute(string input, ConsoleExecutionContext context)
        {
            ConsoleParseResult parsed = ConsoleTokenizer.Tokenize(input);
            if (!parsed.Success)
            {
                return ConsoleCommandResult.Fail(parsed.Code, parsed.Message);
            }
            if (parsed.IsEmpty)
            {
                return ConsoleCommandResult.Empty();
            }

            ConsoleCommandDefinition definition = _registry.Resolve(parsed.CommandName);
            if (definition == null)
            {
                string suggestion = FindClosestCommand(parsed.CommandName);
                string message = "未知命令 \"" + parsed.CommandName + "\"。输入 commands 查看命令列表。";
                if (!string.IsNullOrEmpty(suggestion))
                {
                    message += " 是否想输入 \"" + suggestion + "\"？";
                }
                return ConsoleCommandResult.Fail("unknown_command", message);
            }

            if ((definition.Flags & ConsoleCommandFlags.RequiresWorld) != 0 && !context.HasWorld)
            {
                return ConsoleCommandResult.Fail("no_world", "命令 \"" + definition.Name + "\" 需要先加载或生成一个世界。");
            }
            if ((definition.Flags & ConsoleCommandFlags.RequiresDeveloper) != 0 && !context.IsDeveloper)
            {
                return ConsoleCommandResult.Fail("permission_denied", "命令 \"" + definition.Name + "\" 仅在开发者模式下可用。");
            }
            if ((definition.Flags & ConsoleCommandFlags.RequiresCheats) != 0 && !context.CheatsEnabled)
            {
                return ConsoleCommandResult.Fail("cheats_disabled", "命令 \"" + definition.Name + "\" 需要开启作弊。");
            }

            int argCount = parsed.Args.Length;
            if (argCount < definition.MinArgs || (definition.MaxArgs >= 0 && argCount > definition.MaxArgs))
            {
                return ConsoleCommandResult.Fail("invalid_arguments", "参数数量不正确。用法：" + FormatUsage(definition));
            }

            var call = new ConsoleCall(parsed.RawInput, definition.Name, parsed.Args, parsed.RawArgs, context);
            ConsoleCommandResult result;
            try
            {
                result = definition.Handler(call);
            }
            catch (Exception ex)
            {
                return ConsoleCommandResult.Fail("handler_error", "命令 \"" + definition.Name + "\" 执行失败：" + ex.GetType().Name + ": " + ex.Message);
            }
            if (result == null)
            {
                return ConsoleCommandResult.Fail("handler_error", "命令 \"" + definition.Name + "\" 未返回结果。");
            }
            return result;
        }

        /// <summary>
        /// 返回当前输入行的补全候选（规范命令名或参数候选），大小写不敏感、去重、字典序排序。
        /// 第一词补全命令名；命令后补全由定义里的 ArgumentSuggestions 提供。
        /// </summary>
        public IReadOnlyList<string> GetCompletions(string input, int maxResults = 20)
        {
            if (maxResults <= 0 || string.IsNullOrEmpty(input))
            {
                return new string[0];
            }

            string trimmed = input.TrimStart();
            if (trimmed.Length == 0)
            {
                return new string[0];
            }

            bool endsWithWhitespace = char.IsWhiteSpace(input[input.Length - 1]);
            int firstWhitespace = FindFirstWhitespace(trimmed);

            if (firstWhitespace < 0)
            {
                return CompleteCommandName(trimmed, maxResults);
            }

            string commandToken = trimmed.Substring(0, firstWhitespace);
            ConsoleCommandDefinition definition = _registry.Resolve(commandToken);
            if (definition == null || definition.ArgumentSuggestions == null)
            {
                return new string[0];
            }

            ConsoleParseResult parsed = ConsoleTokenizer.Tokenize(input);
            if (!parsed.Success)
            {
                return new string[0];
            }

            int argIndex;
            string partial;
            if (endsWithWhitespace)
            {
                argIndex = parsed.Args.Length;
                partial = string.Empty;
            }
            else
            {
                if (parsed.Args.Length == 0)
                {
                    return new string[0];
                }
                argIndex = parsed.Args.Length - 1;
                partial = parsed.Args[argIndex];
            }

            var call = new ConsoleCall(parsed.RawInput, definition.Name, parsed.Args, parsed.RawArgs, default(ConsoleExecutionContext));
            IReadOnlyList<string> rawSuggestions = definition.ArgumentSuggestions(call, argIndex);
            if (rawSuggestions == null || rawSuggestions.Count == 0)
            {
                return new string[0];
            }

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var matches = new List<string>();
            for (int i = 0; i < rawSuggestions.Count; i++)
            {
                string candidate = rawSuggestions[i];
                if (string.IsNullOrEmpty(candidate) || !StartsWithIgnoreCase(candidate, partial))
                {
                    continue;
                }
                if (seen.Add(candidate))
                {
                    matches.Add(candidate);
                }
            }
            matches.Sort(StringComparer.OrdinalIgnoreCase);
            if (matches.Count > maxResults)
            {
                matches.RemoveRange(maxResults, matches.Count - maxResults);
            }
            return matches;
        }

        private IReadOnlyList<string> CompleteCommandName(string prefix, int maxResults)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var matches = new List<string>();
            IReadOnlyList<ConsoleCommandDefinition> all = _registry.GetAll();
            for (int i = 0; i < all.Count; i++)
            {
                ConsoleCommandDefinition definition = all[i];
                if (StartsWithIgnoreCase(definition.Name, prefix))
                {
                    if (seen.Add(definition.Name))
                    {
                        matches.Add(definition.Name);
                    }
                    continue;
                }
                if (definition.Aliases == null)
                {
                    continue;
                }
                for (int a = 0; a < definition.Aliases.Length; a++)
                {
                    if (StartsWithIgnoreCase(definition.Aliases[a], prefix) && seen.Add(definition.Name))
                    {
                        matches.Add(definition.Name);
                        break;
                    }
                }
            }
            matches.Sort(StringComparer.OrdinalIgnoreCase);
            if (matches.Count > maxResults)
            {
                matches.RemoveRange(maxResults, matches.Count - maxResults);
            }
            return matches;
        }

        private string FindClosestCommand(string input)
        {
            string best = string.Empty;
            int bestDistance = int.MaxValue;
            IReadOnlyList<ConsoleCommandDefinition> all = _registry.GetAll();
            for (int i = 0; i < all.Count; i++)
            {
                ConsoleCommandDefinition definition = all[i];
                int distance = EditDistance(input, definition.Name);
                if (definition.Aliases != null)
                {
                    for (int a = 0; a < definition.Aliases.Length; a++)
                    {
                        int aliasDistance = EditDistance(input, definition.Aliases[a]);
                        if (aliasDistance < distance)
                        {
                            distance = aliasDistance;
                        }
                    }
                }
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = definition.Name;
                }
            }
            int threshold = Math.Max(2, Math.Min(4, input.Length / 2));
            return bestDistance <= threshold ? best : string.Empty;
        }

        private static int EditDistance(string a, string b)
        {
            string left = a ?? string.Empty;
            string right = b ?? string.Empty;
            int n = left.Length;
            int m = right.Length;
            if (n == 0) return m;
            if (m == 0) return n;
            int[] previous = new int[m + 1];
            int[] current = new int[m + 1];
            for (int j = 0; j <= m; j++) previous[j] = j;
            for (int i = 1; i <= n; i++)
            {
                current[0] = i;
                char lc = char.ToLowerInvariant(left[i - 1]);
                for (int j = 1; j <= m; j++)
                {
                    int cost = lc == char.ToLowerInvariant(right[j - 1]) ? 0 : 1;
                    int deletion = previous[j] + 1;
                    int insertion = current[j - 1] + 1;
                    int substitution = previous[j - 1] + cost;
                    int min = deletion < insertion ? deletion : insertion;
                    current[j] = min < substitution ? min : substitution;
                }
                int[] swap = previous;
                previous = current;
                current = swap;
            }
            return previous[m];
        }

        private static string FormatUsage(ConsoleCommandDefinition definition)
        {
            if (!string.IsNullOrEmpty(definition.Usage))
            {
                return definition.Usage;
            }
            return definition.Name;
        }

        private static int FindFirstWhitespace(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsWhiteSpace(text[i]))
                {
                    return i;
                }
            }
            return -1;
        }

        private static bool StartsWithIgnoreCase(string value, string prefix)
        {
            return value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }
    }
}
