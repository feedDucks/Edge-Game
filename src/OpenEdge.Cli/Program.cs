using OpenEdge.Core.Scripting;
using OpenEdge.Core.State;

return args.FirstOrDefault() switch
{
    "import" => RunImport(args),
    "lint" => RunLint(args),
    _ => Usage(),
};

static int Usage()
{
    Console.WriteLine("openedge import --from <old install dir> [--db <path>]\nopenedge lint <content dir>");
    return 1;
}

static string? Opt(string[] a, string name)
{
    var i = Array.IndexOf(a, name);
    return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
}

static int RunImport(string[] a)
{
    var from = Opt(a, "--from");
    if (from is null) return Usage();
    var dbPath = Opt(a, "--db") ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OpenEdge", "openedge.db");

    var db = new Db(dbPath);
    new Migrator(db).Migrate();
    var r = LegacyImporter.Import(from, SettingsRegistry.Load(db), new FlagStore(db), new VarStore(db));

    Console.WriteLine($"Source:   {r.SourceDir}\nDatabase: {dbPath}");
    Console.WriteLine($"Settings {r.Settings}, flags {r.Flags}, vars {r.Vars}, options {r.Options}");
    foreach (var s in r.Skipped) Console.WriteLine($"  not imported yet: {s}");
    foreach (var w in r.Warnings) Console.WriteLine($"  warning: {w}");
    return 0;
}

static int RunLint(string[] a)
{
    var root = a.Length > 1 ? a[1] : null;
    if (root is null || !Directory.Exists(root)) return Usage();

    var known = SettingsRegistry.LoadDefinitions().Select(d => d.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
    var files = ContentScanner.Scan(root).ToList();
    var extendable = files.Select(f => (f.Kind, f.Name.ToLowerInvariant())).ToHashSet();
    int errors = 0, warnings = 0;

    foreach (var f in files)
    {
        var parsed = ScriptParser.ParseFile(f.Path);
        var diags = parsed.Diagnostics.Concat(ScriptLinter.Lint(parsed, known)).ToList();
        foreach (var ex in parsed.Extends.Where(x => !extendable.Contains((f.Kind, x.ToLowerInvariant()))))
            diags.Add(new Diagnostic(Severity.Error, "missing-extends", $"EXTENDS target '{ex}' not found", 1));

        foreach (var d in diags.OrderBy(x => x.Line))
        {
            if (d.Severity == Severity.Error) errors++; else warnings++;
            Console.WriteLine($"{Path.GetRelativePath(root, f.Path)}:{d.Line}: {d.Severity.ToString().ToLowerInvariant()} {d.Code}: {d.Message}");
        }
    }
    Console.WriteLine($"{files.Count} files, {errors} errors, {warnings} warnings");
    return errors > 0 ? 1 : 0;
}