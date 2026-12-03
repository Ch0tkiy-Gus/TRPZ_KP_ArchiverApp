using System.Collections.Generic;

namespace ArchiverApp.Compression
{
    public class TarGzAdapter : ICompressionStrategy
    {
        private readonly LegacyTarGzLibrary _tarGzLib;

        public TarGzAdapter(LegacyTarGzLibrary tarGzLib)
        {
            _tarGzLib = tarGzLib;
        }

        public void Compress(List<string> paths, string archivePath, int compressionLevel = 2)
        {
            _tarGzLib.BuildTarGzip(paths.ToArray(), archivePath, compressionLevel);
        }

        public void Extract(string archivePath, string destinationFolder)
        {
            _tarGzLib.ExtractTarGzip(archivePath, destinationFolder);
        }
    }
}
// адаптер щоб tar.gz працював через ICompressionStrategy