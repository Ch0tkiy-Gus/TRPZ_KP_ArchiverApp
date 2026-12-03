using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace ArchiverApp.Compression
{
    public static class ArchiveEntryHelper
    {
        public static CompressionLevel MapCompressionLevel(int level) => level switch
        {
            1 => CompressionLevel.Fastest,
            3 => CompressionLevel.SmallestSize,
            _ => CompressionLevel.Optimal
        };

        public static List<(string FullPath, string EntryName)> CollectEntries(IEnumerable<string> paths)
        {
            var result = new List<(string FullPath, string EntryName)>();

            foreach (var path in paths)
            {
                if (File.Exists(path))
                {
                    result.Add((path, Path.GetFileName(path)));
                }
                else if (Directory.Exists(path))
                {
                    string rootName = new DirectoryInfo(path).Name;
                    foreach (var file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
                    {
                        string relativePath = Path.GetRelativePath(path, file);
                        string entryName = Path.Combine(rootName, relativePath).Replace('\\', '/');
                        result.Add((file, entryName));
                    }
                }
            }

            return result;
        }
    }
}