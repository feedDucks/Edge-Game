using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Data.Sqlite;

namespace OpenEdge.Core.State
{
    public sealed class Db
    {
        private readonly string connString;

        public Db(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            connString = $"Data Source={path}";
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "PRAGMA journal_mode=WAL";
            cmd.ExecuteNonQuery();

        }

        public SqliteConnection Open()
        {
            var c = new SqliteConnection(connString);
            c.Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "PRAGMA foreign_keys=ON";
            cmd.ExecuteNonQuery();
            return c;
        }
    }
}
