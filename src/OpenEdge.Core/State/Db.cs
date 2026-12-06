using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Data.Sqlite;

namespace OpenEdge.Core.State
{
    public sealed class Db
    {
        private readonly string __connString;

        public Db(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            __connString = $"Data Source={path};Cache=Shared";
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON";
            cmd.ExecuteNonQuery();

        }

        public SqliteConnection Open()
        {
            var c = new SqliteConnection(__connString);
            c.Open();
            return c;
        }
    }
}
