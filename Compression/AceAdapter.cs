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

        public void Compress(List<string> files, string archivePath)
        {
            _aceLib.PackToAce(files.ToArray(), archivePath);
        }
    }
}
// адаптер щоб ace працював через ICompressionStrategy