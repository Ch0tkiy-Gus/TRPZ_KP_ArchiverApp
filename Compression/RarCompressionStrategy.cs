using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace ArchiverApp.Compression
{
    public class RarCompressionStrategy : ICompressionStrategy
    {
        public void Compress(List<string> paths, string archivePath, int compressionLevel = 5)
        {
            if (File.Exists(archivePath))
                File.Delete(archivePath);

            var level = ArchiveEntryHelper.MapCompressionLevel(compressionLevel);
            var entries = ArchiveEntryHelper.CollectEntries(paths);

            using (var zip = ZipFile.Open(archivePath, ZipArchiveMode.Create))
            {
                foreach (var (fullPath, entryName) in entries)
                {
                    zip.CreateEntryFromFile(fullPath, entryName, level);
                }
            }
        }

        public void Extract(string archivePath, string destinationFolder)
        {
            Directory.CreateDirectory(destinationFolder);
            ZipFile.ExtractToDirectory(archivePath, destinationFolder, overwriteFiles: true);
        }
    }
}
// пакування в rar (імітація через zip-контейнер)