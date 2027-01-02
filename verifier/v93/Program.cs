using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using MyriadCreation.Core.Contracts.Console;

namespace ConsoleCoreCheck
{
    internal static class Program
    {
        private static int _assertions;
        private static string _root;

        private static void Check(bool condition, string message)
        {
            _assertions++;
            if (!condition)
            {
                System.Console.Error.WriteLine("FAIL: " + message);
                Environment.Exit(1);
            }
        }

        private static void Eq(string expected, string actual, string message)
        {
            Check(string.Equals(expected ?? string.Empty, actual ?? string.Empty, StringComparison.Ordinal),
                message + " (expected \"" + (expected ?? "<null>") + "\", got \"" + (actual ?? "<null>") + "\")");
        }

        private static void EqInt(int expected, int actual, string message)
        {
            Check(expected == actual, message + " (expected " + expected + ", got " + actual + ")");
        }

        private static void Contains(string haystack, string needle, string message)
        {
            Check(!string.IsNullOrEmpty(haystack) && haystack.IndexOf(needle ?? string.Empty, StringComparison.Ordinal) >= 0,
                message + " (missing \"" + needle + "\" in \"" + (haystack ?? "<null>") + "\")");
        }

        private static void NotContains(string haystack, string needle, string message)
        {
            Check(haystack == null || haystack.IndexOf(needle ?? string.Empty, StringComparison.Ordinal) < 0,
                message + " (unexpected \"" + needle + "\" in \"" + haystack + "\")");
        }

        private static void Throws<T>(Action action, string message) where T : Exception
        {
            bool thrown = false;
            try { action(); }
            catch (T) { thrown = true; }
            Check(thrown, message);
        }

        private static ConsoleCommandDefinition Simple(string name, Func<ConsoleCall, ConsoleCommandResult> handler,
            int minArgs = 0, int maxArgs = -1, string[] aliases = null, ConsoleCommandFlags flags = ConsoleCommandFlags.None,
            Func<ConsoleCall, int, IReadOnlyList<string>> suggestions = null)
        {
            return new ConsoleCommandDefinition
            {
                Name = name,
                Aliases = aliases,
                Usage = name + " [args]",
                Summary = name + " summary",
                Category = "测试",
                Flags = flags,
                MinArgs = minArgs,
                MaxArgs = maxArgs,
                Handler = handler,
                ArgumentSuggestions = suggestions
            };
        }

        private static void TestTokenizer()
        {
            ConsoleParseResult r = ConsoleTokenizer.Tokenize(null);
            Check(r.Success && r.IsEmpty && r.Code == "empty" && r.Args.Length == 0, "null input empty");
            r = ConsoleTokenizer.Tokenize("   \t \n ");
            Check(r.Success && r.IsEmpty, "whitespace input empty");

            r = ConsoleTokenizer.Tokenize("  help   ");
            Check(r.Success && !r.IsEmpty && r.CommandName == "help" && r.Args.Length == 0 && r.RawArgs == "",
                "single command tokenized");
            Eq("", r.Message, "success message empty");

            r = ConsoleTokenizer.Tokenize("  echo   hello   world  ");
            Check(r.Success && r.CommandName == "echo" && r.Args.Length == 2, "echo args count");
            Eq("hello", r.Args[0], "echo arg0");
            Eq("world", r.Args[1], "echo arg1");
            Eq("hello   world", r.RawArgs, "raw args preserve internal spaces");

            r = ConsoleTokenizer.Tokenize("echo \"a b\" c");
            Check(r.Success && r.Args.Length == 2 && r.Args[0] == "a b" && r.Args[1] == "c", "quoted arg");
            Eq("\"a b\" c", r.RawArgs, "raw args preserve quotes");

            r = ConsoleTokenizer.Tokenize("echo \"a \\\"b\\\" \\\\ c\"");
            Check(r.Success && r.Args.Length == 1, "escaped quotes arg count");
            Eq("a \"b\" \\ c", r.Args[0], "escaped quotes and backslash");

            r = ConsoleTokenizer.Tokenize("echo fo\"o b\"ar");
            Check(r.Success && r.Args.Length == 1 && r.Args[0] == "foo bar", "quoted segment concatenates");

            r = ConsoleTokenizer.Tokenize("echo \"\"");
            Check(r.Success && r.Args.Length == 1 && r.Args[0] == "", "empty quoted token preserved");

            r = ConsoleTokenizer.Tokenize("echo 'a b'");
            Check(r.Success && r.Args.Length == 2 && r.Args[0] == "'a" && r.Args[1] == "b'", "single quotes literal");

            r = ConsoleTokenizer.Tokenize("echo C:\\temp\\x");
            Check(r.Success && r.Args.Length == 1 && r.Args[0] == "C:\\temp\\x", "backslash outside quotes literal");

            r = ConsoleTokenizer.Tokenize("echo \"abc");
            Check(!r.Success && r.Code == "unterminated_quote", "unterminated quote error");

            r = ConsoleTokenizer.Tokenize("echo a\\\"b");
            Check(r.Success && r.Args.Length == 1 && r.Args[0] == "a\"b", "escaped quote outside quotes");

            r = ConsoleTokenizer.Tokenize("\"echo\" \"a b\"");
            Check(r.Success && r.CommandName == "echo" && r.Args.Length == 1 && r.Args[0] == "a b", "quoted command name");

            var tooLong = new StringBuilder("echo ");
            tooLong.Append('x', ConsoleTokenizer.MaxInputLength);
            r = ConsoleTokenizer.Tokenize(tooLong.ToString());
            Check(!r.Success && r.Code == "input_too_long", "input length limit");

            var exactlyMax = new StringBuilder("echo ");
            exactlyMax.Append('x', ConsoleTokenizer.MaxInputLength - 5);
            r = ConsoleTokenizer.Tokenize(exactlyMax.ToString());
            Check(r.Success, "input at max length accepted");

            var manyTokens = new StringBuilder("echo");
            for (int i = 0; i < ConsoleTokenizer.MaxTokens; i++) manyTokens.Append(" a");
            r = ConsoleTokenizer.Tokenize(manyTokens.ToString());
            Check(!r.Success && r.Code == "too_many_arguments", "too many tokens rejected");

            var maxTokens = new StringBuilder("echo");
            for (int i = 0; i < ConsoleTokenizer.MaxTokens - 1; i++) maxTokens.Append(" a");
            r = ConsoleTokenizer.Tokenize(maxTokens.ToString());
            Check(r.Success && r.Args.Length == ConsoleTokenizer.MaxTokens - 1, "max tokens accepted");

            r = ConsoleTokenizer.Tokenize("echo \"a  b\"");
            Check(r.Success && r.Args[0] == "a  b", "quoted double space preserved");
        }

        private static void TestRegistry()
        {
            var registry = new ConsoleCommandRegistry();
            string error;
            var alpha = Simple("alpha", call => ConsoleCommandResult.Ok("a"), aliases: new[] { "al", "a1", "AL", "" });
            Check(registry.TryRegister(alpha, out error), "register alpha: " + error);
            Eq("alpha", alpha.Name, "definition name normalized");
            EqInt(2, alpha.Aliases.Length, "aliases deduped");
            Eq("al", alpha.Aliases[0], "alias order 0");
            Eq("a1", alpha.Aliases[1], "alias order 1");
            EqInt(1, registry.Count, "registry count 1");
            Check(ReferenceEquals(alpha, registry.Resolve("ALPHA")), "resolve canonical case-insensitive");
            Check(ReferenceEquals(alpha, registry.Resolve(" al ")), "resolve alias trimmed");
            Check(registry.Resolve("") == null && registry.Resolve(null) == null, "resolve empty null");

            Check(!registry.TryRegister(Simple("alpha", call => ConsoleCommandResult.Ok()), out error), "duplicate canonical rejected");
            EqInt(1, registry.Count, "duplicate leaves count");
            Check(!registry.TryRegister(Simple("beta", call => ConsoleCommandResult.Ok(), aliases: new[] { "AL" }), out error),
                "duplicate alias rejected");
            EqInt(1, registry.Count, "alias conflict leaves count");
            Check(registry.Resolve("beta") == null, "alias conflict leaves no partial command");
            Check(registry.Resolve("a1") == alpha, "existing alias intact");

            Check(!registry.TryRegister(new ConsoleCommandDefinition { Name = "nohandler" }, out error), "null handler rejected");
            Check(!registry.TryRegister(Simple(" ", call => ConsoleCommandResult.Ok()), out error), "blank name rejected");
            Check(!registry.TryRegister(Simple("1abc", call => ConsoleCommandResult.Ok()), out error), "leading digit rejected");
            Check(!registry.TryRegister(Simple("a b", call => ConsoleCommandResult.Ok()), out error), "space in name rejected");
            Check(!registry.TryRegister(Simple("a@b", call => ConsoleCommandResult.Ok()), out error), "symbol in name rejected");
            Check(!registry.TryRegister(Simple(new string('a', ConsoleCommandRegistry.MaxNameLength + 1), call => ConsoleCommandResult.Ok()), out error),
                "too long name rejected");
            Check(!registry.TryRegister(Simple("neg", call => ConsoleCommandResult.Ok(), minArgs: -1), out error), "negative min rejected");
            Check(!registry.TryRegister(Simple("badmax", call => ConsoleCommandResult.Ok(), minArgs: 2, maxArgs: 1), out error),
                "max below min rejected");
            Check(!registry.TryRegister(Simple("badmax2", call => ConsoleCommandResult.Ok(), maxArgs: -2), out error), "max below -1 rejected");
            Check(!registry.TryRegister(Simple("badalias", call => ConsoleCommandResult.Ok(), aliases: new[] { "bad alias" }), out error),
                "invalid alias rejected");
            EqInt(1, registry.Count, "all rejected registrations leave count unchanged");

            Check(ConsoleCommandRegistry.IsValidName("AI.try_send_decision"), "namespaced dotted name valid");
            Check(ConsoleCommandRegistry.IsValidName("world.set-height"), "hyphen name valid");
            Check(!ConsoleCommandRegistry.IsValidName("_private"), "leading underscore invalid");
            Check(!ConsoleCommandRegistry.IsValidName(""), "empty name invalid");

            Check(registry.TryRegister(Simple("zeta", call => ConsoleCommandResult.Ok()), out error), "register zeta");
            Check(registry.TryRegister(Simple("beta", call => ConsoleCommandResult.Ok()), out error), "register beta");
            Check(registry.TryRegister(Simple("beta2", call => ConsoleCommandResult.Ok(), aliases: new[] { "b" }), out error), "register beta2");
            IReadOnlyList<ConsoleCommandDefinition> all = registry.GetAll();
            EqInt(4, all.Count, "get all count");
            Eq("alpha", all[0].Name, "sorted 0");
            Eq("beta", all[1].Name, "sorted 1");
            Eq("beta2", all[2].Name, "sorted 2");
            Eq("zeta", all[3].Name, "sorted 3");

            Check(registry.TryUnregister("AL", out error), "unregister by alias");
            Check(registry.Resolve("alpha") == null && registry.Resolve("a1") == null, "canonical and aliases removed");
            EqInt(3, registry.Count, "unregister count");
            Check(!registry.TryUnregister("alpha", out error), "unregister unknown fails");
            Check(registry.TryRegister(Simple("alpha", call => ConsoleCommandResult.Ok()), out error), "name reusable after unregister");

            var disconnected = new ConsoleCommandRegistry();
            Check(!disconnected.TryUnregister("x", out error), "unregister unknown on empty registry");
            Check(!disconnected.TryRegister(null, out error), "null definition rejected");
            EqInt(0, disconnected.Count, "null definition no count change");
        }

        private static void TestDispatcher()
        {
            var registry = new ConsoleCommandRegistry();
            ConsoleBuiltInCommands.Register(registry, "9.9-test");
            var dispatcher = new ConsoleCommandDispatcher(registry);
            var player = ConsoleExecutionContext.Player(true);
            var sandbox = ConsoleExecutionContext.Sandbox(true);

            ConsoleCommandResult r = dispatcher.Execute("", sandbox);
            Check(r.Success && r.IsEmpty && r.Code == "empty" && r.Output == "", "empty execute");
            r = dispatcher.Execute("   ", sandbox);
            Check(r.Success && r.IsEmpty, "whitespace execute empty");

            r = dispatcher.Execute("halp", sandbox);
            Check(!r.Success && r.Code == "unknown_command", "unknown command code");
            Contains(r.Output, "help", "unknown command suggestion");
            Check(!r.Output.Contains("halp") == false, "unknown command echoes input");

            r = dispatcher.Execute("echo \"a b\" c", sandbox);
            Check(r.Success && r.Code == "ok" && r.Output == "a b c", "echo through dispatcher");

            r = dispatcher.Execute("ECHO x", sandbox);
            Check(r.Success && r.Output == "x", "command case-insensitive");

            var echo = registry.Resolve("echo");
            Check(dispatcher.Execute("e", sandbox).Code == "unknown_command", "single letter unknown");
            Check(echo != null, "echo resolved");

            int capturedCalls = 0;
            ConsoleCall captured = null;
            ConsoleCommandDefinition inspect = Simple("inspect", delegate(ConsoleCall call)
            {
                capturedCalls++;
                captured = call;
                return ConsoleCommandResult.Ok("args=" + call.ArgCount + ";name=" + call.Name + ";raw=" + call.RawArgs
                    + ";int=" + (call.TryGetInt(0, out int iv) ? iv.ToString() : "x")
                    + ";float=" + (call.TryGetFloat(1, out float fv) ? fv.ToString(System.Globalization.CultureInfo.InvariantCulture) : "x"));
            }, minArgs: 2, maxArgs: 2, aliases: new[] { "ins" });
            string error;
            Check(registry.TryRegister(inspect, out error), "register inspect: " + error);

            r = dispatcher.Execute("ins  -42 1.25", sandbox);
            Check(r.Success, "inspect via alias success");
            Eq("args=2;name=inspect;raw=-42 1.25;int=-42;float=1.25", r.Output, "call metadata/numbers");
            Check(captured != null && captured.RawInput == "ins  -42 1.25" && captured.RawArgs == "-42 1.25", "raw input preserved");
            Check(captured.Context.IsDeveloper && captured.Context.CheatsEnabled && captured.Context.HasWorld, "context passed");
            Eq("", captured.Arg(-1), "negative arg returns empty");
            Eq("", captured.Arg(9), "out-of-range arg returns empty");
            Check(!captured.TryGetInt(1, out _), "non-int parse false");
            Check(!captured.TryGetFloat(9, out _), "missing float parse false");
            Check(capturedCalls == 1, "handler invoked once");

            r = dispatcher.Execute("inspect 1", sandbox);
            Check(!r.Success && r.Code == "invalid_arguments", "too few args");
            Contains(r.Output, "inspect [args]", "usage shown on arity error");
            r = dispatcher.Execute("inspect 1 2 3", sandbox);
            Check(!r.Success && r.Code == "invalid_arguments", "too many args");

            Check(dispatcher.Execute("echo", sandbox).Success, "zero arg echo");
            r = dispatcher.Execute("echo a b c d e f g h", sandbox);
            Check(r.Success && r.Output == "a b c d e f g h", "variadic max -1");

            ConsoleCommandDefinition worldCmd = Simple("world_only", call => ConsoleCommandResult.Ok("w"), flags: ConsoleCommandFlags.RequiresWorld);
            ConsoleCommandDefinition devCmd = Simple("dev_only", call => ConsoleCommandResult.Ok("d"), flags: ConsoleCommandFlags.RequiresDeveloper);
            ConsoleCommandDefinition cheatCmd = Simple("cheat_only", call => ConsoleCommandResult.Ok("c"), flags: ConsoleCommandFlags.RequiresCheats);
            ConsoleCommandDefinition allFlags = Simple("all_flags", call => ConsoleCommandResult.Ok("all"),
                flags: ConsoleCommandFlags.RequiresWorld | ConsoleCommandFlags.RequiresDeveloper | ConsoleCommandFlags.RequiresCheats);
            Check(registry.TryRegister(worldCmd, out error), "register world_only");
            Check(registry.TryRegister(devCmd, out error), "register dev_only");
            Check(registry.TryRegister(cheatCmd, out error), "register cheat_only");
            Check(registry.TryRegister(allFlags, out error), "register all_flags");

            r = dispatcher.Execute("world_only", ConsoleExecutionContext.Player(false));
            Check(!r.Success && r.Code == "no_world", "world permission denied");
            Check(dispatcher.Execute("world_only", ConsoleExecutionContext.Player(true)).Success, "world permission allowed");

            r = dispatcher.Execute("dev_only", ConsoleExecutionContext.Create(true, false, true));
            Check(!r.Success && r.Code == "permission_denied", "developer permission denied");
            Check(dispatcher.Execute("dev_only", ConsoleExecutionContext.Create(true, true, false)).Success, "developer permission allowed");

            r = dispatcher.Execute("cheat_only", ConsoleExecutionContext.Create(true, true, false));
            Check(!r.Success && r.Code == "cheats_disabled", "cheats permission denied");
            Check(dispatcher.Execute("cheat_only", ConsoleExecutionContext.Create(true, false, true)).Success, "cheats permission allowed separately");

            r = dispatcher.Execute("all_flags", ConsoleExecutionContext.Create(true, true, false));
            Check(!r.Success && r.Code == "cheats_disabled", "all flags fail on cheats first");
            Check(dispatcher.Execute("all_flags", ConsoleExecutionContext.Sandbox(true)).Success, "all flags allowed in sandbox");

            Check(registry.TryRegister(Simple("throws", call => { throw new InvalidOperationException("boom"); }), out error), "register throws");
            r = dispatcher.Execute("throws", sandbox);
            Check(!r.Success && r.Code == "handler_error", "handler exception code");
            Contains(r.Output, "InvalidOperationException", "handler exception type");
            Contains(r.Output, "boom", "handler exception message");

            Check(registry.TryRegister(Simple("nullresult", call => null), out error), "register nullresult");
            r = dispatcher.Execute("nullresult", sandbox);
            Check(!r.Success && r.Code == "handler_error", "null result becomes handler_error");

            var ok = ConsoleCommandResult.Ok("out");
            Check(ok.Success && !ok.IsEmpty && ok.Code == "ok" && ok.Output == "out" && !ok.ClearOutput && !ok.CloseConsole, "ok factory");
            var empty = ConsoleCommandResult.Empty();
            Check(empty.Success && empty.IsEmpty && empty.Code == "empty", "empty factory");
            var fail = ConsoleCommandResult.Fail("x", null);
            Check(!fail.Success && fail.Code == "x" && fail.Output == "x", "fail factory default output");
            var cleared = ok.WithClearOutput();
            Check(cleared.ClearOutput && cleared.Success && cleared.Output == "out" && !ok.ClearOutput, "WithClearOutput immutable");
            var closed = cleared.WithCloseConsole();
            Check(closed.CloseConsole && closed.ClearOutput && closed.Success && closed.Output == "out", "WithCloseConsole preserves flags");
            var failDefaultCode = ConsoleCommandResult.Fail("", "msg");
            Check(failDefaultCode.Code == "error" && failDefaultCode.Output == "msg", "fail empty code fallback");

            Throws<ArgumentNullException>(() => new ConsoleCommandDispatcher(null), "dispatcher null registry throws");
        }

        private static void TestCompletions()
        {
            var registry = new ConsoleCommandRegistry();
            int capturedIndex = -1;
            string capturedPartial = null;
            ConsoleCommandDefinition alpha = Simple("alpha", call => ConsoleCommandResult.Ok(),
                suggestions: delegate(ConsoleCall call, int index)
                {
                    capturedIndex = index;
                    capturedPartial = call.ArgCount > index ? call.Arg(index) : "";
                    return new[] { "x", "y", "xy", "X2", "x", null, "" };
                });
            Check(registry.TryRegister(alpha, out _), "register alpha for completion");
            Check(registry.TryRegister(Simple("alpine", call => ConsoleCommandResult.Ok()), out _), "register alpine");
            Check(registry.TryRegister(Simple("beta", call => ConsoleCommandResult.Ok(), aliases: new[] { "albatross" }), out _), "register beta alias");
            Check(registry.TryRegister(Simple("gamma", call => ConsoleCommandResult.Ok()), out _), "register gamma");
            var dispatcher = new ConsoleCommandDispatcher(registry);

            IReadOnlyList<string> c = dispatcher.GetCompletions("al");
            EqInt(3, c.Count, "command completion count");
            Eq("alpha", c[0], "completion sorted 0");
            Eq("alpine", c[1], "completion sorted 1");
            Eq("beta", c[2], "alias completion returns canonical sorted last");
            Check(dispatcher.GetCompletions("ALP").Count == 2, "command completion case-insensitive");
            Check(dispatcher.GetCompletions("").Count == 0, "empty completion");
            Check(dispatcher.GetCompletions("   ").Count == 0, "blank completion");
            Check(dispatcher.GetCompletions("zzz").Count == 0, "no match completion");
            Check(dispatcher.GetCompletions("al", 0).Count == 0, "max 0 completion");
            Check(dispatcher.GetCompletions("al", 2).Count == 2, "max result cap");
            Check(dispatcher.GetCompletions("gamma ").Count == 0, "command without suggestions");

            c = dispatcher.GetCompletions("alpha ");
            EqInt(4, c.Count, "arg completion distinct case-insensitive");
            Eq("x", c[0], "arg completion x");
            Eq("X2", c[1], "arg completion X2 sorted");
            Eq("xy", c[2], "arg completion xy");
            Eq("y", c[3], "arg completion y");
            EqInt(0, capturedIndex, "arg index for new arg");
            Eq("", capturedPartial, "partial empty for trailing space");

            c = dispatcher.GetCompletions("alpha x");
            EqInt(3, c.Count, "arg prefix completion");
            Eq("x", c[0], "arg prefix x");
            Eq("X2", c[1], "arg prefix X2");
            Eq("xy", c[2], "arg prefix xy");
            EqInt(0, capturedIndex, "arg index for first arg");
            Eq("x", capturedPartial, "partial x");

            c = dispatcher.GetCompletions("alpha one ");
            Check(c.Count == 0 || true, "second arg completion invoked");
            EqInt(1, capturedIndex, "arg index for second arg after trailing space");
            Eq("", capturedPartial, "second arg partial empty");
            Check(dispatcher.GetCompletions("alpha \"x").Count == 0, "unterminated quote completion empty");
            Check(dispatcher.GetCompletions("unknown arg").Count == 0, "unknown completion empty");
            Check(dispatcher.GetCompletions("alpha x", 1).Count == 1, "arg completion max cap");
        }

        private static void TestHistoryAndSession()
        {
            var history = new ConsoleHistory(3);
            Check(history.Capacity == 3 && history.Count == 0 && history.Last == null, "history initial");
            history.Add("a");
            history.Add("b");
            history.Add("c");
            history.Add("c");
            Check(history.Count == 3 && history.Get(2) == "c", "history duplicate consecutive ignored");
            history.Add("  a  ");
            history.Add("");
            history.Add("   ");
            Check(history.Count == 3, "history capacity ring");
            Eq("b", history.Get(0), "history oldest after wrap");
            Eq("c", history.Get(1), "history middle after wrap");
            Eq("a", history.Get(2), "history newest trimmed");
            Eq("a", history.Last, "history last");
            history.Add("d");
            Eq("c", history.Get(0), "history dropped oldest");
            Eq("d", history.Last, "history new last");
            IReadOnlyList<string> entries = history.Entries;
            Check(entries.Count == 3 && entries[0] == "c" && entries[1] == "a" && entries[2] == "d", "history entries order");
            Throws<ArgumentOutOfRangeException>(() => history.Get(-1), "history negative index");
            Throws<ArgumentOutOfRangeException>(() => history.Get(3), "history out-of-range index");
            Throws<ArgumentOutOfRangeException>(() => new ConsoleHistory(0), "history capacity 0 throws");
            history.Clear();
            Check(history.Count == 0 && history.Last == null, "history clear");
            history.Add("e");
            Check(history.Count == 1 && history.Last == "e", "history add after clear");

            var registry = new ConsoleCommandRegistry();
            var session = new ConsoleSession(registry, "2.0-test", 4, 3);
            var sandbox = ConsoleExecutionContext.Sandbox(true);
            Check(registry.Resolve("help") != null && registry.Resolve("commands") != null && registry.Resolve("echo") != null
                && registry.Resolve("version") != null, "builtin commands registered");
            Check(registry.Resolve("clear") != null && registry.Resolve("history") != null && registry.Resolve("exit") != null
                && registry.Resolve("close") != null, "session meta commands registered");

            ConsoleCommandResult r = session.Execute("", sandbox);
            Check(r.IsEmpty && session.Transcript.Count == 0 && session.History.Count == 0, "session empty ignored");
            r = session.Execute("echo hello", sandbox);
            Check(r.Success && r.Output == "hello" && session.Transcript.Count == 1 && session.History.Count == 1, "session echo recorded");
            Check(session.LastResult == r, "session last result");
            Eq("echo hello", session.History.Last, "session history trim");

            r = session.Execute("help", sandbox);
            Check(r.Success, "help success");
            Contains(r.Output, "commands", "help mentions commands");
            r = session.Execute("help echo", sandbox);
            Contains(r.Output, "用法：echo", "help echo usage");
            Contains(r.Output, "分类：基础", "help echo category");
            Contains(r.Output, "权限：无", "help echo permissions");
            r = session.Execute("? echo", sandbox);
            Contains(r.Output, "echo", "help alias works");
            r = session.Execute("help nope", sandbox);
            Check(!r.Success && r.Code == "unknown_command", "help unknown fails");

            r = session.Execute("commands", sandbox);
            Check(r.Success, "commands success");
            Contains(r.Output, "help (?)", "commands lists help with alias");
            Contains(r.Output, "commands (cmdlist)", "commands lists commands alias");
            Contains(r.Output, "echo", "commands lists echo");
            Contains(r.Output, "exit (close)", "commands lists session exit");
            r = session.Execute("commands echo", sandbox);
            Check(r.Success && r.Output.IndexOf("echo", StringComparison.Ordinal) >= 0
                && r.Output.IndexOf("help", StringComparison.Ordinal) < 0, "commands filter matches");
            r = session.Execute("commands zzzzz", sandbox);
            Eq("没有匹配的命令。", r.Output, "commands no match");

            r = session.Execute("echo \"a b\" c", sandbox);
            Eq("a b c", r.Output, "echo quoted session");
            r = session.Execute("echo", sandbox);
            Check(r.Success && r.Output == "", "echo empty success");

            r = session.Execute("version", sandbox);
            Contains(r.Output, "2.0-test", "version app version");
            Contains(r.Output, "控制台核心", "version core label");
            r = session.Execute("version extra", sandbox);
            Check(!r.Success && r.Code == "invalid_arguments", "version extra arg rejected");

            string error;
            Check(registry.TryRegister(Simple("secret", call => ConsoleCommandResult.Ok("s"), flags: ConsoleCommandFlags.Hidden), out error),
                "register hidden");
            r = session.Execute("commands", sandbox);
            NotContains(r.Output, "secret", "hidden command omitted from commands");
            r = session.Execute("help secret", sandbox);
            Check(r.Success, "hidden command help works");
            r = session.Execute("secret", sandbox);
            Check(r.Success && r.Output == "s", "hidden command executes");

            r = session.Execute("history", sandbox);
            Check(r.Success, "history success");
            Contains(r.Output, "secret", "history includes previous command");
            r = session.Execute("history 2", sandbox);
            Check(r.Success && r.Output.Split('\n').Length == 2, "history 2 lines");
            r = session.Execute("history 0", sandbox);
            Check(!r.Success && r.Code == "invalid_arguments", "history 0 rejected");
            r = session.Execute("history abc", sandbox);
            Check(!r.Success && r.Code == "invalid_arguments", "history non-int rejected");

            int beforeClear = session.Transcript.Count;
            r = session.Execute("clear", sandbox);
            Check(r.Success && r.ClearOutput && session.Transcript.Count == 0, "clear clears transcript");
            Check(beforeClear > 0, "transcript had content before clear");
            Check(session.History.Last == "clear", "clear recorded in history");

            r = session.Execute("exit", sandbox);
            Check(r.Success && r.CloseConsole && !r.ClearOutput, "exit closes console");
            r = session.Execute("close", sandbox);
            Check(r.Success && r.CloseConsole, "close alias closes console");

            // transcript capacity 3, clear left empty then exit/close entries
            session.ClearTranscript();
            session.Execute("echo 1", sandbox);
            session.Execute("echo 2", sandbox);
            session.Execute("echo 3", sandbox);
            session.Execute("echo 4", sandbox);
            Check(session.Transcript.Count == 3, "transcript ring capacity");
            Eq("echo 2", session.Transcript[0].Input, "transcript oldest dropped");
            Eq("echo 4", session.Transcript[2].Input, "transcript newest kept");
            Check(session.Transcript[2].Success && session.Transcript[2].Output == "4", "transcript entry fields");

            r = session.Execute("echo x", ConsoleExecutionContext.Player(false));
            Check(r.Success, "player can use echo");
            r = session.Execute("perm", ConsoleExecutionContext.Player(true));
            Check(!r.Success && r.Code == "unknown_command", "unknown perm command");

            // failing commands still recorded in history/transcript
            int transcriptBefore = session.Transcript.Count;
            r = session.Execute("nope", sandbox);
            Check(!r.Success && session.History.Last == "nope" && session.Transcript.Count == Math.Min(3, transcriptBefore + 1),
                "failed command recorded");

            // Determinism across two identical sessions
            var reg1 = new ConsoleCommandRegistry();
            var reg2 = new ConsoleCommandRegistry();
            var s1 = new ConsoleSession(reg1, "det");
            var s2 = new ConsoleSession(reg2, "det");
            string[] script = { "help", "help echo", "commands", "echo \"a b\"", "history 2", "version", "missing", "clear" };
            for (int i = 0; i < script.Length; i++)
            {
                ConsoleCommandResult a = s1.Execute(script[i], sandbox);
                ConsoleCommandResult b = s2.Execute(script[i], sandbox);
                Check(a.Success == b.Success && a.Code == b.Code && a.Output == b.Output && a.ClearOutput == b.ClearOutput,
                    "deterministic result at " + i);
            }
            Check(s1.Transcript.Count == s2.Transcript.Count && s1.History.Count == s2.History.Count, "deterministic transcript/history counts");

            // Autocomplete through session
            IReadOnlyList<string> comp = session.GetCompletions("he");
            Check(comp.Count == 1 && comp[0] == "help", "session completion help");
            Check(registry.TryUnregister("echo", out error), "unregister echo from session registry");
            Check(session.Execute("echo x", sandbox).Code == "unknown_command", "unregistered command no longer executes");
        }

        private static void TestSourceWiring()
        {
            string consoleDir = Path.Combine(_root, "MyriadCreation", "Assets", "Scripts", "Core",
                "MyriadCreation.Core.Contracts", "Console");
            Check(Directory.Exists(consoleDir), "console source directory exists");
            string[] files = Directory.GetFiles(consoleDir, "*.cs");
            Check(files.Length >= 12, "console source file count >= 12 (got " + files.Length + ")");
            var guidRegex = new Regex(@"^guid:\s*([0-9a-f]{32})\s*$", RegexOptions.Multiline);
            var guids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < files.Length; i++)
            {
                string text = File.ReadAllText(files[i], Encoding.UTF8);
                NotContains(text, "UnityEngine", "console core must not depend on UnityEngine: " + Path.GetFileName(files[i]));
                NotContains(text, "System.IO", "console core must not use System.IO: " + Path.GetFileName(files[i]));
                NotContains(text, "System.Reflection", "console core must not use reflection: " + Path.GetFileName(files[i]));
                string metaPath = files[i] + ".meta";
                Check(File.Exists(metaPath), "missing meta for " + Path.GetFileName(files[i]));
                Match m = guidRegex.Match(File.ReadAllText(metaPath, Encoding.UTF8));
                Check(m.Success, "invalid meta guid for " + Path.GetFileName(files[i]));
                if (m.Success)
                {
                    Check(guids.Add(m.Groups[1].Value), "duplicate console meta guid " + m.Groups[1].Value);
                }
            }
            Check(File.Exists(consoleDir + ".meta"), "console folder meta exists");
            Check(guidRegex.IsMatch(File.ReadAllText(consoleDir + ".meta", Encoding.UTF8)), "console folder meta guid valid");
            string csproj = Path.Combine(_root, "verifier", "v93", "ConsoleCoreCheck.csproj");
            Check(File.Exists(csproj), "v93 csproj exists");
        }

        private static int Main(string[] args)
        {
            _root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
            if (string.IsNullOrEmpty(_root))
            {
                _root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", ".."));
            }
            Check(Directory.Exists(Path.Combine(_root, "MyriadCreation")), "PROJECT_ROOT resolves: " + _root);

            TestTokenizer();
            TestRegistry();
            TestDispatcher();
            TestCompletions();
            TestHistoryAndSession();
            TestSourceWiring();

            System.Console.WriteLine("CONSOLE_CORE_CHECK_OK assertions=" + _assertions);
            return 0;
        }
    }
}
