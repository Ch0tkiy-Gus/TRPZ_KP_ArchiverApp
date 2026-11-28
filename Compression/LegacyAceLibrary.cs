using System.Diagnostics;

namespace ArchiverApp.Compression
{
    public class LegacyAceLibrary
    {
        public void PackToAce(string folder, string destinationPath)
        {
            Debug.WriteLine($"[LegacyAceLibrary] Створення ACE архіву {destinationPath} з {folder}");
        }
    }
}
// стороння бібліотека для ace (заглушка)
