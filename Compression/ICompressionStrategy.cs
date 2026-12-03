using System.Collections.Generic;

namespace ArchiverApp.Compression
{
    // спільний інтерфейс для всіх форматів архівів
    public interface ICompressionStrategy
    {
        void Compress(List<string> files, string archivePath);
        void Extract(string archivePath, string destinationFolder);
    }
}