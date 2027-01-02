using System.Collections.Generic;
using System.Text;

namespace MyriadCreation.Core.Contracts.Console
{
    /// <summary>
    /// 确定性控制台分词器：不依赖系统区域设置、不抛异常、不执行任何求值。
    /// 规则：
    /// - 空白分隔参数；双引号内保留空白，支持 \" 与 \\；引号可与未加引号片段拼接；
    /// - 单引号按字面字符处理；引号外反斜杠仅在转义 \" 或 \\ 时生效，其余按字面保留；
    /// - 空输入返回 IsEmpty；未闭合引号/超长/参数过多返回稳定错误码。
    /// </summary>
    public static class ConsoleTokenizer
    {
        public const int MaxInputLength = 2048;
        public const int MaxTokens = 64;

        private struct TokenSpan
        {
            public string Value;
            public int Start;
            public int End;
        }

        public static ConsoleParseResult Tokenize(string input)
        {
            if (string.IsNullOrEmpty(input) || IsAllWhitespace(input))
            {
                return ConsoleParseResult.EmptyResult();
            }
            if (input.Length > MaxInputLength)
            {
                return ConsoleParseResult.Error("input_too_long", "命令过长（上限 " + MaxInputLength + " 个字符）。");
            }

            var tokens = new List<TokenSpan>();
            var buffer = new StringBuilder();
            int index = 0;
            int length = input.Length;

            while (index < length)
            {
                while (index < length && char.IsWhiteSpace(input[index]))
                {
                    index++;
                }
                if (index >= length)
                {
                    break;
                }

                int tokenStart = index;
                bool hasContent = false;
                buffer.Length = 0;

                while (index < length && !char.IsWhiteSpace(input[index]))
                {
                    char c = input[index];
                    if (c == '"')
                    {
                        hasContent = true;
                        index++;
                        bool closed = false;
                        while (index < length)
                        {
                            char q = input[index];
                            if (q == '\\' && index + 1 < length && (input[index + 1] == '"' || input[index + 1] == '\\'))
                            {
                                buffer.Append(input[index + 1]);
                                index += 2;
                            }
                            else if (q == '"')
                            {
                                closed = true;
                                index++;
                                break;
                            }
                            else
                            {
                                buffer.Append(q);
                                index++;
                            }
                        }
                        if (!closed)
                        {
                            return ConsoleParseResult.Error("unterminated_quote", "双引号未闭合。");
                        }
                    }
                    else if (c == '\\' && index + 1 < length && (input[index + 1] == '"' || input[index + 1] == '\\'))
                    {
                        buffer.Append(input[index + 1]);
                        hasContent = true;
                        index += 2;
                    }
                    else
                    {
                        buffer.Append(c);
                        hasContent = true;
                        index++;
                    }
                }

                if (hasContent)
                {
                    tokens.Add(new TokenSpan
                    {
                        Value = buffer.ToString(),
                        Start = tokenStart,
                        End = index
                    });
                    if (tokens.Count > MaxTokens)
                    {
                        return ConsoleParseResult.Error("too_many_arguments", "参数过多（最多 " + MaxTokens + " 个词元）。");
                    }
                }
            }

            if (tokens.Count == 0)
            {
                return ConsoleParseResult.EmptyResult();
            }

            string[] args = new string[tokens.Count - 1];
            for (int i = 1; i < tokens.Count; i++)
            {
                args[i - 1] = tokens[i].Value;
            }
            string rawArgs = tokens.Count > 1 ? input.Substring(tokens[0].End).Trim() : string.Empty;

            return new ConsoleParseResult
            {
                Success = true,
                IsEmpty = false,
                Code = "ok",
                Message = string.Empty,
                RawInput = input ?? string.Empty,
                CommandName = tokens[0].Value,
                Args = args,
                RawArgs = rawArgs
            };
        }

        private static bool IsAllWhitespace(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (!char.IsWhiteSpace(text[i]))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
