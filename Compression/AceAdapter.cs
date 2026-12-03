using System.Collections.Generic;

namespace ArchiverApp.Compression
{
    public class AceAdapter : ICompressionStrategy
    {
        private readonly LegacyAceLibrary _aceLib;

        public AceAdapter(LegacyAceLibrary aceLib)
        {
            _aceLib = aceLib;
        }

        public void Compress(List<string> paths, string archivePath, int compressionLevel = 2)
        {
            _aceLib.PackToAce(paths.ToArray(), archivePath, compressionLevel);
        }

        public void Extract(string archivePath, string destinationFolder)
        {
            _aceLib.UnpackAce(archivePath, destinationFolder);
        }
    }
}
// адаптер щоб ace працював через ICompressionStrategy