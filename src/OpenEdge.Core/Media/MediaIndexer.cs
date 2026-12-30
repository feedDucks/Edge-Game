using System;
using OpenEdge.Core.State;
using Dapper;

namespace OpenEdge.Core.Media;

public sealed record IndexResult(int Added, int Updated, int Missing, int Moved);

public sealed class MediaIndexer(Db db)
{
    private sealed record Found(string Rel, string Dir, string Full, string Name, MediaKind Kind, long Size, long MTime);

    public IndexResult Scan(string sourceId)
    {
        using var c = db.Open();
        var src = c.QuerySingle<(string Root, long Images, long Videos)>(
            "SELECT root, images, videos FROM source WHERE id=@sourceId AND enabled=1", new { sourceId });
        var rules = c.Query<(string Rel, long Inc)>("SELECT rel_path, included FROM folder_rule WHERE source_id=@sourceId", new { sourceId })
            .Select(r => new FolderRule(r.Rel, r.Inc == 1)).ToList();

        var found = Enumerate(src.Root, rules, src.Images == 1, src.Videos == 1).ToList();
        var existing = c.Query<(string Id, string Rel, long Size, long MTime, string? Fp, long Missing)>(
            "SELECT id, rel_path, size, mtime, quick_fp, missing FROM media WHERE source_id=@sourceId", new { sourceId })
            .ToDictionary(x => x.Rel, StringComparer.OrdinalIgnoreCase);

        int added = 0, updated = 0, moved = 0;
        using var tx = c.BeginTransaction();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var newFiles = new List<Found>();

        foreach (var f in found)
        {
            seen.Add(f.Rel);
            if (!existing.TryGetValue(f.Rel, out var e)) { newFiles.Add(f); continue; }
            if (e.Size != f.Size || e.MTime != f.MTime || e.Missing == 1)
            {
                c.Execute("UPDATE media SET size=@Size, mtime=@MTime, quick_fp=NULL, width=NULL, height=NULL, missing=0 WHERE id=@id",
                    new { f.Size, f.MTime, id = e.Id }, tx);
                updated++;
            }
        }

        // Rows no longer present: candidates for move detection.
        var gone = existing.Values.Where(e => !seen.Contains(e.Rel) && e.Missing == 0).ToList();
        foreach (var f in newFiles)
        {
            var cand = gone.Where(g => g.Size == f.Size).ToList();
            string? matchId = null;
            if (cand.Count > 0)
            {
                var fp = Fingerprint.Quick(f.Full, f.Size);
                var hits = cand.Where(g => g.Fp is { Length: > 0 } && g.Fp == fp).ToList();
                if (hits.Count == 1) matchId = hits[0].Id;
            }

            if (matchId is not null)
            {
                c.Execute("""
                    INSERT OR IGNORE INTO media_alias(media_id, source_id, rel_path)
                    SELECT id, source_id, rel_path FROM media WHERE id=@matchId
                    """, new { matchId }, tx);
                c.Execute("UPDATE media SET rel_path=@Rel, dir=@Dir, file_name=@Name, size=@Size, mtime=@MTime, missing=0 WHERE id=@matchId",
                    new { f.Rel, f.Dir, f.Name, f.Size, f.MTime, matchId }, tx);
                gone.RemoveAll(g => g.Id == matchId);
                moved++;
            }
            else
            {
                c.Execute("""
                    INSERT INTO media(id, source_id, rel_path, dir, file_name, kind, size, mtime, added_at)
                    VALUES (@id, @sourceId, @Rel, @Dir, @Name, @k, @Size, @MTime, @now)
                    """, new { id = Guid.NewGuid().ToString("N"), sourceId, f.Rel, f.Dir, f.Name, k = (int)f.Kind, f.Size, f.MTime, now = DateTime.UtcNow.ToString("o") }, tx);
                added++;
            }
        }

        foreach (var g in gone)
            c.Execute("UPDATE media SET missing=1 WHERE id=@id", new { id = g.Id }, tx);

        tx.Commit();
        return new IndexResult(added, updated, gone.Count, moved);
    }

    /// <summary>Fingerprints tagged or all unfingerprinted media in the background so moves can be recovered later.</summary>
    public int BackfillFingerprints(int batch = 500)
    {
        using var c = db.Open();
        var rows = c.Query<(string Id, string Root, string Rel, long Size)>("""
            SELECT m.id, s.root, m.rel_path, m.size FROM media m JOIN source s ON s.id=m.source_id
            WHERE m.quick_fp IS NULL AND m.missing=0 LIMIT @batch
            """, new { batch }).ToList();
        foreach (var r in rows)
        {
            var fp = Fingerprint.Quick(Path.Combine(r.Root, r.Rel.Replace('/', Path.DirectorySeparatorChar)), r.Size) ?? "";
            c.Execute("UPDATE media SET quick_fp=@fp WHERE id=@id", new { fp, id = r.Id });
        }
        return rows.Count;
    }

    private static IEnumerable<Found> Enumerate(string root, IReadOnlyList<FolderRule> rules, bool images, bool videos)
    {
        if (!Directory.Exists(root)) yield break;
        var opts = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.System };
        foreach (var full in Directory.EnumerateFiles(root, "*", opts))
        {
            var kind = MediaKinds.FromExtension(Path.GetExtension(full));
            if (kind is null) continue;
            if (kind is MediaKind.Image or MediaKind.Gif ? !images : !videos) continue;

            var rel = Path.GetRelativePath(root, full).Replace('\\', '/');
            var dir = FolderRules.Norm(Path.GetDirectoryName(rel));
            if (!FolderRules.IsIncluded(rules, dir)) continue;

            FileInfo fi;
            try { fi = new FileInfo(full); } catch { continue; }
            yield return new Found(rel, dir, full, fi.Name, kind.Value, fi.Length, fi.LastWriteTimeUtc.Ticks);
        }
    }
}
