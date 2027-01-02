using System;
using System.Collections.Generic;

namespace MyriadCreation.Core.Contracts.Console
{
    /// <summary>
    /// 控制台命令注册表。大小写不敏感查找，保持确定性排序；冲突注册不会留下半注册状态。
    /// </summary>
    public sealed class ConsoleCommandRegistry
    {
        public const int MaxNameLength = 40;

        private readonly Dictionary<string, ConsoleCommandDefinition> _byName =
            new Dictionary<string, ConsoleCommandDefinition>(StringComparer.OrdinalIgnoreCase);
        private readonly List<ConsoleCommandDefinition> _definitions = new List<ConsoleCommandDefinition>();

        public int Count
        {
            get { return _definitions.Count; }
        }

        public bool TryRegister(ConsoleCommandDefinition definition, out string error)
        {
            error = string.Empty;
            if (definition == null)
            {
                error = "命令定义为空。";
                return false;
            }

            string name = (definition.Name ?? string.Empty).Trim();
            if (!IsValidName(name))
            {
                error = "无效的命令名：\"" + (definition.Name ?? string.Empty) + "\"。";
                return false;
            }
            if (definition.Handler == null)
            {
                error = "命令 \"" + name + "\" 缺少处理器。";
                return false;
            }
            if (definition.MinArgs < 0)
            {
                error = "命令 \"" + name + "\" 的最小参数数不能为负。";
                return false;
            }
            if (definition.MaxArgs < -1 || (definition.MaxArgs >= 0 && definition.MaxArgs < definition.MinArgs))
            {
                error = "命令 \"" + name + "\" 的最大参数数无效。";
                return false;
            }

            var aliases = new List<string>();
            if (definition.Aliases != null)
            {
                for (int i = 0; i < definition.Aliases.Length; i++)
                {
                    string alias = (definition.Aliases[i] ?? string.Empty).Trim();
                    if (alias.Length == 0)
                    {
                        continue;
                    }
                    if (!IsValidAlias(alias))
                    {
                        error = "命令 \"" + name + "\" 的别名无效：\"" + definition.Aliases[i] + "\"。";
                        return false;
                    }
                    if (string.Equals(alias, name, StringComparison.OrdinalIgnoreCase) ||
                        ContainsIgnoreCase(aliases, alias))
                    {
                        continue;
                    }
                    aliases.Add(alias);
                }
            }

            if (_byName.ContainsKey(name))
            {
                error = "命令名已被占用：" + name;
                return false;
            }
            for (int i = 0; i < aliases.Count; i++)
            {
                if (_byName.ContainsKey(aliases[i]))
                {
                    error = "命令别名已被占用：" + aliases[i];
                    return false;
                }
            }

            definition.Name = name;
            definition.Aliases = aliases.ToArray();
            _definitions.Add(definition);
            _byName[name] = definition;
            for (int i = 0; i < definition.Aliases.Length; i++)
            {
                _byName[definition.Aliases[i]] = definition;
            }
            return true;
        }

        public bool TryUnregister(string nameOrAlias, out string error)
        {
            error = string.Empty;
            ConsoleCommandDefinition definition = Resolve(nameOrAlias);
            if (definition == null)
            {
                error = "未知命令：" + (nameOrAlias ?? string.Empty);
                return false;
            }
            _byName.Remove(definition.Name);
            if (definition.Aliases != null)
            {
                for (int i = 0; i < definition.Aliases.Length; i++)
                {
                    _byName.Remove(definition.Aliases[i]);
                }
            }
            _definitions.Remove(definition);
            return true;
        }

        public ConsoleCommandDefinition Resolve(string nameOrAlias)
        {
            if (string.IsNullOrEmpty(nameOrAlias))
            {
                return null;
            }
            ConsoleCommandDefinition definition;
            return _byName.TryGetValue(nameOrAlias.Trim(), out definition) ? definition : null;
        }

        /// <summary>返回按命令名排序的副本，供 help/commands/补全使用。</summary>
        public IReadOnlyList<ConsoleCommandDefinition> GetAll()
        {
            var result = new List<ConsoleCommandDefinition>(_definitions);
            result.Sort(delegate(ConsoleCommandDefinition a, ConsoleCommandDefinition b)
            {
                return StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
            });
            return result;
        }

        public static bool IsValidAlias(string alias)
        {
            return alias == "?" || IsValidName(alias);
        }

        public static bool IsValidName(string name)
        {            if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength)
            {
                return false;
            }
            if (!IsAsciiLetter(name[0]))
            {
                return false;
            }
            for (int i = 1; i < name.Length; i++)
            {
                char c = name[i];
                if (!IsAsciiLetter(c) && !(c >= '0' && c <= '9') && c != '_' && c != '-' && c != '.')
                {
                    return false;
                }
            }
            return true;
        }

        private static bool IsAsciiLetter(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
        }

        private static bool ContainsIgnoreCase(List<string> list, string value)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], value, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
