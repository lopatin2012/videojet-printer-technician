using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using VideoJetPrinterTechnician.Core.Parsing;
using VideoJetPrinterTechnician.Core.Storage;
using VideoJetPrinterTechnician.Protocol;

namespace VideoJetPrinterTechnician.ServiceHost
{
    public sealed class BackupResult
    {
        public bool ok { get; set; }
        public string path { get; set; }
        public int parameters { get; set; }
        public string host { get; set; }
        public int port { get; set; }
    }

    public sealed class WriteResult
    {
        public bool ok { get; set; }
        public string archive { get; set; }
        public string backup { get; set; }
        public int parameters { get; set; }
        public string host { get; set; }
        public int port { get; set; }
    }

    public sealed class LocalApiServer : IDisposable
    {
        private readonly int _port;
        private readonly bool _bindAll;
        private readonly string _archiveFolder;
        private readonly string _apiKey;
        private readonly Action<string> _log;
        private readonly StaTaskRunner _sta = new StaTaskRunner("VideoJetPrinterTechnician API STA");
        private TcpListener _listener;
        private Thread _acceptThread;
        private volatile bool _running;

        public LocalApiServer(int port, string bind, string archiveFolder, string apiKey, Action<string> log)
        {
            if (port < 1 || port > 65535) throw new ArgumentOutOfRangeException(nameof(port));
            _port = port;
            _bindAll = string.Equals(bind, "any", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(bind, "all", StringComparison.OrdinalIgnoreCase);
            _archiveFolder = string.IsNullOrWhiteSpace(archiveFolder) ? ArchiveStore.DefaultFolder : archiveFolder;
            _apiKey = apiKey ?? string.Empty;
            _log = log;
        }

        public string BaseUrl => "http://" + (_bindAll ? "0.0.0.0" : "127.0.0.1") + ":" + _port + "/";
        public bool IsRunning => _running;

        public void Start()
        {
            if (_running) return;
            _listener = new TcpListener(_bindAll ? IPAddress.Any : IPAddress.Loopback, _port);
            _listener.Start();
            _running = true;
            _acceptThread = new Thread(AcceptLoop) { IsBackground = true, Name = "VideoJetPrinterTechnician API accept" };
            _acceptThread.Start();
            Log("HTTP API запущен: " + BaseUrl);
        }

        public void Stop()
        {
            if (!_running) return;
            _running = false;
            try { _listener?.Stop(); } catch { }
            try { _sta.Dispose(); } catch { }
            Log("HTTP API остановлен.");
        }

        public void Dispose()
        {
            Stop();
        }

        private void AcceptLoop()
        {
            while (_running)
            {
                try
                {
                    var client = _listener.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(_ => HandleClient(client));
                }
                catch (SocketException)
                {
                    if (!_running) return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    Log("Accept error: " + ex.Message);
                }
            }
        }

        private void HandleClient(TcpClient client)
        {
            using (client)
            using (var stream = client.GetStream())
            {
                try
                {
                    var request = HttpRequest.Read(stream);
                    var response = Dispatch(request);
                    WriteResponse(stream, response.Status, response.Json);
                    Log($"{request.Method} {request.Path} -> {response.Status}");
                }
                catch (Exception ex)
                {
                    try { WriteResponse(stream, 500, Json(new { ok = false, error = ex.Message })); } catch { }
                    Log($"ERROR: {ex.Message}");
                }
            }
        }

        private ApiResponse Dispatch(HttpRequest request)
        {
            if (!string.IsNullOrEmpty(_apiKey))
            {
                var key = request.Headers["X-Api-Key"] ?? request.Query["key"];
                if (!string.Equals(key, _apiKey, StringComparison.Ordinal))
                {
                    return new ApiResponse(401, Json(new { ok = false, error = "invalid api key" }));
                }
            }

            var path = (request.Path ?? "/").Trim('/').ToLowerInvariant();
            switch (path)
            {
                case "":
                case "health":
                    return new ApiResponse(200, Json(new
                    {
                        ok = true,
                        service = "VideoJet Printer Technician",
                        version = "1.0.0",
                        archiveFolder = _archiveFolder
                    }));

                case "backup":
                    return Backup(request);

                case "list":
                    return ListArchives(request);

                case "write":
                    return Write(request);

                case "restore-usb":
                    return RestoreUsb(request);

                default:
                    return new ApiResponse(404, Json(new
                    {
                        ok = false,
                        error = "unknown endpoint",
                        endpoints = new[] { "/health", "/backup", "/write", "/list", "/restore-usb" }
                    }));
            }
        }

        private ApiResponse Backup(HttpRequest request)
        {
            var body = request.ReadJson();
            var host = Value(request, body, "host");
            var port = IntValue(request, body, "port", 3001);
            var name = Value(request, body, "name");
            var folder = Value(request, body, "folder");
            if (string.IsNullOrWhiteSpace(host))
            {
                return new ApiResponse(400, Json(new { ok = false, error = "host is required" }));
            }
            if (port < 1 || port > 65535)
            {
                return new ApiResponse(400, Json(new { ok = false, error = "invalid port" }));
            }

            try
            {
                var result = _sta.RunAsync(() =>
                {
                    var client = new Zbc2NativeClient();
                    var xml = client.DownloadParameters(new PrinterConnection(host, port, 30000));
                    var document = ArchiveParser.Parse(xml, null);
                    var store = new ArchiveStore(string.IsNullOrWhiteSpace(folder) ? _archiveFolder : folder);
                    var archiveName = string.IsNullOrWhiteSpace(name)
                        ? "API " + host.Replace('.', '-') + " " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss")
                        : name;
                    var entry = store.SaveBackup(document, archiveName);
                    return new BackupResult
                    {
                        ok = true,
                        path = entry.FilePath,
                        parameters = document.Leaves().Count(),
                        host = host,
                        port = port
                    };
                }).GetAwaiter().GetResult();

                Log("Backup: " + host + ":" + port + " -> " + result.path);
                return new ApiResponse(200, Json(result));
            }
            catch (Exception ex)
            {
                return new ApiResponse(500, Json(new { ok = false, error = ex.Message }));
            }
        }

        private ApiResponse Write(HttpRequest request)
        {
            var body = request.ReadJson();
            var host = Value(request, body, "host");
            var port = IntValue(request, body, "port", 3001);
            var archive = Value(request, body, "archive");
            var timeout = IntValue(request, body, "timeout", 30000);
            var folder = Value(request, body, "folder");
            var safetyBackup = BoolValue(request, body, "backup", true);
            if (string.IsNullOrWhiteSpace(host))
            {
                return new ApiResponse(400, Json(new { ok = false, error = "host is required" }));
            }
            if (port < 1 || port > 65535)
            {
                return new ApiResponse(400, Json(new { ok = false, error = "invalid port" }));
            }
            if (string.IsNullOrWhiteSpace(archive) || !File.Exists(archive))
            {
                return new ApiResponse(400, Json(new { ok = false, error = "archive not found" }));
            }
            if (timeout < 1000 || timeout > 600000)
            {
                return new ApiResponse(400, Json(new { ok = false, error = "invalid timeout" }));
            }

            try
            {
                var result = _sta.RunAsync(() =>
                {
                    var document = ArchiveParser.Load(archive);
                    var writeXml = ArchiveWriter.ToXml(document);
                    var client = new Zbc2NativeClient();
                    var connection = new PrinterConnection(host, port, timeout);
                    string backupPath = null;
                    if (safetyBackup)
                    {
                        var currentXml = client.DownloadParameters(connection);
                        var currentDocument = ArchiveParser.Parse(currentXml, null);
                        var store = new ArchiveStore(string.IsNullOrWhiteSpace(folder) ? _archiveFolder : folder);
                        var backupName = "Before write " + host.Replace('.', '-') + " " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss");
                        var entry = store.SaveBackup(currentDocument, backupName);
                        backupPath = entry.FilePath;
                    }

                    client.WriteParameters(connection, writeXml);
                    return new WriteResult
                    {
                        ok = true,
                        archive = archive,
                        backup = backupPath,
                        parameters = document.Leaves().Count(),
                        host = host,
                        port = port
                    };
                }).GetAwaiter().GetResult();

                Log("Write: " + archive + " -> " + host + ":" + port +
                    (string.IsNullOrEmpty(result.backup) ? string.Empty : ", backup: " + result.backup));
                return new ApiResponse(200, Json(result));
            }
            catch (Exception ex)
            {
                return new ApiResponse(500, Json(new { ok = false, error = ex.Message }));
            }
        }

        private ApiResponse ListArchives(HttpRequest request)
        {
            var folder = request.Query["folder"];
            if (string.IsNullOrWhiteSpace(folder)) folder = _archiveFolder;
            var store = new ArchiveStore(folder);
            var archives = store.ListArchivesIn(folder, "API")
                .Select(e => new
                {
                    name = e.FileName,
                    path = e.FilePath,
                    size = e.Size,
                    modified = e.LastWriteTime.ToString("o", CultureInfo.InvariantCulture)
                })
                .ToList();
            return new ApiResponse(200, Json(new { ok = true, folder, archives }));
        }

        private ApiResponse RestoreUsb(HttpRequest request)
        {
            var body = request.ReadJson();
            var archive = Value(request, body, "archive");
            var drive = Value(request, body, "drive");
            if (string.IsNullOrWhiteSpace(archive) || !File.Exists(archive))
            {
                return new ApiResponse(400, Json(new { ok = false, error = "archive not found" }));
            }
            if (string.IsNullOrWhiteSpace(drive) || !Directory.Exists(drive))
            {
                return new ApiResponse(400, Json(new { ok = false, error = "drive not found" }));
            }

            var archiveDir = Path.Combine(drive, "Archives");
            Directory.CreateDirectory(archiveDir);
            var destination = ArchiveStore.MakeUniquePath(Path.Combine(archiveDir, Path.GetFileName(archive)));
            File.Copy(archive, destination, false);
            Log("restore-usb: " + archive + " -> " + destination);
            return new ApiResponse(200, Json(new
            {
                ok = true,
                path = destination,
                instruction = "На принтере: Tools → Setup → Control → Parameter Archives → Restore Archive"
            }));
        }

        private static string Value(HttpRequest request, Dictionary<string, object> body, string name)
        {
            var query = request.Query[name];
            if (!string.IsNullOrEmpty(query)) return query;
            if (body != null && body.TryGetValue(name, out var value) && value != null)
            {
                return Convert.ToString(value, CultureInfo.InvariantCulture);
            }
            return null;
        }

        private static int IntValue(HttpRequest request, Dictionary<string, object> body, string name, int fallback)
        {
            var text = Value(request, body, name);
            return int.TryParse(text, out var value) ? value : fallback;
        }

        private static bool BoolValue(HttpRequest request, Dictionary<string, object> body, string name, bool fallback)
        {
            var text = Value(request, body, name);
            if (string.IsNullOrWhiteSpace(text)) return fallback;
            if (bool.TryParse(text, out var value)) return value;
            if (text == "1") return true;
            if (text == "0") return false;
            return fallback;
        }

        private static void WriteResponse(NetworkStream stream, int status, string json)
        {
            var body = Encoding.UTF8.GetBytes(json ?? "{}");
            var reason = status == 200 ? "OK" : status == 400 ? "Bad Request" : status == 401 ? "Unauthorized" : status == 404 ? "Not Found" : "Internal Server Error";
            var header = $"HTTP/1.1 {status} {reason}\r\n" +
                         "Content-Type: application/json; charset=utf-8\r\n" +
                         "Content-Length: " + body.Length + "\r\n" +
                         "Connection: close\r\n" +
                         "Access-Control-Allow-Origin: *\r\n\r\n";
            var headerBytes = Encoding.ASCII.GetBytes(header);
            stream.Write(headerBytes, 0, headerBytes.Length);
            stream.Write(body, 0, body.Length);
            stream.Flush();
        }

        private static string Json(object value)
        {
            return new JavaScriptSerializer().Serialize(value);
        }

        private void Log(string message)
        {
            try { _log?.Invoke(DateTime.Now.ToString("HH:mm:ss") + " " + message); } catch { }
        }

        private sealed class ApiResponse
        {
            public int Status { get; }
            public string Json { get; }
            public ApiResponse(int status, string json) { Status = status; Json = json; }
        }
    }

    public sealed class HttpRequest
    {
        public string Method { get; private set; }
        public string Path { get; private set; }
        public NameValueCollection Query { get; private set; }
        public Dictionary<string, string> Headers { get; private set; }
        public string Body { get; private set; }

        public static HttpRequest Read(NetworkStream stream)
        {
            var headerBytes = new List<byte>();
            var one = new byte[1];
            while (true)
            {
                var read = stream.Read(one, 0, 1);
                if (read <= 0) throw new IOException("connection closed");
                headerBytes.Add(one[0]);
                var count = headerBytes.Count;
                if (count >= 4 &&
                    headerBytes[count - 4] == (byte)'\r' && headerBytes[count - 3] == (byte)'\n' &&
                    headerBytes[count - 2] == (byte)'\r' && headerBytes[count - 1] == (byte)'\n')
                {
                    break;
                }
                if (count > 65536) throw new IOException("request headers too large");
            }

            var headerText = Encoding.UTF8.GetString(headerBytes.ToArray());
            var lines = headerText.Split(new[] { "\r\n" }, StringSplitOptions.None);
            var first = lines.FirstOrDefault() ?? string.Empty;
            var parts = first.Split(' ');
            if (parts.Length < 2) throw new IOException("invalid request line");

            var target = parts[1];
            var path = target;
            var query = new NameValueCollection();
            var qIndex = target.IndexOf('?');
            if (qIndex >= 0)
            {
                path = target.Substring(0, qIndex);
                var queryText = target.Substring(qIndex + 1);
                foreach (var pair in queryText.Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var eq = pair.IndexOf('=');
                    var key = eq >= 0 ? pair.Substring(0, eq) : pair;
                    var value = eq >= 0 ? pair.Substring(eq + 1) : string.Empty;
                    query[Uri.UnescapeDataString(key.Replace("+", " "))] = Uri.UnescapeDataString(value.Replace("+", " "));
                }
            }

            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) break;
                var colon = line.IndexOf(':');
                if (colon <= 0) continue;
                headers[line.Substring(0, colon).Trim()] = line.Substring(colon + 1).Trim();
            }

            var contentLength = 0;
            if (headers.TryGetValue("Content-Length", out var lengthText))
            {
                int.TryParse(lengthText, out contentLength);
            }

            var body = string.Empty;
            if (contentLength > 0)
            {
                var bodyBytes = new byte[contentLength];
                var offset = 0;
                while (offset < contentLength)
                {
                    var n = stream.Read(bodyBytes, offset, contentLength - offset);
                    if (n <= 0) break;
                    offset += n;
                }
                body = Encoding.UTF8.GetString(bodyBytes, 0, offset);
            }

            return new HttpRequest
            {
                Method = parts[0],
                Path = path,
                Query = query,
                Headers = headers,
                Body = body
            };
        }

        public Dictionary<string, object> ReadJson()
        {
            if (string.IsNullOrWhiteSpace(Body)) return new Dictionary<string, object>();
            try
            {
                return new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(Body) ??
                       new Dictionary<string, object>();
            }
            catch
            {
                return new Dictionary<string, object>();
            }
        }
    }
}

