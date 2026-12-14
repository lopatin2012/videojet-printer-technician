using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using VideoJetPrinterTechnician.Core.Comparison;
using VideoJetPrinterTechnician.Core.Export;
using VideoJetPrinterTechnician.Core.Parsing;
using VideoJetPrinterTechnician.Core.Storage;
using VideoJetPrinterTechnician.Protocol;
using VideoJetPrinterTechnician.ServiceHost;

namespace VideoJetPrinterTechnician.Service
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            if (args.Length == 0 || IsHelp(args[0]))
            {
                PrintHelp();
                return 0;
            }

            try
            {
                switch (args[0].ToLowerInvariant())
                {
                    case "check":
                        return Check(args);
                    case "backup":
                        return Backup(args);
                    case "write":
                        return Write(args);
                    case "import":
                        return Import(args);
                    case "list":
                        return List(args);
                    case "restore-usb":
                        return RestoreUsb(args);
                    case "compare":
                        return Compare(args);
                    case "export":
                        return Export(args);
                    case "serve":
                        return Serve(args);
                    default:
                        Console.Error.WriteLine("Неизвестная команда: " + args[0]);
                        PrintHelp();
                        return 2;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("ОШИБКА: " + ex.Message);
                return 1;
            }
        }

        private static int Check(string[] args)
        {
            var host = Required(args, "--host");
            var port = IntOption(args, "--port", 3001);
            var timeout = IntOption(args, "--timeout", 4000);
            using (var client = new TcpClient())
            {
                var task = client.ConnectAsync(host, port);
                if (!task.Wait(timeout))
                {
                    Console.Error.WriteLine($"Нет ответа от {host}:{port} за {timeout} мс.");
                    return 1;
                }
                if (task.IsFaulted)
                {
                    Console.Error.WriteLine($"Ошибка подключения к {host}:{port}: {task.Exception?.GetBaseException().Message}");
                    return 1;
                }
            }
            Console.WriteLine($"TCP-порт {host}:{port} доступен.");
            return 0;
        }

        private static int Backup(string[] args)
        {
            var host = Required(args, "--host");
            var port = IntOption(args, "--port", 3001);
            var timeout = IntOption(args, "--timeout", 30000);
            var folder = Option(args, "--folder", ArchiveStore.DefaultFolder);
            var name = Option(args, "--name", null);

            Console.WriteLine($"Подключение к {host}:{port}...");
            var client = new Zbc2NativeClient();
            var xml = client.DownloadParameters(new PrinterConnection(host, port, timeout));
            Console.WriteLine($"Получено символов XML: {xml.Length}");

            var document = ArchiveParser.Parse(xml, null);
            var store = new ArchiveStore(folder);
            var archiveName = name ?? "Backup " + host.Replace('.', '-') + " " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss");
            var entry = store.SaveBackup(document, archiveName);
            Console.WriteLine("Сохранено: " + entry.FilePath);
            Console.WriteLine($"Параметров: {document.Leaves().Count()}");
            return 0;
        }

        private static int Write(string[] args)
        {
            var host = Required(args, "--host");
            var port = IntOption(args, "--port", 3001);
            var timeout = IntOption(args, "--timeout", 30000);
            var archive = Required(args, "--archive");
            var folder = Option(args, "--folder", ArchiveStore.DefaultFolder);
            var safetyBackup = !HasFlag(args, "--no-backup");

            if (!File.Exists(archive))
            {
                Console.Error.WriteLine("Архив не найден: " + archive);
                return 1;
            }
            if (timeout < 1000 || timeout > 600000)
            {
                Console.Error.WriteLine("Некорректный таймаут: " + timeout);
                return 2;
            }

            var document = ArchiveParser.Load(archive);
            var writeXml = ArchiveWriter.ToXml(document);
            var client = new Zbc2NativeClient();
            var connection = new PrinterConnection(host, port, timeout);

            string backupPath = null;
            if (safetyBackup)
            {
                Console.WriteLine($"Снятие резервной копии с {host}:{port} перед записью...");
                var currentXml = client.DownloadParameters(connection);
                var currentDocument = ArchiveParser.Parse(currentXml, null);
                var store = new ArchiveStore(folder);
                var backupName = "Before write " + host.Replace('.', '-') + " " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss");
                var entry = store.SaveBackup(currentDocument, backupName);
                backupPath = entry.FilePath;
                Console.WriteLine("Резервная копия: " + backupPath);
            }

            Console.WriteLine($"Запись {document.Leaves().Count()} параметров из {archive} в {host}:{port}...");
            client.WriteParameters(connection, writeXml);
            Console.WriteLine("Параметры записаны в принтер.");
            if (!string.IsNullOrEmpty(backupPath))
            {
                Console.WriteLine("Для отката используйте: write --host " + host + " --archive \"" + backupPath + "\" --no-backup");
            }
            return 0;
        }

        private static int Import(string[] args)
        {
            var file = Required(args, "--file");
            var folder = Option(args, "--folder", ArchiveStore.DefaultFolder);
            var name = Option(args, "--name", null);
            var store = new ArchiveStore(folder);
            var entry = store.Import(file, name);
            Console.WriteLine("Импортировано: " + entry.FilePath);
            return 0;
        }

        private static int List(string[] args)
        {
            var folder = Option(args, "--folder", ArchiveStore.DefaultFolder);
            var store = new ArchiveStore(folder);
            var entries = store.ListArchives();
            if (entries.Count == 0)
            {
                Console.WriteLine("Архивов нет: " + folder);
                return 0;
            }
            foreach (var entry in entries)
            {
                Console.WriteLine($"{entry.LastWriteTime:dd.MM.yyyy HH:mm}  {entry.SizeText,8}  {entry.FileName}");
            }
            return 0;
        }

        private static int RestoreUsb(string[] args)
        {
            var archive = Required(args, "--archive");
            var drive = Required(args, "--drive");
            if (!Directory.Exists(drive))
            {
                Console.Error.WriteLine("Нет такого диска: " + drive);
                return 1;
            }
            var archiveDir = Path.Combine(drive, "Archives");
            Directory.CreateDirectory(archiveDir);
            var destination = ArchiveStore.MakeUniquePath(Path.Combine(archiveDir, Path.GetFileName(archive)));
            File.Copy(archive, destination, false);
            Console.WriteLine("Архив скопирован на USB: " + destination);
            Console.WriteLine("На принтере: Tools → Setup → Control → Parameter Archives → Restore Archive.");
            return 0;
        }

        private static int Compare(string[] args)
        {
            var a = Required(args, "--a");
            var b = Required(args, "--b");
            var left = ArchiveParser.Load(a);
            var right = ArchiveParser.Load(b);
            var result = ArchiveComparer.Compare(left, right);
            Console.WriteLine(result.Summary);
            foreach (var diff in result.Differences.Take(50))
            {
                Console.WriteLine($"{diff.StatusText,-10} {diff.Path}: '{diff.OldDisplay}' → '{diff.NewDisplay}'");
            }
            var csv = Option(args, "--csv", null);
            if (!string.IsNullOrEmpty(csv))
            {
                ArchiveExporter.ExportDifferencesCsv(result, csv);
                Console.WriteLine("CSV: " + csv);
            }
            return 0;
        }

        private static int Export(string[] args)
        {
            var file = Required(args, "--file");
            var document = ArchiveParser.Load(file);
            var csv = Option(args, "--csv", null);
            var json = Option(args, "--json", null);
            if (!string.IsNullOrEmpty(csv))
            {
                ArchiveExporter.ExportCsv(document, csv);
                Console.WriteLine("CSV: " + csv);
            }
            if (!string.IsNullOrEmpty(json))
            {
                ArchiveExporter.ExportJson(document, json);
                Console.WriteLine("JSON: " + json);
            }
            if (string.IsNullOrEmpty(csv) && string.IsNullOrEmpty(json))
            {
                Console.Error.WriteLine("Укажите --csv или --json.");
                return 2;
            }
            return 0;
        }

        private static int Serve(string[] args)
        {
            var port = IntOption(args, "--port", 8099);
            var bind = Option(args, "--bind", "localhost");
            var folder = Option(args, "--folder", ArchiveStore.DefaultFolder);
            var key = Option(args, "--key", string.Empty);

            using (var server = new LocalApiServer(port, bind, folder, key, message => Console.WriteLine(message)))
            {
                server.Start();
                Console.WriteLine("HTTP API: " + server.BaseUrl);
                Console.WriteLine("Пример: curl " + server.BaseUrl + "health");
                Console.WriteLine("Ctrl+C — остановить.");
                var wait = new System.Threading.ManualResetEvent(false);
                Console.CancelKeyPress += (s, e) =>
                {
                    e.Cancel = true;
                    wait.Set();
                };
                wait.WaitOne();
                server.Stop();
            }
            return 0;
        }

        private static bool IsHelp(string arg)
        {
            return arg == "--help" || arg == "-h" || arg == "/?";
        }

        private static string Required(string[] args, string name)
        {
            var value = Option(args, name, null);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Не указан обязательный параметр " + name);
            }
            return value;
        }

        private static string Option(string[] args, string name, string fallback)
        {
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }
            return fallback;
        }

        private static int IntOption(string[] args, string name, int fallback)
        {
            var value = Option(args, name, null);
            return int.TryParse(value, out var parsed) ? parsed : fallback;
        }

        private static bool HasFlag(string[] args, string name)
        {
            return args.Any(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));
        }

        private static void PrintHelp()
        {
            Console.WriteLine("VideoJet Printer Technician Service");
            Console.WriteLine("Сервисный режим для снятия и восстановления параметров принтеров VideoJet.");
            Console.WriteLine();
            Console.WriteLine("Команды:");
            Console.WriteLine("  check --host 10.0.0.10 [--port 3001]");
            Console.WriteLine("  backup --host 10.0.0.10 [--port 3001] [--folder <папка>] [--name <имя>]");
            Console.WriteLine("  write --host 10.0.0.10 --archive <архив> [--port 3001] [--folder <папка>] [--no-backup]");
            Console.WriteLine("  import --file <архив> [--folder <папка>] [--name <имя>]");
            Console.WriteLine("  list [--folder <папка>]");
            Console.WriteLine("  restore-usb --archive <архив> --drive X:");
            Console.WriteLine("  compare --a <архив> --b <архив> [--csv <файл>]");
            Console.WriteLine("  export --file <архив> --csv <файл> | --json <файл>");
            Console.WriteLine("  serve [--port 8099] [--bind localhost|any] [--folder <папка>] [--key <ключ>]");
            Console.WriteLine();
            Console.WriteLine("Для backup и write рядом с программой должен лежать ZBC2.dll (уже копируется при сборке).");
        }
    }
}

