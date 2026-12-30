using System;
using System.Collections.Generic;
using System.Text;

namespace OpenEdge.Core
{
    public static class AppPaths
    {
        public static string DataDir => Environment.GetEnvironmentVariable("OPENEDGE_DATA") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OpenEdge");
        public static string DbFile => Path.Combine(DataDir, "openedge.db");
        public static string ThumbDir => Path.Combine(DataDir, "cache", "thumbs");
    }
}
