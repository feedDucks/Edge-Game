using Dapper;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace OpenEdge.Core.State
{
    internal sealed class SettingsFile { public List<SettingsFileEntry> Settings { get; set; } = new(); }

    internal sealed class SettingsFileEntry
    {
        public string Key { get; set; } = "";
        public string? Label { get; set; }
        public string? Kind { get; set; }
        public string? Parent { get; set; }
        public bool NoOff { get; set; }
        public bool Ask { get; set; }
        public List<string>? Aliases { get; set; }
    }

    internal sealed class SettingRow
    {
        public string Key { get; set; } = "";
        public long Enabled { get; set; }
        public long Answered { get; set; }
        public long? Num { get; set; }
        public string? Text { get; set; }
    }


    public sealed class SettingsRegistry
    {
        private readonly Db _db;
        private readonly Dictionary<string, SettingDefinition> _byKey = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, (SettingDefinition Def, bool On)> _legacyFlags = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SettingDefinition> _legacyValues = new(StringComparer.OrdinalIgnoreCase);

        public SettingsRegistry(Db db, IEnumerable<SettingDefinition> defs)
        {
            _db = db;
            foreach (var d in defs)
            {
                _byKey[d.Key] = d;
                if (d.LegacyOn is not null) _legacyFlags[d.LegacyOn] = (d, true);
                foreach (var a in d.Aliases) _legacyFlags[a] = (d, true);
                if (d.LegacyOff is not null) _legacyFlags[d.LegacyOff] = (d, false);
                if (d.ValueKey is not null) _legacyValues[d.ValueKey] = d;
            }
        }

        public static SettingsRegistry Load(Db db) => new(db, LoadDefinitions());

        public static IReadOnlyList<SettingDefinition> LoadDefinitions()
        {
            var asm = typeof(SettingsRegistry).Assembly;
            var name = asm.GetManifestResourceNames().Single(n => n.EndsWith("settings.json", StringComparison.OrdinalIgnoreCase));
            using var s = asm.GetManifestResourceStream(name)!;
            JsonSerializerOptions options = new() { PropertyNameCaseInsensitive = true };
            var file = JsonSerializer.Deserialize<SettingsFile>(s, options)!;
            return file.Settings.Select(j =>
            {
                var kind = Enum.Parse<SettingKind>(j.Kind ?? "Toggle", ignoreCase: true);
                bool toggle = kind == SettingKind.Toggle;
                return new SettingDefinition(j.Key, j.Label ?? j.Key, kind, j.Parent,
                    toggle ? j.Key : null,
                    toggle && !j.NoOff ? j.Key + "No" : null,
                    toggle ? null : j.Key,
                    j.Ask, j.Aliases ?? new());
            }).ToList();
        }

        public IReadOnlyCollection<SettingDefinition> Definitions => _byKey.Values;
        public SettingDefinition? Find(string key) => _byKey.GetValueOrDefault(key);
        private SettingDefinition Require(string key) => Find(key) ?? throw new KeyNotFoundException($"Unknown setting: {key}");

        public bool TryMapLegacyFlag(string name, out SettingDefinition def, out bool enabled)
        {
            if (_legacyFlags.TryGetValue(name, out var m)) { def = m.Def; enabled = m.On; return true; }
            def = null!; enabled = false; return false;
        }

        public bool TryMapLegacyValue(string name, out SettingDefinition def) => _legacyValues.TryGetValue(name, out def!);

        private SettingRow? Read(string key)
        {
            using var c = _db.Open();
            return c.QuerySingleOrDefault<SettingRow>(
                "SELECT \"key\", enabled, answered, num, text FROM settings WHERE \"key\" = @key",
                new { key = Require(key).Key });
        }

        public bool IsEnabled(string key) => Read(key)?.Enabled == 1;
        public bool IsAnswered(string key) => Read(key)?.Answered == 1;
        public bool IsDeclined(string key) => IsAnswered(key) && !IsEnabled(key);
        public int GetNum(string key, int fallback = 0) => Read(key)?.Num is long n ? (int)n : fallback;
        public string? GetText(string key) => Read(key)?.Text;

        public void SetEnabled(string key, bool enabled) => Restore(key, enabled, true, null, null);
        public void SetNum(string key, int value) => Restore(key, null, true, value, null);
        public void SetText(string key, string value) => Restore(key, null, true, null, value);

        public void Restore(string key, bool? enabled, bool? answered, long? num, string? text)
        {
            var def = Require(key);
            using var c = _db.Open();
            c.Execute("""
            INSERT INTO settings("key", kind, enabled, answered, num, text, parent)
            VALUES (@key, @kind, COALESCE(@enabled, 0), COALESCE(@answered, 0), @num, @text, @parent)
            ON CONFLICT("key") DO UPDATE SET
              enabled  = COALESCE(@enabled, enabled),
              answered = COALESCE(@answered, answered),
              num      = COALESCE(@num, num),
              text     = COALESCE(@text, text)
            """,
                new { key = def.Key, kind = def.Kind.ToString(), enabled = ToInt(enabled), answered = ToInt(answered), num, text, parent = def.Parent });
        }
        private static int? ToInt(bool? b) => b is null ? null : b.Value ? 1 : 0;

        public void Clear(string key)
        {
            using var c = _db.Open();
            c.Execute("DELETE FROM settings WHERE \"key\" = @key", new { key = Require(key).Key });
        }

        // ask queue
        public bool SupportsQueuedAsk(string key) => Find(key)?.QueueableAsk == true;

        public IReadOnlyList<string> QueuedAsks()
        {
            using var c = _db.Open();
            return c.Query<string>("SELECT \"key\" FROM ask_queue ORDER BY queued_at, rowid").ToList();
        }
        public bool IsAskQueued(string key) => QueuedAsks().Contains(Find(key)?.Key ?? key, StringComparer.OrdinalIgnoreCase);

        public void QueueAsk(string key)
        {
            var def = Find(key);
            if (def is null || !def.QueueableAsk || IsAnswered(def.Key)) return;
            using var c = _db.Open();
            c.Execute("INSERT OR IGNORE INTO ask_queue(\"key\", queued_at) VALUES (@k, @t)",
                new { k = def.Key, t = DateTime.UtcNow.ToString("o") });
        }

        public void DequeueAsk(string key)
        {
            using var c = _db.Open();
            c.Execute("DELETE FROM ask_queue WHERE \"key\" = @k", new { k = Find(key)?.Key ?? key });
        }
    }
}
