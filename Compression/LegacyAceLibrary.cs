using System.IO;
using System.IO.Compression;

namespace ArchiverApp.Compression
{
    public class LegacyAceLibrary
    {
        public void PackToAce(string[] sourceFiles, string outputFile, int compressionLevel = 5)
        {
            if (File.Exists(outputFile))
                File.Delete(outputFile);

            var level = ArchiveEntryHelper.MapCompressionLevel(compressionLevel);
            var entries = ArchiveEntryHelper.CollectEntries(sourceFiles);

            using (var zip = ZipFile.Open(outputFile, ZipArchiveMode.Create))
            {
                foreach (var (fullPath, entryName) in entries)
                {
                    zip.CreateEntryFromFile(fullPath, entryName, level);
                }
            }
        }

        public void UnpackAce(string archiveFile, string outputDir)
        {
            Directory.CreateDirectory(outputDir);
            ZipFile.ExtractToDirectory(archiveFile, outputDir, overwriteFiles: true);
        }
    }
}