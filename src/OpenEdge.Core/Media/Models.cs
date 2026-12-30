using System;
using System.Collections.Generic;
using System.Text;

namespace OpenEdge.Core.Media
{
    public enum MediaKind { Image = 0, Video = 1, Gif = 2 }

    public sealed record MediaSource(string Id, string Name, string Root, bool Enabled, bool Images, bool Videos, int SortOrder);
    public sealed record FolderRule(string RelPath, bool Included);

    public sealed record MediaItem(string Id, string SourceId, string RelPath, string FullPath, string FileName, MediaKind Kind, long Size, long MTimeTicks, int? Width, int? Height, long? DurationMs, bool Missing)
    {
        public bool IsLandscape => Width is { } w && Height is { } h && h > 0 && (double)w / h > 1.1;
    }

    public sealed record MediaProbeResult(int Width, int Height, long? DurationMs);
    public interface IMediaProbe { MediaProbeResult? Probe(string fullPath, MediaKind kind); }

    public static class MediaKinds
    {
        private static readonly HashSet<string> Images = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".bmp", ".webp" };
        private static readonly HashSet<string> Videos = new(StringComparer.OrdinalIgnoreCase) { ".mp4", ".mpeg", ".mp3", ".wmv", ".webm", ".mkv", ".mov", ".m4v" };

        public static MediaKind? FromExtension(string ext) =>
            ext.Equals(".gif", StringComparison.OrdinalIgnoreCase) ? MediaKind.Gif :
            Images.Contains(ext) ? MediaKind.Image :
            Videos.Contains(ext) ? MediaKind.Video : null;
    }

    public static class FolderRules
    {
        public static string Norm(string? p) =>
            string.IsNullOrWhiteSpace(p) || p == "." ? "" : p.Replace('\\', '/').Trim('/');

        /// <summary>Most specific (longest) matching rule wins; default is included.</summary>
        public static bool IsIncluded(IReadOnlyList<FolderRule> rules, string relDir)
        {
            if (rules.Count == 0) return true;
            relDir = Norm(relDir);
            bool included = true; int best = -1;
            foreach (var r in rules)
            {
                var rp = Norm(r.RelPath);
                bool match = rp.Length == 0 || relDir.Equals(rp, StringComparison.OrdinalIgnoreCase)
                             || relDir.StartsWith(rp + "/", StringComparison.OrdinalIgnoreCase);
                if (match && rp.Length > best) { best = rp.Length; included = r.Included; }
            }
            return included;
        }
    }
}
