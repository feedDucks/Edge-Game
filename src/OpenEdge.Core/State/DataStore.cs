using Dapper;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OpenEdge.Core.State
{
    public sealed class FlagStore(Db db)
    {
        private static string N(string name) => name.Trim().ToLowerInvariant();

        public bool Has(string name)
        {
            using var c = db.Open();
            return c.ExecuteScalar<long>("SELECT COUNT(1) FROM flags WHERE \"key\" = @k", new { k = N(name) }) > 0;
        }

        public DateTime? SetAtUtc(string name)
        {
            using var c = db.Open();
            var s = c.ExecuteScalar<string?>("SELECT set_at FROM flags WHERE \"key\" = @k", new { k = N(name) });
            return s is null ? null : DateTime.Parse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }

        public TimeSpan? Age(string name) => SetAtUtc(name) is { } t ? DateTime.UtcNow - t : null;

        public void Set(string name, DateTime? atUtc = null)
        {
            using var c = db.Open();
            c.Execute("INSERT OR REPLACE INTO flags(\"key\", set_at) VALUES (@k, @t)",
                new { k = N(name), t = (atUtc ?? DateTime.UtcNow).ToString("o", CultureInfo.InvariantCulture) });
        }

        public void Delete(string name)
        {
            using var c = db.Open();
            c.Execute("DELETE FROM flags WHERE \"key\" = @k", new { k = N(name) });
        }
    }

    public sealed class VarStore(Db db)
    {
        private static string N(string name) => name.Trim().ToLowerInvariant();

        public string? Get(string name)
        {
            using var c = db.Open();
            return c.ExecuteScalar<string?>("SELECT value FROM vars WHERE \"key\" = @k", new { k = N(name) });
        }

        public string GetOr(string name, string fallback) => Get(name) is { Length: > 0 } v ? v : fallback;

        public int GetInt(string name, int fallback = 0) =>
            int.TryParse(Get(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : fallback;

        public void Set(string name, string value)
        {
            using var c = db.Open();
            c.Execute("INSERT OR REPLACE INTO vars(\"key\", value) VALUES (@k, @v)", new { k = N(name), v = value });
        }

        public int Add(string name, int delta)
        {
            var n = GetInt(name) + delta;
            Set(name, n.ToString(CultureInfo.InvariantCulture));
            return n;
        }

        public void Delete(string name)
        {
            using var c = db.Open();
            c.Execute("DELETE FROM vars WHERE \"key\" = @k", new { k = N(name) });
        }
    }

    public sealed class SessionFlags
    {
        private readonly HashSet<string> _set = new(StringComparer.OrdinalIgnoreCase);
        public bool Has(string name) => _set.Contains(name);
        public void Set(string name) => _set.Add(name);
        public void Delete(string name) => _set.Remove(name);
        public void Clear() => _set.Clear();
        public IReadOnlyCollection<string> Snapshot() => _set.ToList();
    }
}
