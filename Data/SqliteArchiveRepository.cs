using System.Collections.Generic;
using System.Data;
using System.Linq;
using Dapper;
using ArchiverApp.Models;

namespace ArchiverApp.Data
{
    public interface IArchiveRepository
    {
        void Save(Archive archive);
        Archive GetById(string id);
        IEnumerable<Archive> GetAllArchives();
    }

    public class SqliteArchiveRepository : IArchiveRepository
    {
        private readonly IDbConnection _db;

        public SqliteArchiveRepository(IDbConnection db)
        {
            _db = db;
        }
// дістає всі архіви з бд для таблиці
        public IEnumerable<Archive> GetAllArchives()
        {
            string sql = "SELECT * FROM Archives";
            return _db.Query<Archive>(sql).ToList();
        }
// зберігає архів, метадані і файли в бд
        public void Save(Archive archive)
        {
            _db.Open();
            using var transaction = _db.BeginTransaction();
            try
            {
                string sqlArchive = "INSERT INTO Archives (Id, Name, Format, Checksum) VALUES (@Id, @Name, @Format, @Checksum)";
                _db.Execute(sqlArchive, archive, transaction);

                string sqlMeta = "INSERT INTO Metadata (ArchiveId, CreatedAt, CompressionLevel, IsEncrypted) VALUES (@ArchiveId, @CreatedAt, @CompressionLevel, @IsEncrypted)";
                _db.Execute(sqlMeta, new { ArchiveId = archive.Id, archive.Meta.CreatedAt, archive.Meta.CompressionLevel, archive.Meta.IsEncrypted }, transaction);

                if (archive.Items.Any())
                {
                    string sqlItems = "INSERT INTO ArchiveItems (Id, ArchiveId, InternalPath, IsDirectory, OriginalSize, PackedSize) VALUES (@Id, @ArchiveId, @InternalPath, @IsDirectory, @OriginalSize, @PackedSize)";
                    var itemsToInsert = archive.Items.Select(i => new { i.Id, ArchiveId = archive.Id, i.InternalPath, i.IsDirectory, i.OriginalSize, i.PackedSize });
                    _db.Execute(sqlItems, itemsToInsert, transaction);
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
            finally
            {
                _db.Close();
            }
        }
// шукає конкретний архів з його файлами по id
        public Archive GetById(string id)
        {
            string sql = "SELECT * FROM Archives WHERE Id = @Id; SELECT * FROM Metadata WHERE ArchiveId = @Id; SELECT * FROM ArchiveItems WHERE ArchiveId = @Id;";
            using var multi = _db.QueryMultiple(sql, new { Id = id });

            var archive = multi.ReadSingleOrDefault<Archive>();
            if (archive != null)
            {
                archive.Meta = multi.ReadSingleOrDefault<Metadata>();
                archive.Items = multi.Read<ArchiveItem>().ToList();
            }
            return archive;
        }

// отримання списку файлів всередині обраного архіву
        public List<ArchiveItem> GetArchiveItems(string archiveId)
        {
            var sql = "SELECT * FROM ArchiveItems WHERE ArchiveId = @ArchiveId";
            return _db.Query<ArchiveItem>(sql, new { ArchiveId = archiveId }).ToList();
        }

// видалення архіву та пов'язаних записів із бд
        public void DeleteArchive(string archiveId)
        {
            _db.Execute("DELETE FROM ArchiveItems WHERE ArchiveId = @ArchiveId", new { ArchiveId = archiveId });
            _db.Execute("DELETE FROM Metadata WHERE ArchiveId = @ArchiveId", new { ArchiveId = archiveId });
            _db.Execute("DELETE FROM Archives WHERE Id = @Id", new { Id = archiveId });
        }

// оновлення списку файлів і контрольної суми після редагування архіву
        public void UpdateArchiveContent(string archiveId, List<ArchiveItem> items, string newChecksum)
        {
            bool wasClosed = _db.State == ConnectionState.Closed;
            if (wasClosed)
                _db.Open();

            using var transaction = _db.BeginTransaction();
            try
            {
                _db.Execute(
                    "UPDATE Archives SET Checksum = @Checksum WHERE Id = @Id",
                    new { Id = archiveId, Checksum = newChecksum },
                    transaction
                );

                _db.Execute(
                    "DELETE FROM ArchiveItems WHERE ArchiveId = @ArchiveId",
                    new { ArchiveId = archiveId },
                    transaction
                );

                if (items.Any())
                {
                    string sqlItems = "INSERT INTO ArchiveItems (Id, ArchiveId, InternalPath, IsDirectory, OriginalSize, PackedSize) VALUES (@Id, @ArchiveId, @InternalPath, @IsDirectory, @OriginalSize, @PackedSize)";
                    var itemsToInsert = items.Select(i => new
                    {
                        i.Id,
                        ArchiveId = archiveId,
                        i.InternalPath,
                        i.IsDirectory,
                        i.OriginalSize,
                        i.PackedSize
                    });
                    _db.Execute(sqlItems, itemsToInsert, transaction);
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
            finally
            {
                if (wasClosed)
                    _db.Close();
            }
        }

// отримання метаданих архіву
        public Metadata? GetMetadata(string archiveId)
        {
            string sql = "SELECT CreatedAt, CompressionLevel, IsEncrypted FROM Metadata WHERE ArchiveId = @ArchiveId";
            return _db.QuerySingleOrDefault<Metadata>(sql, new { ArchiveId = archiveId });
        }

// оновлення метаданих архіву
        public void UpdateMetadata(string archiveId, int compressionLevel, bool isEncrypted)
        {
            int rows = _db.Execute(
                "UPDATE Metadata SET CompressionLevel = @CompressionLevel, IsEncrypted = @IsEncrypted WHERE ArchiveId = @ArchiveId",
                new { ArchiveId = archiveId, CompressionLevel = compressionLevel, IsEncrypted = isEncrypted }
            );

            if (rows == 0)
            {
                _db.Execute(
                    "INSERT INTO Metadata (ArchiveId, CreatedAt, CompressionLevel, IsEncrypted) VALUES (@ArchiveId, @CreatedAt, @CompressionLevel, @IsEncrypted)",
                    new { ArchiveId = archiveId, CreatedAt = System.DateTime.Now, CompressionLevel = compressionLevel, IsEncrypted = isEncrypted }
                );
            }
        }
    }
}