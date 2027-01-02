using System;
using System.Collections.Generic;
using System.Text;

namespace MyriadCreation.Core.Contracts.Console
{
    /// <summary>控制台内置元命令：help / commands / echo / version。</summary>
    public static class ConsoleBuiltInCommands
    {
        public static void Register(ConsoleCommandRegistry registry, string appVersion = "2.0")
        {
            if (registry == null)
            {
                throw new ArgumentNullException("registry");
            }

            RegisterIfMissing(registry, new ConsoleCommandDefinition
            {
                Name = "help",
                Aliases = new[] { "?" },
                Usage = "help [命令]",
                Summary = "显示控制台帮助或某个命令的用法。",
                Category = "基础",
                MinArgs = 0,
                MaxArgs = 1,
                Handler = delegate(ConsoleCall call)
                {
                    if (call.ArgCount == 0)
                    {
                        return ConsoleCommandResult.Ok("输入 commands 查看命令列表，或 help <命令> 查看详细用法。");
                    }
                    ConsoleCommandDefinition target = registry.Resolve(call.Arg(0));
                    if (target == null)
                    {
                        return ConsoleCommandResult.Fail("unknown_command", "未知命令 \"" + call.Arg(0) + "\"。输入 commands 查看全部命令。");
                    }
                    return ConsoleCommandResult.Ok(FormatCommandHelp(target));
                }
            });

            RegisterIfMissing(registry, new ConsoleCommandDefinition
            {
                Name = "commands",
                Aliases = new[] { "cmdlist" },
                Usage = "commands [过滤词]",
                Summary = "列出可用控制台命令，可按名称/摘要/分类过滤。",
                Category = "基础",
                MinArgs = 0,
                MaxArgs = 1,
                Handler = delegate(ConsoleCall call)
                {
                    string filter = call.ArgCount > 0 ? call.Arg(0) : string.Empty;
                    IReadOnlyList<ConsoleCommandDefinition> all = registry.GetAll();
                    var builder = new StringBuilder();
                    int count = 0;
                    for (int i = 0; i < all.Count; i++)
                    {
                        ConsoleCommandDefinition definition = all[i];
                        if ((definition.Flags & ConsoleCommandFlags.Hidden) != 0)
                        {
                            continue;
                        }
                        if (!MatchesFilter(definition, filter))
                        {
                            continue;
                        }
                        if (count > 0)
                        {
                            builder.Append('\n');
                        }
                        builder.Append(definition.Name);
                        if (definition.Aliases != null && definition.Aliases.Length > 0)
                        {
                            builder.Append(" (").Append(string.Join(", ", definition.Aliases)).Append(')');
                        }
                        builder.Append(" — ").Append(definition.Summary ?? string.Empty);
                        count++;
                    }
                    if (count == 0)
                    {
                        return ConsoleCommandResult.Ok("没有匹配的命令。");
                    }
                    return ConsoleCommandResult.Ok(builder.ToString());
                }
            });

            RegisterIfMissing(registry, new ConsoleCommandDefinition
            {
                Name = "echo",
                Usage = "echo [文本...]",
                Summary = "回显参数（用于测试控制台输入）。",
                Category = "基础",
                MinArgs = 0,
                MaxArgs = -1,
                Handler = delegate(ConsoleCall call)
                {
                    return ConsoleCommandResult.Ok(string.Join(" ", call.Args));
                }
            });

            RegisterIfMissing(registry, new ConsoleCommandDefinition
            {
                Name = "version",
                Usage = "version",
                Summary = "显示游戏与控制台核心版本。",
                Category = "基础",
                MinArgs = 0,
                MaxArgs = 0,
                Handler = delegate(ConsoleCall call)
                {
                    string version = string.IsNullOrEmpty(appVersion) ? "2.0" : appVersion;
                    return ConsoleCommandResult.Ok("Myriad Creation " + version + "（控制台核心）");
                }
            });
        }

        private static void RegisterIfMissing(ConsoleCommandRegistry registry, ConsoleCommandDefinition definition)
        {
            if (registry.Resolve(definition.Name) != null)
            {
                return;
            }
            string error;
            if (!registry.TryRegister(definition, out error))
            {
                throw new InvalidOperationException(error);
            }
        }

        private static bool MatchesFilter(ConsoleCommandDefinition definition, string filter)
        {
            if (string.IsNullOrEmpty(filter))
            {
                return true;
            }
            if (Contains(definition.Name, filter) || Contains(definition.Summary, filter) || Contains(definition.Category, filter))
            {
                return true;
            }
            if (definition.Aliases != null)
            {
                for (int i = 0; i < definition.Aliases.Length; i++)
                {
                    if (Contains(definition.Aliases[i], filter))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool Contains(string value, string filter)
        {
            return !string.IsNullOrEmpty(value) && value.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string FormatCommandHelp(ConsoleCommandDefinition definition)
        {
            var builder = new StringBuilder();
            builder.Append(definition.Name).Append(" — ").Append(definition.Summary ?? string.Empty);
            builder.Append('\n').Append("用法：").Append(!string.IsNullOrEmpty(definition.Usage) ? definition.Usage : definition.Name);
            if (definition.Aliases != null && definition.Aliases.Length > 0)
            {
                builder.Append('\n').Append("别名：").Append(string.Join(", ", definition.Aliases));
            }
            builder.Append('\n').Append("分类：").Append(string.IsNullOrEmpty(definition.Category) ? "通用" : definition.Category);
            builder.Append('\n').Append("权限：").Append(FormatFlags(definition.Flags));
            return builder.ToString();
        }

        private static string FormatFlags(ConsoleCommandFlags flags)
        {
            var parts = new List<string>();
            if ((flags & ConsoleCommandFlags.RequiresWorld) != 0) parts.Add("需要世界");
            if ((flags & ConsoleCommandFlags.RequiresDeveloper) != 0) parts.Add("需要开发者模式");
            if ((flags & ConsoleCommandFlags.RequiresCheats) != 0) parts.Add("需要开启作弊");
            return parts.Count == 0 ? "无" : string.Join("、", parts);
        }
    }
}
