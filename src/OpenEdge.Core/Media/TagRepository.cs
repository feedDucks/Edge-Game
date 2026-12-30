using System;
using OpenEdge.Core.State;
using Dapper;

namespace OpenEdge.Core.Media;

public sealed class TagRepository(Db db)
{
    public void SeedBuiltins()
    {
        using var c = db.Open();
        using var tx = c.BeginTransaction();

        int order = 0;

        foreach (var t in TagSeeds.All)
        {
            c.Execute("""
                INSERT INTO tag(name, category, exclusive_group, sort_order, builtin, hint)
                VALUES (@Name, @Category, @ExclusiveGroup, @o, 1, @Hint)
                ON CONFLICT(name) DO UPDATE SET category=@Category, exclusive_group=@ExclusiveGroup, hint=@Hint
                """, new { t.Name, t.Category, t.ExclusiveGroup, t.Hint, o = order++ }, tx);
        }

        tx.Commit();
    }

    public long Ensure(string name, string category = "Custom")
    {
        using var c = db.Open();
        c.Execute("INSERT OR IGNORE INTO tag(name, category) VALUES (@name, @category)", new { name, category });
        return c.ExecuteScalar<long>("SELECT id FROM tag WHERE name = @name", new { name });
    }

    public IReadOnlyList<string> TagsOf(string mediaId)
    {
        using var c = db.Open();
        return c.Query<string>("""
            SELECT t.name FROM media_tag mt JOIN tag t ON t.id = mt.tag_id
            WHERE mt.media_id = @mediaId ORDER BY t.sort_order, t.name
            """, new { mediaId }).ToList();
    }

    /// <summary>Adds a tag; removes others in the same exclusive group.</summary>
    public void Add(IEnumerable<string> mediaIds, string tag)
    {
        using var c = db.Open();
        using var tx = c.BeginTransaction();
        var t = c.QuerySingle<(long Id, long? Grp)>("SELECT id, exclusive_group FROM tag WHERE name = @tag", new { tag });

        foreach (var id in mediaIds)
        {
            if (t.Grp is { } g)
                c.Execute("""
                    DELETE FROM media_tag WHERE media_id = @id AND tag_id IN
                    (SELECT id FROM tag WHERE exclusive_group = @g AND id <> @tid)
                    """, new { id, g, tid = t.Id }, tx);
            c.Execute("INSERT OR IGNORE INTO media_tag(media_id, tag_id) VALUES (@id, @tid)", new { id, tid = t.Id }, tx);
        }
        tx.Commit();
    }

    public void Remove(IEnumerable<string> mediaIds, string tag)
    {
        using var c = db.Open();
        using var tx = c.BeginTransaction();
        foreach (var id in mediaIds)
            c.Execute("DELETE FROM media_tag WHERE media_id = @id AND tag_id = (SELECT id FROM tag WHERE name = @tag)",
                new { id, tag }, tx);
        tx.Commit();
    }

    public void Clear(IEnumerable<string> mediaIds)
    {
        using var c = db.Open();
        using var tx = c.BeginTransaction();
        foreach (var id in mediaIds) c.Execute("DELETE FROM media_tag WHERE media_id = @id", new { id }, tx);
        tx.Commit();
    }

    /// <summary>Exact tag-set match, replacing Contains() substring matching from the old app.</summary>
    public IReadOnlyList<string> Query(IReadOnlyCollection<string> all, IReadOnlyCollection<string> none)
    {
        using var c = db.Open();
        var sql = "SELECT m.id FROM media m WHERE m.missing = 0";
        var p = new DynamicParameters();
        int i = 0;
        foreach (var t in all)
        {
            sql += $" AND EXISTS (SELECT 1 FROM media_tag mt JOIN tag t ON t.id=mt.tag_id WHERE mt.media_id=m.id AND t.name=@a{i})";
            p.Add($"a{i++}", t);
        }
        foreach (var t in none)
        {
            sql += $" AND NOT EXISTS (SELECT 1 FROM media_tag mt JOIN tag t ON t.id=mt.tag_id WHERE mt.media_id=m.id AND t.name=@a{i})";
            p.Add($"a{i++}", t);
        }
        return c.Query<string>(sql, p).ToList();
    }
}
