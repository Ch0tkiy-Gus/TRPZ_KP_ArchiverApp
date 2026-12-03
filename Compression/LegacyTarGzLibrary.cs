using System.Formats.Tar;
using System.IO;
using System.IO.Compression;

namespace ArchiverApp.Compression
{
    public class LegacyTarGzLibrary
    {
        public void BuildTarGzip(string[] files, string outputFile, int compressionLevel)
        {
            if (File.Exists(outputFile))
            {
                File.Delete(outputFile);
            }

            using (var fileStream = File.Create(outputFile))
            using (var gzipStream = new GZipStream(fileStream, CompressionMode.Compress))
            using (var tarWriter = new TarWriter(gzipStream))
            {
                foreach (var file in files)
                {
                    if (File.Exists(file))
                    {
                        tarWriter.WriteEntry(file, Path.GetFileName(file));
                    }
                }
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