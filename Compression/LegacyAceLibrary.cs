using System.IO;
using System.IO.Compression;

namespace ArchiverApp.Compression
{
    // стороння бібліотека для ace (імітація)
    public class LegacyAceLibrary
    {
        public void PackToAce(string[] files, string outputFile)
        {
            if (File.Exists(outputFile))
            {
                File.Delete(outputFile);
            }

            using (var zip = ZipFile.Open(outputFile, ZipArchiveMode.Create))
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
// стороння бібліотека для ace (імітація)