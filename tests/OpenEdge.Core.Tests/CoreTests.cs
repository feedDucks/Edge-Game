using FluentAssertions;
using Microsoft.Data.Sqlite;
using OpenEdge.Core.Scripting;
using OpenEdge.Core.State;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OpenEdge.Core.Tests
{
    public class ScriptParserTests
    {
        private static readonly HashSet<string> Known = new(StringComparer.OrdinalIgnoreCase) { "sph" };

        [Fact]
        public void Parses_header_body_and_resolves_labels()
        {
            var f = ScriptParser.Parse("t", "ISSETTING:sph V>3:denied\n{\nhello @subTitle\nASK: ok?\n[@yes]\nGOTO:end\n(end)\n}");
            f.Blocks.Should().ContainSingle();
            f.Blocks[0].Header.Should().HaveCount(2);
            ScriptLinter.Lint(f, Known).Should().BeEmpty();
        }

        [Fact]
        public void Reports_missing_label_and_unknown_command()
        {
            var d = ScriptLinter.Lint(ScriptParser.Parse("t", "{\nGOTO:nowhere\nFOO:bar\n}"), Known);
            d.Should().Contain(x => x.Code == "missing-label");
            d.Should().Contain(x => x.Code == "unknown-command");
        }
    }

    public sealed class StateTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "oe-" + Guid.NewGuid().ToString("N"));
        private readonly Db _db;

        public StateTests()
        {
            Directory.CreateDirectory(_dir);
            _db = new Db(Path.Combine(_dir, "t.db"));
            new Migrator(_db).Migrate();
        }

        public void Dispose()
        {
            SqliteConnection.ClearAllPools();
            try { Directory.Delete(_dir, true); } catch { }
        }

        [Fact]
        public void Settings_answered_declined_and_queue()
        {
            var s = SettingsRegistry.Load(_db);
            s.IsAnswered("sph").Should().BeFalse();
            s.SetEnabled("sph", false);
            s.IsDeclined("sph").Should().BeTrue();

            s.QueueAsk("virgin");
            s.QueueAsk("plug"); // not queueable
            s.QueuedAsks().Should().Equal("virgin");
        }

        [Fact]
        public void Importer_maps_legacy_flags_values_and_dates()
        {
            var legacy = Path.Combine(_dir, "old");
            Directory.CreateDirectory(Path.Combine(legacy, "flags"));
            var now = DateTime.Now.ToString(CultureInfo.InvariantCulture);
            File.WriteAllText(Path.Combine(legacy, "flags", "humiliation.txt"), now);
            File.WriteAllText(Path.Combine(legacy, "flags", "sphNo.txt"), now);
            File.WriteAllText(Path.Combine(legacy, "flags", "failedSessionEnd.txt"), now);
            File.WriteAllText(Path.Combine(legacy, "flags", "favor.txt"), "5");

            var s = SettingsRegistry.Load(_db);
            var flags = new FlagStore(_db);
            var vars = new VarStore(_db);
            LegacyImporter.Import(legacy, s, flags, vars);

            s.IsEnabled("humiliation").Should().BeTrue();
            s.IsDeclined("sph").Should().BeTrue();
            vars.GetInt("favor").Should().Be(5);
            flags.Has("failedSessionEnd").Should().BeTrue();
        }
    }
}
