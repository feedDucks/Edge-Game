using System;
using System.Collections.Generic;
using System.Text;

namespace OpenEdge.Core.State
{
    public enum SettingKind { Toggle, Numeric, Text }

    public sealed record SettingDefinition(string Key, string Label, SettingKind Kind, string? Parent, string? LegacyOn, string? LegacyOff, string? ValueKey, bool QueueableAsk, IReadOnlyList<string> Aliases);
}
