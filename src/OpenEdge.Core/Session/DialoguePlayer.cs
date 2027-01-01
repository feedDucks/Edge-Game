using System;
using System.Globalization;
using OpenEdge.Core.Scripting;

namespace OpenEdge.Core.Session;

public sealed record DialogueStep(string Text, IReadOnlyList<string> Choices, IReadOnlyList<Token> Commands);

/// <summary>Plays blocks from one script. Unsupported guards evaluate false, so gated content stays off.</summary>
public sealed class DialoguePlayer(string contentRoot, string script, Func<string, bool> setting, Func<string, double> variable)
{
    private readonly List<ContentFile> _files = Directory.Exists(contentRoot) ? ContentScanner.Scan(contentRoot).ToList() : [];
    private readonly HashSet<string> _flags = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> _choices = new();
    private List<ScriptLine> _lines = [];
    private int _pos;

    public DialogueStep? Next()
    {
        if (_choices.Count > 0) return null;
        var commands = new List<Token>();

        for (int step = 0; step < 500; step++)
        {
            if (_pos >= _lines.Count && !StartBlock()) return null;
            var line = _lines[_pos++];
            if (line.Kind is not LineKind.Text || !Passes(line.Tokens)) continue;

            var words = new List<string>();
            string? jump = null;
            bool ask = false, end = false;

            foreach (var t in line.Tokens)
            {
                if (t.Kind is TokenKind.Word) words.Add(t.Raw);
                else if (t.Kind is TokenKind.Vocab) words.Add(Vocab(t, 0));
                else if (t.Kind is TokenKind.Command)
                {
                    switch (t.Name)
                    {
                        case "GOTO": jump = t.Arg; break;
                        case "ASK" or "COMMAND":
                            ask = true;
                            if (t.Arg.Length > 0) words.Add(Expand(t.Arg));
                            break;
                        case "FLAG" or "FLAGT": _flags.Add(t.Arg); break;
                        case "DELFLAG" or "DELFLAGT": _flags.Remove(t.Arg); break;
                        case "ENDSESSION": end = true; commands.Add(t); break;
                        default: commands.Add(t); break;
                    }
                }
            }

            if (ask) CollectChoices();
            if (jump is not null) Goto(jump);

            var text = string.Join(' ', words);
            if (text.Length > 0 || _choices.Count > 0 || end)
                return new DialogueStep(text, _choices.Keys.ToList(), commands);
        }
        return null;
    }

    public void Choose(string choice)
    {
        if (!_choices.TryGetValue(choice, out var target)) return;
        _pos = target;
        _choices.Clear();
    }

    private bool StartBlock()
    {
        var blocks = Load(ContentKind.Script, script, new()).ToList();
        if (blocks.Count == 0) return false;
        _lines = blocks[Random.Shared.Next(blocks.Count)];
        _pos = 0;
        return _lines.Count > 0;
    }

    private void Goto(string arg)
    {
        var targets = arg.Split(',');
        var label = targets[Random.Shared.Next(targets.Length)];
        var i = _lines.FindIndex(l => l.Kind == LineKind.Label && l.Label == label);
        _pos = i < 0 ? _lines.Count : i;
    }

    private void CollectChoices()
    {
        for (int i = _pos; i < _lines.Count; i++)
        {
            var line = _lines[i];
            if (line.Kind == LineKind.Button)
            {
                if (Passes(line.Tokens)) _choices.TryAdd(Expand(line.Label), i + 1);
            }
            else if (line.Tokens.Any(t => t.Name is "ASK" or "COMMAND")) break;
        }
    }
    
    private IEnumerable<List<ScriptLine>> Load(ContentKind kind, string name, HashSet<string> visited)
    {
        if (!visited.Add(name)) yield break;

        foreach (var file in _files.Where(f => f.Kind == kind && f.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            var parsed = ScriptParser.ParseFile(file.Path);
            var start = parsed.Blocks.Where(b => b.IsStart && Passes(b.Header)).SelectMany(b => b.Lines).ToList();
            var end = parsed.Blocks.Where(b => b.IsEnd && Passes(b.Header)).SelectMany(b => b.Lines).ToList();

            foreach (var b in parsed.Blocks.Where(b => !b.IsStart && !b.IsEnd && Passes(b.Header)))
                yield return [.. start, .. b.Lines, .. end];

            foreach (var extended in parsed.Extends)
                foreach (var block in Load(kind, extended, visited))
                    yield return block;
        }
    }

    private string Vocab(Token token, int depth)
    {
        var suffix = token.Raw[(token.Name.Length + 1)..];
        if (depth > 4) return token.Name + suffix;

        var options = Load(ContentKind.Vocab, token.Name, new())
            .SelectMany(b => b)
            .Where(l => l.Kind == LineKind.Text && Passes(l.Tokens))
            .ToList();

        if (options.Count == 0) return token.Name + suffix;
        var pick = options[Random.Shared.Next(options.Count)];
        return string.Join(' ', pick.Tokens
            .Where(t => t.Kind is TokenKind.Word or TokenKind.Vocab)
            .Select(t => t.Kind == TokenKind.Vocab ? Vocab(t, depth + 1) : t.Raw)) + suffix;
    }

    private string Expand(string text) => 
    (
        string.Join(' ', text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => w.StartsWith('@') ? Vocab(TokenClassifier.Classify(w, false), 0) : w))
    );

    private bool Passes(IReadOnlyList<Token> tokens) =>
    (
        tokens.Where(t => t.Kind == TokenKind.Guard).All(t => t.Name switch
        {
            "ISSETTING" => setting(t.Arg),
            "ISNOSETTING" => !setting(t.Arg),
            "ISFLAG" or "ISFLAGT" => _flags.Contains(t.Arg),
            "ISNOFLAG" or "ISNOFLAGT" => !_flags.Contains(t.Arg),
            "CHANCE" => int.TryParse(t.Arg, out var p) && Random.Shared.Next(100) <= p,
            "V" => Compare(t.Arg),
            _ => false
        })
    );

    // arg looks like ">3:denied"
    private bool Compare(string arg)
    {
        var parts = arg[1..].Split(':');
        var expected = double.Parse(parts[0], CultureInfo.InvariantCulture);
        var actual = variable(parts[1]);
        return arg[0] switch { '>' => actual > expected, '<' => actual < expected, _ => actual == expected };
    }

}
