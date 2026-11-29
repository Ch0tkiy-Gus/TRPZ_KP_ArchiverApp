namespace ArchiverApp.Compression
{
    public static class ArchiveFactory
    {
        public static ICompressionStrategy CreateStrategy(string format)
        {
            switch (format)
            {
                case ".rar":
                    return new RarCompressionStrategy();
                case ".tar.gz":
                    return new TarGzAdapter(new LegacyTarGzLibrary());
                case ".ace":
                    return new AceAdapter(new LegacyAceLibrary());
                case ".zip":
                default:
                    return new ZipCompressionStrategy();
            }
        }
    }
}
// фабрика для створення стратегії під обраний формат