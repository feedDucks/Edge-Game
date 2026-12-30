using System;
using System.Collections.Generic;
using System.Text;

namespace OpenEdge.Core.Scripting
{
    public enum Severity { Info, Warning, Error }
    public sealed record Diagnostic(Severity Severity, string Code, string Message, int Line);

    public enum TokenKind { Word, Vocab, Guard, Command, Unknown }
    public sealed record Token(TokenKind Kind, string Name, string Arg, string Raw);

    public enum LineKind { Text, Label, Button, HypnoCue }
    /// <param name="Label">Label name for Label lines, button caption for Button lines.</param>
    public sealed record ScriptLine(LineKind Kind, int SourceLine, string Raw, IReadOnlyList<Token> Tokens, string Label = "");

    public sealed record Block(int SourceLine, IReadOnlyList<Token> Header, bool IsStart, bool IsEnd, IReadOnlyList<ScriptLine> Lines);

    public sealed record ScriptFile(string Path, IReadOnlyList<string> Extends, IReadOnlyList<Block> Blocks, IReadOnlyList<Diagnostic> Diagnostics);
}
