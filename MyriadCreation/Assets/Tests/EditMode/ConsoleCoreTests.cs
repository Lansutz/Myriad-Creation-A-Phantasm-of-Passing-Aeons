using System.Collections.Generic;
using MyriadCreation.Core.Contracts.Console;
using NUnit.Framework;

namespace MyriadCreation.Tests.EditMode
{
    public class ConsoleCoreTests
    {
        private static ConsoleCommandDefinition Command(string name, System.Func<ConsoleCall, ConsoleCommandResult> handler,
            int minArgs = 0, int maxArgs = -1, string[] aliases = null, ConsoleCommandFlags flags = ConsoleCommandFlags.None)
        {
            return new ConsoleCommandDefinition
            {
                Name = name,
                Aliases = aliases,
                Usage = name + " [args]",
                Summary = name,
                Category = "测试",
                Flags = flags,
                MinArgs = minArgs,
                MaxArgs = maxArgs,
                Handler = handler
            };
        }

        [Test]
        public void Tokenizer_HandlesQuotesEscapesAndErrors()
        {
            ConsoleParseResult result = ConsoleTokenizer.Tokenize("echo \"a b\" \"c\\\"d\"");
            Assert.IsTrue(result.Success);
            Assert.AreEqual("echo", result.CommandName);
            Assert.AreEqual(2, result.Args.Length);
            Assert.AreEqual("a b", result.Args[0]);
            Assert.AreEqual("c\"d", result.Args[1]);
            Assert.AreEqual("\"a b\" \"c\\\"d\"", result.RawArgs);

            Assert.IsTrue(ConsoleTokenizer.Tokenize("   ").IsEmpty);
            Assert.AreEqual("unterminated_quote", ConsoleTokenizer.Tokenize("echo \"x").Code);
            string manyTokens = "echo";
            for (int i = 0; i < ConsoleTokenizer.MaxTokens; i++) manyTokens += " a";
            Assert.AreEqual("too_many_arguments", ConsoleTokenizer.Tokenize(manyTokens).Code);
            Assert.AreEqual("input_too_long", ConsoleTokenizer.Tokenize(new string('a', ConsoleTokenizer.MaxInputLength + 1)).Code);
        }

        [Test]
        public void Registry_RejectsConflictsAtomically()
        {
            var registry = new ConsoleCommandRegistry();
            string error;
            Assert.IsTrue(registry.TryRegister(Command("alpha", call => ConsoleCommandResult.Ok(), aliases: new[] { "a" }), out error));
            Assert.IsTrue(registry.TryRegister(Command("beta", call => ConsoleCommandResult.Ok(), aliases: new[] { "b" }), out error));
            Assert.IsFalse(registry.TryRegister(Command("gamma", call => ConsoleCommandResult.Ok(), aliases: new[] { "A" }), out error));
            Assert.IsNull(registry.Resolve("gamma"));
            Assert.IsNotNull(registry.Resolve("b"));
            Assert.IsNotNull(registry.Resolve("beta"));
            Assert.IsTrue(registry.TryUnregister("a", out error));
            Assert.IsNull(registry.Resolve("alpha"));
        }

        [Test]
        public void Dispatcher_EnforcesPermissionsAndIsolatesExceptions()
        {
            var registry = new ConsoleCommandRegistry();
            string error;
            Assert.IsTrue(registry.TryRegister(Command("cheat", call => ConsoleCommandResult.Ok("ok"), flags: ConsoleCommandFlags.RequiresCheats), out error));
            Assert.IsTrue(registry.TryRegister(Command("boom", call => { throw new System.InvalidOperationException("x"); }), out error));
            var dispatcher = new ConsoleCommandDispatcher(registry);

            ConsoleCommandResult result = dispatcher.Execute("cheat", ConsoleExecutionContext.Player(true));
            Assert.IsFalse(result.Success);
            Assert.AreEqual("cheats_disabled", result.Code);
            Assert.IsTrue(dispatcher.Execute("cheat", ConsoleExecutionContext.Sandbox(true)).Success);

            result = dispatcher.Execute("boom", ConsoleExecutionContext.Sandbox(true));
            Assert.IsFalse(result.Success);
            Assert.AreEqual("handler_error", result.Code);
        }

        [Test]
        public void BuiltIns_HelpCommandsEchoVersion()
        {
            var registry = new ConsoleCommandRegistry();
            var session = new ConsoleSession(registry, "test-version");
            ConsoleExecutionContext context = ConsoleExecutionContext.Sandbox(true);

            Assert.IsTrue(session.Execute("help echo", context).Output.Contains("用法：echo"));
            Assert.IsTrue(session.Execute("commands", context).Output.Contains("version"));
            Assert.AreEqual("a b", session.Execute("echo \"a b\"", context).Output);
            Assert.IsTrue(session.Execute("version", context).Output.Contains("test-version"));
            Assert.AreEqual("unknown_command", session.Execute("help missing", context).Code);
        }

        [Test]
        public void Session_RecordsHistoryAndTranscript_ClearAndClose()
        {
            var registry = new ConsoleCommandRegistry();
            var session = new ConsoleSession(registry, "test", historyCapacity: 2, transcriptCapacity: 2);
            ConsoleExecutionContext context = ConsoleExecutionContext.Sandbox(true);

            session.Execute("echo 1", context);
            session.Execute("echo 2", context);
            session.Execute("echo 3", context);
            Assert.AreEqual(2, session.History.Count);
            Assert.AreEqual("echo 3", session.History.Last);
            Assert.AreEqual(2, session.Transcript.Count);

            ConsoleCommandResult cleared = session.Execute("clear", context);
            Assert.IsTrue(cleared.ClearOutput);
            Assert.AreEqual(0, session.Transcript.Count);

            ConsoleCommandResult closed = session.Execute("close", context);
            Assert.IsTrue(closed.CloseConsole);
        }

        [Test]
        public void Completions_CompleteCommandAndArgumentPrefixes()
        {
            var registry = new ConsoleCommandRegistry();
            string error;
            Assert.IsTrue(registry.TryRegister(Command("alpha", call => ConsoleCommandResult.Ok()), out error));
            Assert.IsTrue(registry.TryRegister(new ConsoleCommandDefinition
            {
                Name = "args",
                Usage = "args [值]",
                Summary = "args",
                Handler = call => ConsoleCommandResult.Ok(),
                ArgumentSuggestions = (call, index) => new List<string> { "one", "two", "three" }
            }, out error));
            var dispatcher = new ConsoleCommandDispatcher(registry);

            IReadOnlyList<string> commandMatches = dispatcher.GetCompletions("al");
            Assert.AreEqual(1, commandMatches.Count);
            Assert.AreEqual("alpha", commandMatches[0]);

            IReadOnlyList<string> argMatches = dispatcher.GetCompletions("args t");
            Assert.AreEqual(2, argMatches.Count);
            Assert.AreEqual("three", argMatches[0]);
            Assert.AreEqual("two", argMatches[1]);
        }
    }
}
