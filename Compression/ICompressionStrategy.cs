using System.Collections.Generic;

namespace ArchiverApp.Compression
{
    public interface ICompressionStrategy
    {
        void Compress(List<string> paths, string archivePath, int compressionLevel = 5);
        void Extract(string archivePath, string destinationFolder);
    }
}
// спільний інтерфейс для всіх форматів архівів
