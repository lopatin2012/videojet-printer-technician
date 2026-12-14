using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace VideoJetPrinterTechnician.Protocol
{
    public sealed class EndpointProbeResult
    {
        public bool TcpReachable { get; set; }
        public bool IsPrinter { get; set; }
        public string Message { get; set; }
    }

    /// <summary>
    /// Быстрая проверка, что по адресу и порту отвечает именно принтер VideoJet (ZBC2),
    /// и поиск таких принтеров в локальных подсетях без запуска COM-сессии ZBC2.
    /// </summary>
    public static class Zbc2EndpointProbe
    {
        private static readonly byte[] Handshake =
        {
            0xA5, 0x13, 0x18, 0x00, 0x00, 0x00, 0x00, 0x00,
            0xE4, 0x4B, 0x01, 0x50, 0x0C, 0x00, 0x00, 0x00,
            0x02, 0x00, 0x01, 0x00, 0x07, 0x00, 0x8C, 0xAB
        };

        private static readonly object CacheLock = new object();
        private static readonly Dictionary<string, DateTime> LastSuccess = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        private static string CacheKey(string host, int port)
        {
            return (host ?? string.Empty).Trim() + ":" + port;
        }

        private static void RememberSuccess(string host, int port)
        {
            lock (CacheLock)
            {
                LastSuccess[CacheKey(host, port)] = DateTime.UtcNow;
            }
        }

        public static bool WasProbedRecently(string host, int port, int withinMs)
        {
            lock (CacheLock)
            {
                DateTime seen;
                return LastSuccess.TryGetValue(CacheKey(host, port), out seen) &&
                       (DateTime.UtcNow - seen).TotalMilliseconds < withinMs;
            }
        }

        public static async Task<EndpointProbeResult> ProbeAsync(string host, int port, int timeoutMs = 3000)
        {
            host = (host ?? string.Empty).Trim();
            if (host.Length == 0)
            {
                return new EndpointProbeResult { Message = "Не указан IP-адрес принтера." };
            }
            if (port < 1 || port > 65535)
            {
                return new EndpointProbeResult { Message = "Указан некорректный порт." };
            }

            var connectTimeout = Math.Max(250, Math.Min(timeoutMs, 3000));
            var replyTimeout = Math.Max(250, Math.Min(timeoutMs, 1500));
            var client = new TcpClient();
            var connected = false;
            try
            {
                var connectTask = client.ConnectAsync(host, port);
                var completed = await Task.WhenAny(connectTask, Task.Delay(connectTimeout)).ConfigureAwait(false);
                if (completed != connectTask)
                {
                    try { client.Close(); } catch { }
                    return new EndpointProbeResult
                    {
                        Message = "Принтер " + host + ":" + port + " не отвечает: нет TCP-соединения за " +
                                  connectTimeout + " мс. Проверьте IP-адрес, порт и доступность принтера в сети."
                    };
                }
                await connectTask.ConfigureAwait(false);
                connected = true;
                client.NoDelay = true;

                var stream = client.GetStream();
                await stream.WriteAsync(Handshake, 0, Handshake.Length).ConfigureAwait(false);

                var buffer = new byte[16];
                var total = 0;
                var deadline = DateTime.UtcNow.AddMilliseconds(replyTimeout);
                while (total < 2 && DateTime.UtcNow < deadline)
                {
                    var remaining = Math.Max(1, (int)(deadline - DateTime.UtcNow).TotalMilliseconds);
                    var readTask = stream.ReadAsync(buffer, total, buffer.Length - total);
                    var readCompleted = await Task.WhenAny(readTask, Task.Delay(remaining)).ConfigureAwait(false);
                    if (readCompleted != readTask) break;
                    var read = await readTask.ConfigureAwait(false);
                    if (read <= 0) break;
                    total += read;
                }

                if (total >= 2 && buffer[0] == 0xA5 && (buffer[1] == 0x07 || buffer[1] == 0x13))
                {
                    RememberSuccess(host, port);
                    return new EndpointProbeResult
                    {
                        TcpReachable = true,
                        IsPrinter = true,
                        Message = "Принтер VideoJet " + host + ":" + port + " отвечает по протоколу ZBC2."
                    };
                }

                return new EndpointProbeResult
                {
                    TcpReachable = true,
                    IsPrinter = false,
                    Message = "Устройство " + host + ":" + port + " приняло TCP-соединение, но не ответило как принтер VideoJet (ZBC2). " +
                              "Похоже, указан IP-адрес другого устройства. Проверьте адрес принтера или нажмите «Найти принтер»."
                };
            }
            catch (Exception ex)
            {
                if (connected)
                {
                    return new EndpointProbeResult
                    {
                        TcpReachable = true,
                        IsPrinter = false,
                        Message = "Устройство " + host + ":" + port + " приняло TCP-соединение, но обмен по протоколу ZBC2 не удался. " +
                                  "Похоже, это не принтер VideoJet."
                    };
                }
                return new EndpointProbeResult
                {
                    IsPrinter = false,
                    Message = "Не удалось подключиться к " + host + ":" + port + ". Проверьте IP-адрес, порт и сеть. (" + ex.Message + ")"
                };
            }
            finally
            {
                try { client.Close(); } catch { }
            }
        }

        public static async Task<List<string>> DiscoverAsync(int port = 3001, int probeTimeoutMs = 1500)
        {
            var prefixes = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                foreach (var networkInterface in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (networkInterface.OperationalStatus != OperationalStatus.Up) continue;
                    if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        networkInterface.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;

                    foreach (var unicast in networkInterface.GetIPProperties().UnicastAddresses)
                    {
                        if (unicast.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        var bytes = unicast.Address.GetAddressBytes();
                        if (bytes[0] == 0 || bytes[0] == 127) continue;
                        if (bytes[0] == 169 && bytes[1] == 254) continue;
                        prefixes.Add(bytes[0] + "." + bytes[1] + "." + bytes[2]);
                    }
                }
            }
            catch
            {
                // Если список интерфейсов недоступен, поиск просто не найдёт кандидатов.
            }

            var found = new HashSet<string>(StringComparer.Ordinal);
            // Принтер после рукопожатия около 5 секунд не принимает новую ZBC2-сессию,
            // поэтому недавно найденные адреса не опрашиваем повторно.
            lock (CacheLock)
            {
                var expired = LastSuccess.Where(pair => (DateTime.UtcNow - pair.Value).TotalSeconds > 30)
                    .Select(pair => pair.Key).ToList();
                foreach (var key in expired) LastSuccess.Remove(key);
                foreach (var pair in LastSuccess)
                {
                    var separator = pair.Key.LastIndexOf(':');
                    int cachedPort;
                    if (separator > 0 && int.TryParse(pair.Key.Substring(separator + 1), out cachedPort) && cachedPort == port)
                    {
                        found.Add(pair.Key.Substring(0, separator));
                    }
                }
            }

            var candidates = new List<string>();
            foreach (var prefix in prefixes)
            {
                for (var host = 1; host <= 254; host++)
                {
                    var candidate = prefix + "." + host;
                    if (!found.Contains(candidate)) candidates.Add(candidate);
                }
            }
            if (candidates.Count == 0)
            {
                return found
                    .OrderBy(ip => ip.Split('.').Select(part => int.Parse(part)).ToArray(), new AddressComparer())
                    .ToList();
            }

            // Этап 1: быстрый поиск узлов с открытым TCP-портом.
            // Он не выполняет ZBC2-рукопожатие и не блокирует принтер.
            var open = new List<string>();
            var connectTimeout = Math.Max(400, Math.Min(probeTimeoutMs, 700));
            var connectGate = new SemaphoreSlim(96, 96);
            var connectTasks = candidates.Select(async ip =>
            {
                await connectGate.WaitAsync().ConfigureAwait(false);
                try
                {
                    if (await IsTcpOpenAsync(ip, port, connectTimeout).ConfigureAwait(false))
                    {
                        lock (open) open.Add(ip);
                    }
                }
                finally
                {
                    connectGate.Release();
                }
            }).ToList();
            await Task.WhenAll(connectTasks).ConfigureAwait(false);

            // Этап 2: среди узлов с открытым портом проверяем ответ ZBC2.
            var probeGate = new SemaphoreSlim(8, 8);
            var probeTasks = open.Select(async ip =>
            {
                await probeGate.WaitAsync().ConfigureAwait(false);
                try
                {
                    var result = await ProbeAsync(ip, port, probeTimeoutMs).ConfigureAwait(false);
                    if (result.IsPrinter)
                    {
                        lock (found) found.Add(ip);
                    }
                }
                finally
                {
                    probeGate.Release();
                }
            }).ToList();
            await Task.WhenAll(probeTasks).ConfigureAwait(false);

            return found
                .OrderBy(ip => ip.Split('.').Select(part => int.Parse(part)).ToArray(), new AddressComparer())
                .ToList();
        }

        private static async Task<bool> IsTcpOpenAsync(string host, int port, int timeoutMs)
        {
            var client = new TcpClient();
            try
            {
                var connectTask = client.ConnectAsync(host, port);
                var completed = await Task.WhenAny(connectTask, Task.Delay(timeoutMs)).ConfigureAwait(false);
                if (completed != connectTask)
                {
                    try { client.Close(); } catch { }
                    return false;
                }
                await connectTask.ConfigureAwait(false);
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                try { client.Close(); } catch { }
            }
        }

        private sealed class AddressComparer : IComparer<int[]>
        {
            public int Compare(int[] x, int[] y)
            {
                for (var i = 0; i < Math.Min(x.Length, y.Length); i++)
                {
                    var result = x[i].CompareTo(y[i]);
                    if (result != 0) return result;
                }
                return x.Length.CompareTo(y.Length);
            }
        }
    }
}
