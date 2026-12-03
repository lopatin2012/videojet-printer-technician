using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace VideoJetPrinterTechnician.Core.Storage
{
    public sealed class ArchiveEntry
    {
        public string FilePath { get; set; }
        public string FileName => Path.GetFileName(FilePath);
        public string Folder => Path.GetDirectoryName(FilePath);
        public long Size { get; set; }
        public DateTime LastWriteTime { get; set; }
        public string Source { get; set; }
        public string DisplayName => FileName;

        public string SizeText
        {
            get
            {
                if (Size < 1024) return Size + " Б";
                if (Size < 1024 * 1024) return (Size / 1024.0).ToString("0.0") + " КБ";
                return (Size / (1024.0 * 1024.0)).ToString("0.0") + " МБ";
            }
        }

        public string Details => $"{SizeText}, {LastWriteTime:dd.MM.yyyy HH:mm}";

        public override string ToString()
        {
            return DisplayName;
        }
    }

    public sealed class ArchiveStore
    {
        public string ArchiveFolder { get; set; }

        public ArchiveStore(string archiveFolder = null)
        {
            ArchiveFolder = string.IsNullOrWhiteSpace(archiveFolder) ? DefaultFolder : archiveFolder;
        }

        public static string DefaultFolder =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "VideoJet Printer Technician Archives");

        public static string LegacyDefaultFolder =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "CLARiTYConfig Archives");

        public static void MigrateLegacyArchives()
        {
            try
            {
                if (!Directory.Exists(LegacyDefaultFolder)) return;
                Directory.CreateDirectory(DefaultFolder);
                foreach (var file in Directory.EnumerateFiles(LegacyDefaultFolder))
                {
                    var destination = Path.Combine(DefaultFolder, Path.GetFileName(file));
                    if (!File.Exists(destination))
                    {
                        File.Copy(file, destination, false);
                    }
                }
            }
            catch
            {
                // миграция не должна мешать запуску
            }
        }

        public void EnsureFolder()
        {
            if (!Directory.Exists(ArchiveFolder))
            {
                Directory.CreateDirectory(ArchiveFolder);
            }
        }

        public IReadOnlyList<ArchiveEntry> ListArchives()
        {
            return ListArchivesIn(ArchiveFolder, "Локальные");
        }

        public IReadOnlyList<ArchiveEntry> ListArchivesIn(string folder, string source)
        {
            var result = new List<ArchiveEntry>();
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) return result;

            foreach (var file in Directory.EnumerateFiles(folder))
            {
                try
                {
                    var info = new FileInfo(file);
                    if (!Parsing.ArchiveParser.LooksLikeArchive(file)) continue;
                    result.Add(new ArchiveEntry
                    {
                        FilePath = file,
                        Size = info.Length,
                        LastWriteTime = info.LastWriteTime,
                        Source = source
                    });
                }
                catch
                {
                    // ignored
                }
            }

            return result
                .OrderByDescending(e => e.LastWriteTime)
                .ToList();
        }

        public ArchiveEntry SaveBackup(Model.ArchiveDocument document, string name = null)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            EnsureFolder();

            var baseName = string.IsNullOrWhiteSpace(name)
                ? "Backup " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss")
                : SanitizeFileName(name);

            var path = Path.Combine(ArchiveFolder, baseName);
            path = MakeUniquePath(path);

            Parsing.ArchiveParser.Save(document, path);
            var info = new FileInfo(path);
            return new ArchiveEntry
            {
                FilePath = path,
                Size = info.Length,
                LastWriteTime = info.LastWriteTime,
                Source = "Локальные"
            };
        }

        public ArchiveEntry Import(string sourcePath, string name = null)
        {
            if (!File.Exists(sourcePath)) throw new FileNotFoundException("Файл не найден.", sourcePath);
            EnsureFolder();

            var fileName = string.IsNullOrWhiteSpace(name)
                ? Path.GetFileName(sourcePath)
                : SanitizeFileName(name);
            var destination = MakeUniquePath(Path.Combine(ArchiveFolder, fileName));
            File.Copy(sourcePath, destination, false);

            var info = new FileInfo(destination);
            return new ArchiveEntry
            {
                FilePath = destination,
                Size = info.Length,
                LastWriteTime = info.LastWriteTime,
                Source = "Локальные"
            };
        }

        public void Delete(ArchiveEntry entry)
        {
            if (entry == null) return;
            if (File.Exists(entry.FilePath)) File.Delete(entry.FilePath);
        }

        public void Rename(ArchiveEntry entry, string newName)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            if (string.IsNullOrWhiteSpace(newName)) throw new ArgumentException("Пустое имя.", nameof(newName));

            var folder = Path.GetDirectoryName(entry.FilePath);
            var destination = MakeUniquePath(Path.Combine(folder, SanitizeFileName(newName)));
            File.Move(entry.FilePath, destination);
        }

        public void CopyTo(ArchiveEntry entry, string destinationFolder)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            if (!Directory.Exists(destinationFolder)) Directory.CreateDirectory(destinationFolder);
            var destination = MakeUniquePath(Path.Combine(destinationFolder, entry.FileName));
            File.Copy(entry.FilePath, destination, false);
        }

        public static IEnumerable<string> FindUsbArchiveFolders()
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                string root;
                try
                {
                    if (!drive.IsReady || drive.DriveType != DriveType.Removable) continue;
                    root = drive.RootDirectory.FullName;
                }
                catch
                {
                    continue;
                }

                var candidates = new[]
                {
                    Path.Combine(root, "Archives"),
                    Path.Combine(root, "CLARiTY", "Archives")
                };

                foreach (var candidate in candidates)
                {
                    if (Directory.Exists(candidate)) yield return candidate;
                }
            }
        }

        public static string SanitizeFileName(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var chars = name.Select(c => invalid.Contains(c) ? '_' : c).ToArray();
            var result = new string(chars).Trim();
            return string.IsNullOrEmpty(result) ? "archive" : result;
        }

        public static string MakeUniquePath(string path)
        {
            if (!File.Exists(path) && !Directory.Exists(path)) return path;

            var folder = Path.GetDirectoryName(path);
            var name = Path.GetFileName(path);
            var extension = Path.GetExtension(name);
            var baseName = Path.GetFileNameWithoutExtension(name);

            for (var i = 2; i < 10000; i++)
            {
                var candidate = Path.Combine(folder, $"{baseName} ({i}){extension}");
                if (!File.Exists(candidate) && !Directory.Exists(candidate)) return candidate;
            }

            return path;
        }
    }
}

