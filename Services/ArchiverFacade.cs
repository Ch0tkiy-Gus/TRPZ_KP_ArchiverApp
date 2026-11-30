using System;
using System.Collections.Generic;
using System.IO;
using ArchiverApp.Compression;
using ArchiverApp.Data;
using ArchiverApp.Models;

namespace ArchiverApp.Services
{
    public class ArchiverFacade
    {
        private readonly SqliteArchiveRepository _repo;
        private readonly string _archivesFolder = "Archives";

        public ArchiverFacade(SqliteArchiveRepository repo)
        {
            _repo = repo;
        }

        public Archive CreateArchive(string name, string format, int compressionLevel, List<string> files)
        {
            Directory.CreateDirectory(_archivesFolder);
            string archivePath = Path.Combine(_archivesFolder, $"{name}{format}");

            ICompressionStrategy strategy = ArchiveFactory.CreateStrategy(format);
            strategy.Compress(files, archivePath);

            long totalPackedSize = File.Exists(archivePath) ? new FileInfo(archivePath).Length : 0;
            long packedPerFile = files.Count > 0 ? totalPackedSize / files.Count : 0;

            var archive = new Archive
            {
                Name = name,
                Format = format,
                Checksum = Guid.NewGuid().ToString().Substring(0, 8),
                Meta = new Metadata
                {
                    CompressionLevel = compressionLevel,
                    IsEncrypted = false
                }
            };

            foreach (var filePath in files)
            {
                var fileInfo = new FileInfo(filePath);
                archive.Items.Add(new ArchiveItem
                {
                    InternalPath = fileInfo.Name,
                    IsDirectory = false,
                    OriginalSize = fileInfo.Exists ? fileInfo.Length : 0,
                    PackedSize = packedPerFile
                });
            }

            _repo.Save(archive);
            return archive;
        }
    }
}