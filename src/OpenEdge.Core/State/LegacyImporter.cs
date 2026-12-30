using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace OpenEdge.Core.State
{
    public sealed class ImportReport
    {
        public string SourceDir = "";
        public int Flags, Vars, Settings, Options;
        public List<string> Skipped = new();
        public List<string> Warnings = new();
    }

    public static class LegacyImporter
    {
        private static readonly string[] Roots = { "", "Data", Path.Combine("runtime", "local", "app") };
        private static readonly string[] NotYetImported = { "tasks.txt", "tags.txt", "tagGroups.txt", "media-sources.json", "media-tag-index.json", "btDevices.txt", "mod-load-order.json" };

        private sealed class Patch { public bool? Enabled; public bool? Answered; public string? Value; }

        public static string? FindDataDir(string dir) => Roots.Select(r => Path.Combine(dir, r)).FirstOrDefault(d => Directory.Exists(Path.Combine(d, "flags"))               || 
                                                                                                                     File.Exists(Path.Combine(d, "compatibility-state.json")) ||
                                                                                                                     File.Exists(Path.Combine(d, "options.txt")));

        public static ImportReport Import(string dir, SettingsRegistry settings, FlagStore flags, VarStore vars)
        {
            var data = FindDataDir(dir) ?? throw new DirectoryNotFoundException($"No flags/, compatibility-state.json or options.txt under '{dir}'.");
            var report = new ImportReport { SourceDir = data };
            var patches = new Dictionary<string, Patch>(StringComparer.OrdinalIgnoreCase);
            string? askQueue = null;

            foreach (var (name, value) in ReadEntries(data))
            {
                if (name.Equals("settings.askQueue", StringComparison.OrdinalIgnoreCase)) { askQueue = value; continue; }
                if (name.StartsWith("settings.", StringComparison.OrdinalIgnoreCase))
                {
                    int dot = name.LastIndexOf('.');
                    if (dot <= "settings.".Length) continue;
                    var key = name["settings.".Length..dot];
                    var field = name[(dot + 1)..];
                    if (!patches.TryGetValue(key, out var p)) patches[key] = p = new Patch();
                    switch (field.ToLowerInvariant())
                    {
                        case "enabled": p.Enabled = bool.TryParse(value, out var e) ? e : null; break;
                        case "answered": p.Answered = bool.TryParse(value, out var a) ? a : null; break;
                        case "value": p.Value = value; break;
                    }
                    continue;
                }

                if (settings.TryMapLegacyFlag(name, out var def, out var on))
                {
                    settings.SetEnabled(def.Key, on);
                    report.Settings++;
                }
                else if (settings.TryMapLegacyValue(name, out var vdef))
                {
                    if (vdef.Kind == SettingKind.Numeric)
                    {
                        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)) settings.SetNum(vdef.Key, n);
                        else report.Warnings.Add($"{name}: '{value}' is not an integer");
                    }
                    else settings.SetText(vdef.Key, value);
                    vars.Set(name, value);
                    report.Settings++;
                }
                else if (TryParseLegacyDate(value, out var at)) { flags.Set(name, at); report.Flags++; }
                else { vars.Set(name, value); report.Vars++; }
            }

            foreach (var (key, p) in patches)
            {
                var def = settings.Find(key);
                if (def is null) { report.Warnings.Add($"settings.{key}: unknown setting"); continue; }
                long? num = null; string? text = null;
                if (p.Value is not null)
                {
                    if (def.Kind == SettingKind.Numeric && long.TryParse(p.Value, out var n)) num = n; else text = p.Value;
                }
                settings.Restore(def.Key, p.Enabled, p.Answered, num, text);
                report.Settings++;
            }

            if (!string.IsNullOrWhiteSpace(askQueue))
                foreach (var k in askQueue.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    settings.QueueAsk(k);

            var options = Path.Combine(data, "options.txt");
            if (File.Exists(options))
            {
                var line = File.ReadLines(options).FirstOrDefault() ?? "";
                foreach (var pair in line.Split('|', StringSplitOptions.RemoveEmptyEntries))
                {
                    var kv = pair.Split(':', 2);
                    if (kv.Length == 2) { vars.Set("opt." + kv[0], kv[1]); report.Options++; }
                }
            }

            report.Skipped.AddRange(NotYetImported.Where(f => File.Exists(Path.Combine(data, f))));
            return report;
        }

        private static Dictionary<string, string> ReadEntries(string data)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var flagsDir = Path.Combine(data, "flags");
            if (Directory.Exists(flagsDir))
                foreach (var f in Directory.GetFiles(flagsDir, "*.txt", SearchOption.TopDirectoryOnly))
                    d[Path.GetFileNameWithoutExtension(f)] = File.ReadAllText(f).Trim();

            var state = Path.Combine(data, "compatibility-state.json");
            if (File.Exists(state))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(state));
                if (doc.RootElement.TryGetProperty("PersistentEntries", out var pe))
                    foreach (var p in pe.EnumerateObject()) d[p.Name] = p.Value.GetString()?.Trim() ?? "";
            }
            return d;
        }

        private static bool TryParseLegacyDate(string v, out DateTime utc)
        {
            utc = default;
            if (v.Length < 8) return false;
            if (!DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt) &&
                !DateTime.TryParse(v, CultureInfo.CurrentCulture, DateTimeStyles.None, out dt)) return false;
            utc = DateTime.SpecifyKind(dt, DateTimeKind.Local).ToUniversalTime();
            return true;
        }
    }
}
