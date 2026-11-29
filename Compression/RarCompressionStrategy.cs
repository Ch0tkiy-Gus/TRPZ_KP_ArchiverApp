using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace ArchiverApp.Compression
{
    public class RarCompressionStrategy : ICompressionStrategy
    {
        public void Compress(List<string> files, string archivePath)
        {
            if (File.Exists(archivePath))
            {
                File.Delete(archivePath);
            }

            using (var zip = ZipFile.Open(archivePath, ZipArchiveMode.Create))
            {
                foreach (var file in files)
                {
                    if (File.Exists(file))
                    {
                        zip.CreateEntryFromFile(file, Path.GetFileName(file));
                    }
                }
            }
        }
    }
}
// пакування в rar (імітація через zip-контейнер)