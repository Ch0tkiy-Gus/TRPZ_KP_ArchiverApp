using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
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

        public Archive CreateArchive(string name, string format, int compressionLevel, List<string> paths)
        {
            Directory.CreateDirectory(_archivesFolder);
            string archivePath = Path.Combine(_archivesFolder, $"{name}{format}");

            if (File.Exists(archivePath))
                throw new InvalidOperationException($"Архів «{name}{format}» уже існує. Оберіть іншу назву або видаліть старий.");

            try
            {
                ICompressionStrategy strategy = ArchiveFactory.CreateStrategy(format);
                strategy.Compress(paths, archivePath, compressionLevel);

                var entries = ArchiveEntryHelper.CollectEntries(paths);
                long totalPackedSize = File.Exists(archivePath) ? new FileInfo(archivePath).Length : 0;
                long totalOriginalSize = 0;

                foreach (var (fullPath, _) in entries)
                {
                    var fi = new FileInfo(fullPath);
                    if (fi.Exists)
                        totalOriginalSize += fi.Length;
                }

                var archive = new Archive
                {
                    Name = name,
                    Format = format,
                    Checksum = ComputeSha256(archivePath),
                    Meta = new Metadata
                    {
                        CompressionLevel = compressionLevel,
                        IsEncrypted = false
                    }
                };

                foreach (var (fullPath, entryName) in entries)
                {
                    var fileInfo = new FileInfo(fullPath);
                    long origSize = fileInfo.Exists ? fileInfo.Length : 0;
                    long packedSize = totalOriginalSize > 0
                        ? (long)Math.Round((double)origSize / totalOriginalSize * totalPackedSize)
                        : (entries.Count > 0 ? totalPackedSize / entries.Count : 0);

                    archive.Items.Add(new ArchiveItem
                    {
                        InternalPath = entryName,
                        IsDirectory = false,
                        OriginalSize = origSize,
                        PackedSize = packedSize
                    });
                }

                _repo.Save(archive);
                return archive;
            }
            catch (Exception ex)
            {
                if (File.Exists(archivePath))
                {
                    try { File.Delete(archivePath); } catch { }
                }

                throw new InvalidOperationException($"Не вдалося створити архів: {ex.Message}", ex);
            }
        }

        public (bool IsValid, string Message) VerifyArchive(Archive archive)
        {
            string archivePath = Path.Combine(_archivesFolder, $"{archive.Name}{archive.Format}");

            if (!File.Exists(archivePath))
                return (false, "Файл архіву не знайдено на диску.");

            try
            {
                string currentHash = ComputeSha256(archivePath);
                if (currentHash == archive.Checksum)
                    return (true, $"Архів цілий.\nSHA-256: {currentHash}");

                return (false, $"Архів пошкоджено або змінено!\nОчікувалось: {archive.Checksum}\nЗараз: {currentHash}");
            }
            catch (IOException ex)
            {
                return (false, $"Не вдалося прочитати файл архіву (можливо, він зайнятий іншою програмою): {ex.Message}");
            }
            catch (UnauthorizedAccessException)
            {
                return (false, "Немає прав доступу для читання файлу архіву.");
            }
            catch (Exception ex)
            {
                return (false, $"Помилка перевірки контрольної суми: {ex.Message}");
            }
        }

        private string ComputeSha256(string filePath)
        {
            if (!File.Exists(filePath))
                return string.Empty;

            using var sha256 = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            byte[] hash = sha256.ComputeHash(stream);
            return Convert.ToHexString(hash);
        }

        public List<ArchiveItem> GetArchiveItems(Archive archive)
        {
            return _repo.GetArchiveItems(archive.Id.ToString());
        }

        public (bool Success, string Message) DeleteArchive(Archive archive)
        {
            try
            {
                string fileName = $"{archive.Name}{archive.Format}";
                string archivePath = Path.Combine(_archivesFolder, fileName);

                if (File.Exists(archivePath))
                    File.Delete(archivePath);

                if (Directory.Exists(_archivesFolder))
                {
                    foreach (var partFile in Directory.GetFiles(_archivesFolder, $"{fileName}.part*"))
                    {
                        File.Delete(partFile);
                    }
                }

                _repo.DeleteArchive(archive.Id.ToString());
                return (true, $"Архів «{fileName}» успішно видалено.");
            }
            catch (IOException ex)
            {
                return (false, $"Не вдалося видалити файл архіву (можливо, він відкритий в іншій програмі): {ex.Message}");
            }
            catch (UnauthorizedAccessException)
            {
                return (false, "Немає прав доступу для видалення файлу архіву.");
            }
            catch (Exception ex)
            {
                return (false, $"Помилка під час видалення архіву: {ex.Message}");
            }
        }

        public (bool Success, string Message) SplitArchive(Archive archive, int partSizeBytes = 50 * 1024)
        {
            string fileName = $"{archive.Name}{archive.Format}";
            string archivePath = Path.Combine(_archivesFolder, fileName);

            if (!File.Exists(archivePath))
                return (false, "Файл архіву не знайдено на диску.");

            if (partSizeBytes <= 0)
                return (false, "Розмір частини має бути більшим за 0.");

            try
            {
                foreach (var oldPart in Directory.GetFiles(_archivesFolder, $"{fileName}.part*"))
                {
                    File.Delete(oldPart);
                }

                int partNumber = 1;
                byte[] buffer = new byte[partSizeBytes];

                using (var input = File.OpenRead(archivePath))
                {
                    int bytesRead;
                    while ((bytesRead = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        string partPath = $"{archivePath}.part{partNumber}";
                        using (var output = File.Create(partPath))
                        {
                            output.Write(buffer, 0, bytesRead);
                        }
                        partNumber++;
                    }
                }

                int totalParts = partNumber - 1;
                return (true, $"Архів розбито на {totalParts} част. (по {partSizeBytes / 1024} КБ) у папці {_archivesFolder}.");
            }
            catch (IOException ex)
            {
                return (false, $"Помилка вводу-виводу під час розбиття архіву: {ex.Message}");
            }
            catch (UnauthorizedAccessException)
            {
                return (false, "Немає прав доступу для запису частин архіву.");
            }
            catch (Exception ex)
            {
                return (false, $"Не вдалося розбити архів: {ex.Message}");
            }
        }

// додавання файлу всередину архіву будь-якого підтримуваного формату
        public (bool Success, string Message) AddFileToArchive(Archive archive, string filePath)
        {
            if (!File.Exists(filePath))
                return (false, "Обраний файл не знайдено.");

            string fileName = Path.GetFileName(filePath);

            return ModifyArchiveContent(archive, tempDir =>
            {
                string destinationPath = Path.Combine(tempDir, fileName);
                File.Copy(filePath, destinationPath, overwrite: true);
                return (true, $"Файл \"{fileName}\" додано до архіву ({archive.Format}). Контрольну суму оновлено.");
            });
        }

// додавання папки (рекурсивно) всередину архіву будь-якого формату
        public (bool Success, string Message) AddFolderToArchive(Archive archive, string folderPath)
        {
            if (!Directory.Exists(folderPath))
                return (false, "Обрану папку не знайдено.");

            if (Directory.GetFiles(folderPath, "*", SearchOption.AllDirectories).Length == 0)
                return (false, "Обрана папка порожня — немає файлів для додавання.");

            string folderName = new DirectoryInfo(folderPath).Name;

            return ModifyArchiveContent(archive, tempDir =>
            {
                string destinationDir = Path.Combine(tempDir, folderName);
                CopyDirectory(folderPath, destinationDir);
                return (true, $"Папку \"{folderName}\" додано до архіву ({archive.Format}). Контрольну суму оновлено.");
            });
        }

// видалення файлу з архіву будь-якого підтримуваного формату
        public (bool Success, string Message) RemoveFileFromArchive(Archive archive, ArchiveItem item)
        {
            return ModifyArchiveContent(archive, tempDir =>
            {
                string normalizedRelative = item.InternalPath.Replace('\\', '/').TrimStart('/');
                if (normalizedRelative.StartsWith("./"))
                    normalizedRelative = normalizedRelative.Substring(2);
                normalizedRelative = normalizedRelative.Replace('/', Path.DirectorySeparatorChar);

                string targetPath = Path.GetFullPath(Path.Combine(tempDir, normalizedRelative));
                string rootPath = Path.GetFullPath(tempDir);

                if (!targetPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
                    return (false, "Некоректний шлях елемента всередині архіву.");

                if (File.Exists(targetPath))
                {
                    File.Delete(targetPath);
                }
                else if (Directory.Exists(targetPath))
                {
                    Directory.Delete(targetPath, true);
                }
                else
                {
                    return (false, $"Елемент \"{item.InternalPath}\" не знайдено всередині архіву.");
                }

                return (true, $"Елемент \"{item.InternalPath}\" видалено з архіву ({archive.Format}). Контрольну суму оновлено.");
            });
        }

// універсальне редагування архіву через тимчасове розпакування та перепакування
        private (bool Success, string Message) ModifyArchiveContent(Archive archive, Func<string, (bool Changed, string Message)> modifyAction)
        {
            string archivePath = Path.Combine(_archivesFolder, $"{archive.Name}{archive.Format}");
            if (!File.Exists(archivePath))
                return (false, "Файл архіву не знайдено на диску.");

            string tempWorkDir = Path.Combine(Path.GetTempPath(), $"ArchiverEdit_{Guid.NewGuid():N}");
            string tempArchivePath = Path.Combine(Path.GetTempPath(), $"ArchiverOut_{Guid.NewGuid():N}{archive.Format}");

            try
            {
                Directory.CreateDirectory(tempWorkDir);

                ICompressionStrategy strategy = ArchiveFactory.CreateStrategy(archive.Format);
                strategy.Extract(archivePath, tempWorkDir);

                var (changed, message) = modifyAction(tempWorkDir);
                if (!changed)
                    return (false, message);

                var topLevelPaths = Directory.GetFileSystemEntries(tempWorkDir).ToList();
                int compressionLevel = GetArchiveMetadata(archive).CompressionLevel;

                strategy.Compress(topLevelPaths, tempArchivePath, compressionLevel);
                File.Copy(tempArchivePath, archivePath, overwrite: true);

                var entries = ArchiveEntryHelper.CollectEntries(topLevelPaths);
                long totalPackedSize = File.Exists(archivePath) ? new FileInfo(archivePath).Length : 0;
                long totalOriginalSize = 0;

                foreach (var (fullPath, _) in entries)
                {
                    var fi = new FileInfo(fullPath);
                    if (fi.Exists)
                        totalOriginalSize += fi.Length;
                }

                var updatedItems = new List<ArchiveItem>();
                foreach (var (fullPath, entryName) in entries)
                {
                    var fileInfo = new FileInfo(fullPath);
                    long origSize = fileInfo.Exists ? fileInfo.Length : 0;
                    long packedSize = totalOriginalSize > 0
                        ? (long)Math.Round((double)origSize / totalOriginalSize * totalPackedSize)
                        : (entries.Count > 0 ? totalPackedSize / entries.Count : 0);

                    updatedItems.Add(new ArchiveItem
                    {
                        InternalPath = entryName,
                        IsDirectory = false,
                        OriginalSize = origSize,
                        PackedSize = packedSize
                    });
                }

                string newChecksum = ComputeSha256(archivePath);
                _repo.UpdateArchiveContent(archive.Id.ToString(), updatedItems, newChecksum);
                archive.Checksum = newChecksum;
                archive.Items = updatedItems;

                return (true, message);
            }
            catch (InvalidDataException)
            {
                return (false, "Неможливо відредагувати архів: файл пошкоджено або має некоректний формат.");
            }
            catch (IOException ex)
            {
                return (false, $"Помилка доступу до файлу або архіву: {ex.Message}");
            }
            catch (UnauthorizedAccessException)
            {
                return (false, "Немає прав доступу для зміни файлів архіву.");
            }
            catch (Exception ex)
            {
                return (false, $"Не вдалося відредагувати архів: {ex.Message}");
            }
            finally
            {
                if (Directory.Exists(tempWorkDir))
                {
                    try { Directory.Delete(tempWorkDir, true); } catch { }
                }

                if (File.Exists(tempArchivePath))
                {
                    try { File.Delete(tempArchivePath); } catch { }
                }
            }
        }

        private static void CopyDirectory(string sourceDir, string destinationDir)
        {
            Directory.CreateDirectory(destinationDir);

            foreach (var file in Directory.GetFiles(sourceDir))
            {
                string destFile = Path.Combine(destinationDir, Path.GetFileName(file));
                File.Copy(file, destFile, overwrite: true);
            }

            foreach (var subDir in Directory.GetDirectories(sourceDir))
            {
                string destSubDir = Path.Combine(destinationDir, Path.GetFileName(subDir));
                CopyDirectory(subDir, destSubDir);
            }
        }

// тестування архіву на наявність пошкоджень
        public (bool IsHealthy, string Message) TestArchiveForDamage(Archive archive)
        {
            string archivePath = Path.Combine(_archivesFolder, $"{archive.Name}{archive.Format}");

            if (!File.Exists(archivePath))
                return (false, "Файл архіву не знайдено на диску.");

            try
            {
                int checkedFiles = 0;
                byte[] buffer = new byte[8192];

                if (archive.Format.Equals(".tar.gz", StringComparison.OrdinalIgnoreCase))
                {
                    using var fileStream = File.OpenRead(archivePath);
                    using var gzipStream = new GZipStream(fileStream, CompressionMode.Decompress);
                    using var tarReader = new TarReader(gzipStream);

                    TarEntry? entry;
                    while ((entry = tarReader.GetNextEntry()) != null)
                    {
                        if (entry.DataStream != null)
                        {
                            while (entry.DataStream.Read(buffer, 0, buffer.Length) > 0) { }
                        }

                        if (entry.EntryType != TarEntryType.Directory)
                            checkedFiles++;
                    }
                }
                else
                {
                    using var zip = ZipFile.OpenRead(archivePath);
                    foreach (var entry in zip.Entries)
                    {
                        using var entryStream = entry.Open();
                        while (entryStream.Read(buffer, 0, buffer.Length) > 0) { }

                        if (!string.IsNullOrEmpty(entry.Name))
                            checkedFiles++;
                    }
                }

                return (true, $"Тестування завершено успішно.\nПеревірено файлів: {checkedFiles}.\nПошкоджень структури не виявлено.");
            }
            catch (InvalidDataException ex)
            {
                return (false, $"Виявлено пошкодження архіву!\nСтруктура або стиснуті дані пошкоджені: {ex.Message}");
            }
            catch (EndOfStreamException)
            {
                return (false, "Виявлено пошкодження архіву!\nФайл обірваний (неповні дані).");
            }
            catch (UnauthorizedAccessException)
            {
                return (false, "Немає прав доступу для читання файлу архіву.");
            }
            catch (IOException ex)
            {
                return (false, $"Помилка читання файлу архіву: {ex.Message}");
            }
            catch (Exception ex)
            {
                return (false, $"Непередбачена помилка під час тестування: {ex.Message}");
            }
        }

// розпакування архіву в окрему папку за назвою архіву
        public (bool Success, string Message) ExtractArchive(Archive archive, string destinationFolder)
        {
            string archivePath = Path.Combine(_archivesFolder, $"{archive.Name}{archive.Format}");

            if (!File.Exists(archivePath))
                return (false, "Файл архіву не знайдено на диску.");

            try
            {
                string targetDir = Path.Combine(destinationFolder, archive.Name);
                ICompressionStrategy strategy = ArchiveFactory.CreateStrategy(archive.Format);
                strategy.Extract(archivePath, targetDir);

                return (true, $"Архів успішно розпаковано у папку:\n{targetDir}");
            }
            catch (InvalidDataException)
            {
                return (false, "Не вдалося розпакувати архів: файл пошкоджено або має некоректний формат.");
            }
            catch (UnauthorizedAccessException)
            {
                return (false, "Немає прав доступу для запису в обрану папку призначення.");
            }
            catch (IOException ex)
            {
                return (false, $"Помилка файлової системи під час розпакування: {ex.Message}");
            }
            catch (Exception ex)
            {
                return (false, $"Не вдалося розпакувати архів: {ex.Message}");
            }
        }

// отримання метаданих архіву з бд
        public Metadata GetArchiveMetadata(Archive archive)
        {
            try
            {
                var meta = _repo.GetMetadata(archive.Id.ToString()) ?? new Metadata { CompressionLevel = 2, IsEncrypted = false };
                archive.Meta = meta;
                return meta;
            }
            catch
            {
                return archive.Meta ?? new Metadata { CompressionLevel = 2, IsEncrypted = false };
            }
        }

// оновлення метаданих архіву в бд
        public (bool Success, string Message) UpdateArchiveMetadata(Archive archive, int compressionLevel, bool isEncrypted)
        {
            if (compressionLevel < 1 || compressionLevel > 3)
                return (false, "Рівень стиснення має бути від 1 до 3.");

            try
            {
                _repo.UpdateMetadata(archive.Id.ToString(), compressionLevel, isEncrypted);
                archive.Meta ??= new Metadata();
                archive.Meta.CompressionLevel = compressionLevel;
                archive.Meta.IsEncrypted = isEncrypted;

                return (true, "Метадані архіву оновлено.");
            }
            catch (Exception ex)
            {
                return (false, $"Не вдалося оновити метадані в базі даних: {ex.Message}");
            }
        }

// об'єднання багатотомних частин (.part1, .part2...) у цілий архів
        public (bool Success, string Message) MergeArchiveParts(Archive archive)
        {
            string baseFileName = $"{archive.Name}{archive.Format}";
            string archivePath = Path.Combine(_archivesFolder, baseFileName);

            if (!Directory.Exists(_archivesFolder))
                return (false, "Папку архівів не знайдено.");

            try
            {
                var partFiles = Directory.GetFiles(_archivesFolder, $"{baseFileName}.part*")
                    .Select(path =>
                    {
                        string ext = Path.GetExtension(path);
                        int.TryParse(ext.Replace(".part", ""), out int partNumber);
                        return new { Path = path, PartNumber = partNumber };
                    })
                    .Where(x => x.PartNumber > 0)
                    .OrderBy(x => x.PartNumber)
                    .Select(x => x.Path)
                    .ToList();

                if (partFiles.Count == 0)
                    return (false, "Частини архіву (.part) не знайдено. Спочатку виконайте розбиття.");

                using (var output = File.Create(archivePath))
                {
                    foreach (var part in partFiles)
                    {
                        using var input = File.OpenRead(part);
                        input.CopyTo(output);
                    }
                }

                string mergedChecksum = ComputeSha256(archivePath);
                bool checksumMatch = string.Equals(mergedChecksum, archive.Checksum, StringComparison.OrdinalIgnoreCase);

                return checksumMatch
                    ? (true, $"Архів успішно зібрано з {partFiles.Count} частин.\nКонтрольна сума SHA-256 збігається!")
                    : (false, $"Архів зібрано з {partFiles.Count} частин, але контрольна сума SHA-256 не збігається (можливо, бракує частини).");
            }
            catch (IOException ex)
            {
                return (false, $"Помилка читання або запису файлів під час об'єднання: {ex.Message}");
            }
            catch (UnauthorizedAccessException)
            {
                return (false, "Немає прав доступу для запису відновленого архіву.");
            }
            catch (Exception ex)
            {
                return (false, $"Не вдалося об'єднати частини архіву: {ex.Message}");
            }
        }

// асинхронні обгортки для виконання операцій у фоновому потоці
        public Task<Archive> CreateArchiveAsync(string name, string format, int compressionLevel, List<string> paths)
            => Task.Run(() => CreateArchive(name, format, compressionLevel, paths));

        public Task<(bool IsValid, string Message)> VerifyArchiveAsync(Archive archive)
            => Task.Run(() => VerifyArchive(archive));

        public Task<(bool Success, string Message)> DeleteArchiveAsync(Archive archive)
            => Task.Run(() => DeleteArchive(archive));

        public Task<(bool Success, string Message)> SplitArchiveAsync(Archive archive, int partSizeBytes = 50 * 1024)
            => Task.Run(() => SplitArchive(archive, partSizeBytes));

        public Task<(bool Success, string Message)> AddFileToArchiveAsync(Archive archive, string filePath)
            => Task.Run(() => AddFileToArchive(archive, filePath));

        public Task<(bool Success, string Message)> AddFolderToArchiveAsync(Archive archive, string folderPath)
            => Task.Run(() => AddFolderToArchive(archive, folderPath));

        public Task<(bool Success, string Message)> RemoveFileFromArchiveAsync(Archive archive, ArchiveItem item)
            => Task.Run(() => RemoveFileFromArchive(archive, item));

        public Task<(bool IsHealthy, string Message)> TestArchiveForDamageAsync(Archive archive)
            => Task.Run(() => TestArchiveForDamage(archive));

        public Task<(bool Success, string Message)> ExtractArchiveAsync(Archive archive, string destinationFolder)
            => Task.Run(() => ExtractArchive(archive, destinationFolder));

        public Task<(bool Success, string Message)> MergeArchivePartsAsync(Archive archive)
            => Task.Run(() => MergeArchiveParts(archive));
    }
}