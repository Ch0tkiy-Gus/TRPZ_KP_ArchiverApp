// LegacyTarGzLibrary.cs
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;

namespace ArchiverApp.Compression
{
    public class LegacyTarGzLibrary
    {
        public void BuildTarGzip(string[] sourceFiles, string outputFile, int compressionLevel = 5)
        {
            if (File.Exists(outputFile))
                File.Delete(outputFile);

            var level = ArchiveEntryHelper.MapCompressionLevel(compressionLevel);
            var entries = ArchiveEntryHelper.CollectEntries(sourceFiles);

            using var fileStream = File.Create(outputFile);
            using var gzipStream = new GZipStream(fileStream, level);
            using var tarWriter = new TarWriter(gzipStream);

            foreach (var (fullPath, entryName) in entries)
            {
                tarWriter.WriteEntry(fullPath, entryName);
            }
        }

        public void ExtractTarGzip(string archiveFile, string outputDir)
        {
            Directory.CreateDirectory(outputDir);

            using var fileStream = File.OpenRead(archiveFile);
            using var gzipStream = new GZipStream(fileStream, CompressionMode.Decompress);
            TarFile.ExtractToDirectory(gzipStream, outputDir, overwriteFiles: true);
        }
    }
}
// стороння бібліотека для tar.gz