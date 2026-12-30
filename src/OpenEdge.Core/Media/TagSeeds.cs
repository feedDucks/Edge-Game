using System;

namespace OpenEdge.Core.Media;

public sealed record TagSeed(string Name, string Category, int? ExclusiveGroup, string? Hint = null);

public static class TagSeeds
{
    private static IEnumerable<TagSeed> Cat(string cat, int? group, params string[] names) => names.Select(n => new TagSeed(n, cat, group));

    public static IReadOnlyList<TagSeed> All { get; } = new[]
    {
        Cat("Expressions", 2, "Glaring", "Smiling", "Smirking", "Deadpan", "Ahegao", "Annoyed", "Surprise", "Horny"),
        Cat("Nudity", 1, "Nude", "Suggestive", "Fully-Clothed", "Censored"),
        Cat("Group Size", 3, "Solo", "Duo", "Threesome", "Group"),
        Cat("Gender", null, "Girl(s)", "Futa(s)", "Non-Binary(s)", "Guy(s)"),
        new[]
        {
            new TagSeed("Caption", "Special", null, "Not shown normally; may be shown longer during edges"),
            new TagSeed("Loop", "Special", null, "Video loops instead of picking a new one"),
            new TagSeed("From Beginning", "Special", null, "Video always starts at 0:00"),
            new TagSeed("Shows-Instructor", "Special", null, "Shows the instructor"),
        },
        Cat("Audio", 5, "Always Mute", "Always Audio"),
        Cat("Mixing", 6, "Reduce Volume", "Increase Volume"),
        Cat("Genre", null, "Femdom", "Maledom", "Masturbation", "Vanilla-Sex", "Anal", "Double-Penetration",
            "Cunnilingus", "Blowjob", "Thighjob", "Footjob", "Handjob", "Boobjob", "Nipple-Play", "CBT",
            "Bondage", "SPH", "Chastity", "T&D", "POV", "Femboy", "MILF", "Cuckold", "Hypnosis",
            "Humiliation", "Lesbian", "Gay"),
        Cat("Focus", null, "Boobs", "Ass", "Mouth", "Cock", "Feet", "Hands", "Pussy", "Armpits",
            "Thighs", "Midriff", "Cum", "Cropped"),
        Cat("Tools", null, "Dildo", "Plug", "Strap-on", "Collar", "Leash", "Gag"),
    }.SelectMany(x => x).ToList();
}
