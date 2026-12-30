using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace OpenEdge.Core.Media
{
    public static class Fingerprint
    {
        public static string? Quick(string path, long size)
        {
            try
            {
                using var sha = SHA256.Create();
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                int sample = (int)Math.Min(65536, size);
                var buf = new byte[sample];
                fs.ReadExactly(buf);
                sha.TransformBlock(buf, 0, sample, null, 0);
                if (size > sample)
                {
                    fs.Position = Math.Max(0, size - sample);
                    fs.ReadExactly(buf);
                    sha.TransformBlock(buf, 0, sample, null, 0);
                }
                var tail = BitConverter.GetBytes(size);
                sha.TransformFinalBlock(tail, 0, tail.Length);
                return Convert.ToHexString(sha.Hash!);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
        }
    }
}
