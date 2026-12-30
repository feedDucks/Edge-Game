using System;
using System.Collections.Generic;
using System.Text;

namespace OpenEdge.Core.Scripting
{
    public static class ScriptLinter
    {
        private static readonly HashSet<string> KeyGuards = new(StringComparer.Ordinal)
        {
            "ISSETTING", "ISNOSETTING", "ISSETTINGASKED", "ISNOSETTINGASKED", "ISSETTINGDECLINED",
            "ISNOSETTINGDECLINED", "SETTINGVALUEATLEAST", "SETTINGTEXTSET", "SETTINGTEXTEMPTY"
        };

        private static readonly HashSet<string> KeyCommands = new(StringComparer.Ordinal) { "SETSETTING", "SETSETTINGVALUE" };

        public static IReadOnlyList<Diagnostic> Lint(ScriptFile file, IReadOnlySet<string> knownSettings)
        {
            var result = new List<Diagnostic>();
            var seen = new HashSet<(string, int, string)>();
            void Add(Severity s, string code, string msg, int line)
            {
                if (seen.Add((code, line, msg))) result.Add(new Diagnostic(s, code, msg, line));
            }

            void CheckToken(Token t, int line)
            {
                if (t.Kind == TokenKind.Unknown)
                    Add(Severity.Warning, "unknown-command", $"Unknown command '{t.Name}:'", line);
                else if ((t.Kind == TokenKind.Guard && KeyGuards.Contains(t.Name)) ||
                         (t.Kind == TokenKind.Command && KeyCommands.Contains(t.Name)))
                {
                    var key = t.Arg.Split(',')[0].Trim();
                    if (key.Length > 0 && !knownSettings.Contains(key))
                        Add(Severity.Warning, "unknown-setting", $"Setting '{key}' is not defined", line);
                }
            }

            foreach (var b in file.Blocks)
            {
                foreach (var t in b.Header) CheckToken(t, b.SourceLine);
                foreach (var l in b.Lines) foreach (var t in l.Tokens) CheckToken(t, l.SourceLine);
            }

            // START/END blocks are merged into every other block at runtime, so lint each merged unit.
            var startLines = file.Blocks.Where(b => b.IsStart).SelectMany(b => b.Lines).ToList();
            var endLines = file.Blocks.Where(b => b.IsEnd).SelectMany(b => b.Lines).ToList();

            foreach (var block in file.Blocks.Where(b => !b.IsStart && !b.IsEnd))
            {
                var eff = startLines.Concat(block.Lines).Concat(endLines).ToList();

                var labels = new HashSet<string>(StringComparer.Ordinal);
                foreach (var l in eff.Where(l => l.Kind == LineKind.Label))
                    if (!labels.Add(l.Label))
                        Add(Severity.Warning, "duplicate-label", $"Label '({l.Label})' defined twice", l.SourceLine);

                foreach (var l in eff)
                    foreach (var t in l.Tokens.Where(t => t is { Kind: TokenKind.Command, Name: "GOTO" }))
                        foreach (var target in t.Arg.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                            if (!labels.Contains(target))
                                Add(Severity.Error, "missing-label", $"GOTO target '({target})' not found", l.SourceLine);

                static bool HasAsk(ScriptLine l) => l.Kind != LineKind.Button &&
                    l.Tokens.Any(t => t is { Kind: TokenKind.Command, Name: "ASK" or "COMMAND" });

                for (int i = 0; i < eff.Count; i++)
                {
                    if (!HasAsk(eff[i])) continue;
                    bool found = false;
                    for (int j = i + 1; j < eff.Count && !HasAsk(eff[j]); j++)
                        if (eff[j].Kind == LineKind.Button) { found = true; break; }
                    if (!found)
                        Add(Severity.Warning, "ask-without-buttons", "ASK/COMMAND has no [button] before the next ASK", eff[i].SourceLine);
                }
            }
            return result;
        }
    }
}
