using System;
using System.Collections.Generic;
using System.Text;

namespace OpenEdge.Core.Scripting
{
    public static class ScriptParser
    {
        public static ScriptFile ParseFile(string path) => Parse(path, File.ReadAllText(path));

        public static ScriptFile Parse(string path, string source)
        {
            var diags = new List<Diagnostic>();
            var extends = new List<string>();
            var blocks = new List<Block>();

            // Same filtering as the legacy reader: drop blank lines and lines containing "//".
            var kept = new List<(int No, string Text)>();
            var raw = source.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < raw.Length; i++)
            {
                var t = raw[i].Replace("\t", "").Trim();
                if (t.Length == 0 || t.Contains("//")) continue;
                kept.Add((i + 1, t));
            }

            var sb = new StringBuilder();
            var starts = new List<int>();
            foreach (var (_, t) in kept) { starts.Add(sb.Length); sb.Append(t).Append('\n'); }
            var text = sb.ToString();

            int LineAt(int offset)
            {
                int i = starts.BinarySearch(offset);
                if (i < 0) i = ~i - 1;
                return i < 0 || kept.Count == 0 ? 1 : kept[i].No;
            }

            if (text.IndexOf('{') < 0)
            {
                if (kept.Count > 0)
                    blocks.Add(new Block(kept[0].No, [], false, false, ParseBody(text, 0, text.Length, LineAt, diags)));
                return new ScriptFile(path, extends, blocks, diags);
            }

            int pos = 0;
            while (true)
            {
                int open = text.IndexOf('{', pos);
                if (open < 0) break;
                int close = text.IndexOf('}', open + 1);
                int bodyEnd = close < 0 ? text.Length : close;
                if (close < 0)
                    diags.Add(new(Severity.Error, "unterminated-block", "'{' without matching '}'", LineAt(open)));
                else if (text.IndexOf('{', open + 1, close - open - 1) >= 0)
                    diags.Add(new(Severity.Warning, "nested-brace", "'{' inside a block body", LineAt(open)));

                var header = ParseHeader(text[pos..open], LineAt(open), diags, extends, out bool isStart, out bool isEnd);
                var lines = ParseBody(text, open + 1, bodyEnd, LineAt, diags);
                blocks.Add(new Block(LineAt(open), header, isStart, isEnd, lines));
                pos = close < 0 ? text.Length : close + 1;
            }

            if (pos < text.Length && text[pos..].Trim().Length > 0)
                diags.Add(new(Severity.Warning, "trailing-text", "Text after the last '}' is ignored", LineAt(pos)));

            return new ScriptFile(path, extends, blocks, diags);
        }

        private static List<Token> ParseHeader(string headerText, int line, List<Diagnostic> diags,
            List<string> extends, out bool isStart, out bool isEnd)
        {
            isStart = isEnd = false;
            var tokens = new List<Token>();
            foreach (var raw in headerText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            {
                var t = TokenClassifier.Classify(raw, inHeader: true);
                switch (t)
                {
                    case { Kind: TokenKind.Command, Name: "START" }: isStart = true; break;
                    case { Kind: TokenKind.Command, Name: "END" }: isEnd = true; break;
                    case { Kind: TokenKind.Command, Name: "EXTENDS" }:
                        if (!extends.Contains(t.Arg)) extends.Add(t.Arg);
                        break;
                    case { Kind: TokenKind.Guard }: tokens.Add(t); break;
                    default:
                        diags.Add(new(Severity.Warning, "bad-header-token", $"Unrecognised block requirement '{raw}'", line));
                        break;
                }
            }
            return tokens;
        }

        private static List<ScriptLine> ParseBody(string text, int start, int end, Func<int, int> lineAt, List<Diagnostic> diags)
        {
            var result = new List<ScriptLine>();
            int i = start;
            while (i < end)
            {
                int nl = text.IndexOf('\n', i);
                if (nl < 0 || nl > end) nl = end;
                var seg = text[i..nl].Trim();
                if (seg.Length > 0) ParseLine(seg, lineAt(i), result, diags);
                i = nl + 1;
            }
            return result;
        }

        private static void ParseLine(string seg, int no, List<ScriptLine> result, List<Diagnostic> diags)
        {
            if (seg.StartsWith("##"))
            {
                result.Add(new(LineKind.HypnoCue, no, seg, Tokenize(seg[2..])));
                return;
            }
            if (seg.Length >= 2 && seg[0] == '(' && seg[^1] == ')')
            {
                result.Add(new(LineKind.Label, no, seg, [], seg[1..^1]));
                return;
            }

            int lb = seg.LastIndexOf('[');
            int rb = lb >= 0 ? seg.IndexOf(']', lb) : -1;
            if (lb >= 0 && rb > lb)
            {
                result.Add(new(LineKind.Button, no, seg, Tokenize(seg[..lb]), seg[(lb + 1)..rb].Trim()));
                var rest = seg[(rb + 1)..].Trim();
                if (rest.Length > 0)
                {
                    diags.Add(new(Severity.Warning, "text-after-button", "Text after ']' is split into its own line (legacy engine merged it into the button caption)", no));
                    ParseLine(rest, no, result, diags);
                }
                return;
            }

            result.Add(new(LineKind.Text, no, seg, Tokenize(seg)));
        }

        private static List<Token> Tokenize(string s) =>
            s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
             .Select(t => TokenClassifier.Classify(t, inHeader: false)).ToList();
    }
}
