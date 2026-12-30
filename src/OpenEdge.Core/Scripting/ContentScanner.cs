using System;
using System.Collections.Generic;
using System.Text;

namespace OpenEdge.Core.Scripting
{
    public enum ContentKind { Script, Vocab }
    public sealed record ContentFile(string Path, string Pack, ContentKind Kind, string Layer, string Name);

    public static class ContentScanner
    {
        /// <summary>Finds &lt;pack&gt;/(Scripts|Vocab)/(Base|Extend)/name.txt files under root.</summary>
        public static IEnumerable<ContentFile> Scan(string root)
        {
            foreach (var f in Directory.EnumerateFiles(root, "*.txt", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(root, f).Split(Path.DirectorySeparatorChar);
                if (rel.Length < 3) continue;

                ContentKind? kind =
                    rel[^3].Equals("Scripts", StringComparison.OrdinalIgnoreCase) ? ContentKind.Script :
                    rel[^3].Equals("Vocab", StringComparison.OrdinalIgnoreCase) ? ContentKind.Vocab : null;
                var layer = rel[^2];
                if (kind is null ||
                    !(layer.Equals("Base", StringComparison.OrdinalIgnoreCase) || layer.Equals("Extend", StringComparison.OrdinalIgnoreCase)))
                    continue;

                yield return new ContentFile(f, rel.Length >= 4 ? rel[^4] : "", kind.Value, layer, Path.GetFileNameWithoutExtension(f));
            }
        }
    }
}
