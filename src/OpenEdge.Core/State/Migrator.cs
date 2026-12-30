using Microsoft.Data.Sqlite;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace OpenEdge.Core.State
{
    public sealed class Migrator(Db db)
    {
        private static readonly Assembly Asm = typeof(Migrator).Assembly;

        private sealed record Migration(int Version, string Name, string Sql);

        public int Migrate()
        {
            using var c = db.Open();

            Exec(c, "CREATE TABLE IF NOT EXISTS schema_version (version INTEGER PRIMARY KEY)");
            int current = CurrentVersion(c);

            var pending = LoadMigrations().Where(m => m.Version > current).ToList();
            foreach (var m in pending)
            {
                using var tx = c.BeginTransaction();
                try
                {
                    using var cmd = c.CreateCommand();
                    cmd.Transaction = tx;
                    cmd.CommandText = m.Sql;
                    cmd.ExecuteNonQuery();

                    cmd.CommandText = "INSERT INTO schema_version (version) VALUES ($v)";
                    cmd.Parameters.AddWithValue("$v", m.Version);
                    cmd.ExecuteNonQuery();

                    tx.Commit();
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    throw new InvalidOperationException($"Migration {m.Name} failed", ex);
                }
                current = m.Version;
            }
            return current;
        }

        private static List<Migration> LoadMigrations()
        {
            List<Migration> migrations = new();

            foreach (var resource in Asm.GetManifestResourceNames().Where(n => n.EndsWith(".sql", StringComparison.OrdinalIgnoreCase)))
            {
                var parts = resource.Split('.');
                var file = parts[^2];
                int us = file.IndexOf('_');

                if (!int.TryParse(us < 0 ? file : file[..us], out int version))
                {
                    throw new InvalidOperationException($"Migration '{resource}' must start with a numeric version, e.g. 001_name.sql");
                }

                using var stream = Asm.GetManifestResourceStream(resource)!;
                using var reader = new StreamReader(stream);
                migrations.Add(new Migration(version, file, reader.ReadToEnd()));
            }

            var dup = migrations.GroupBy(m => m.Version).FirstOrDefault(g => g.Count() > 1);
            if (dup != null)
            {
                throw new InvalidOperationException($"Duplicate migration version {dup.Key} found in {string.Join(", ", dup.Select(m => m.Name))}");
            }

            return migrations.OrderBy(m => m.Version).ToList();
        }

        private static int CurrentVersion(SqliteConnection c)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT COALESCE(MAX(version), 0) FROM schema_version";
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        private static void Exec(SqliteConnection c, string command)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = command;
            cmd.ExecuteNonQuery();
        }
    }
}
