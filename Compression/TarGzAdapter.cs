using System.Collections.Generic;
using ArchiverApp.Compression;

namespace ArchiverApp.Compression
{
    public class TarGzAdapter : ICompressionStrategy
    {
        private readonly LegacyTarGzLibrary _tarGzLib;

        public TarGzAdapter(LegacyTarGzLibrary tarGzLib)
        {
            _tarGzLib = tarGzLib;
        }

        public void Compress(List<string> files, string archivePath)
        {
            _tarGzLib.BuildTarGzip(files.ToArray(), archivePath, 6);
        }

        public void Extract(string archivePath, string destinationFolder)
        {
            _tarGzLib.ExtractTarGzip(archivePath, destinationFolder);
        }
    }
}
// адаптер щоб tar.gz працював через ICompressionStrategy