using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using ZBC2.Interop;

namespace VideoJetPrinterTechnician.Protocol
{
    public sealed class PrinterConnection
    {
        public string Host { get; set; }
        public int Port { get; set; } = 3001;
        public int TimeoutMs { get; set; } = 30000;

        public PrinterConnection(string host, int port = 3001, int timeoutMs = 30000)
        {
            Host = host;
            Port = port;
            TimeoutMs = timeoutMs;
        }
    }

    public sealed class Zbc2NativeClient
    {
        public const string UploadRequest = "<?xml version=\"1.0\" ?><Params><Col id=\"\" getFlags=\"10\" getDepth=\"-1\"/></Params>";

        private static string _dllPath;

        public static string DllPath
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(_dllPath)) return _dllPath;
                var local = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ZBC2.dll");
                if (File.Exists(local)) return local;
                var installed = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                    "CLARICOM", "CLARiTYConfig", "ZBC2.dll");
                if (File.Exists(installed)) return installed;
                return local;
            }
            set { _dllPath = value; }
        }

        public string DownloadParameters(PrinterConnection connection)
        {
            if (connection == null) throw new ArgumentNullException(nameof(connection));
            if (string.IsNullOrWhiteSpace(connection.Host)) throw new ArgumentException("Не указан IP-адрес принтера.", nameof(connection));

            var dll = DllPath;
            if (!File.Exists(dll))
            {
                throw new FileNotFoundException(
                    "Не найден ZBC2.dll. Положите его рядом с программой или укажите путь в настройках.", dll);
            }

            IntPtr module = IntPtr.Zero;
            IZBC2MasterSession session = null;
            IClassFactory factory = null;
            IntPtr factoryPtr = IntPtr.Zero;
            IntPtr sessionPtr = IntPtr.Zero;
            try
            {
                module = NativeMethods.LoadLibrary(dll);
                if (module == IntPtr.Zero)
                {
                    throw new InvalidOperationException("Не удалось загрузить ZBC2.dll (код " + Marshal.GetLastWin32Error() + ").");
                }

                var getClassObject = NativeMethods.GetProcAddress(module, "DllGetClassObject");
                if (getClassObject == IntPtr.Zero)
                {
                    throw new InvalidOperationException("ZBC2.dll не экспортирует DllGetClassObject.");
                }

                var factoryDelegate = Marshal.GetDelegateForFunctionPointer<DllGetClassObjectDelegate>(getClassObject);
                var clsid = new Guid("C2545583-3CDD-4370-9F5C-40A3C838EDCD");
                var iidClassFactory = new Guid("00000001-0000-0000-C000-000000000046");
                var hr = factoryDelegate(ref clsid, ref iidClassFactory, out factoryPtr);
                if (hr != 0)
                {
                    Marshal.ThrowExceptionForHR(hr);
                }

                factory = (IClassFactory)Marshal.GetObjectForIUnknown(factoryPtr);
                var iidUnknown = new Guid("00000000-0000-0000-C000-000000000046");
                hr = factory.CreateInstance(IntPtr.Zero, ref iidUnknown, out sessionPtr);
                if (hr != 0)
                {
                    Marshal.ThrowExceptionForHR(hr);
                }

                session = (IZBC2MasterSession)Marshal.GetObjectForIUnknown(sessionPtr);

                session.SetTCPIPConnection(connection.Host, connection.Port);
                WaitForConnection(session, connection.TimeoutMs);

                var monitor = new ResponseMonitor();
                var messageId = session.SendXML(UploadRequest, monitor);
                var deadline = DateTime.UtcNow.AddMilliseconds(connection.TimeoutMs);
                while (!monitor.Completed && DateTime.UtcNow < deadline)
                {
                    Application.DoEvents();
                    Thread.Sleep(20);
                }

                if (!monitor.Completed)
                {
                    throw new TimeoutException(
                        "Принтер не вернул параметры за " + connection.TimeoutMs + " мс. " +
                        "Проверьте IP/порт и состояние принтера.");
                }

                if (!string.IsNullOrEmpty(monitor.Error))
                {
                    throw new InvalidOperationException("Ошибка протокола: " + monitor.Error + " (сообщение " + messageId + ").");
                }

                if (string.IsNullOrEmpty(monitor.Xml))
                {
                    throw new InvalidOperationException("Принтер вернул пустой ответ параметров.");
                }

                return monitor.Xml;
            }
            finally
            {
                if (sessionPtr != IntPtr.Zero)
                {
                    Marshal.Release(sessionPtr);
                }
                if (session != null && Marshal.IsComObject(session))
                {
                    Marshal.ReleaseComObject(session);
                }
                if (factory != null)
                {
                    Marshal.ReleaseComObject(factory);
                }
                if (factoryPtr != IntPtr.Zero)
                {
                    Marshal.Release(factoryPtr);
                }
                // ZBC2.dll остаётся загруженной до завершения процесса:
                // освобождать её вручную после работы COM-объектов небезопасно.
            }
        }

        private static void WaitForConnection(IZBC2MasterSession session, int timeoutMs)
        {
            var watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < timeoutMs)
            {
                Application.DoEvents();
                var status = session.ConnectionStatus;
                if (status == EConnectionStatus.CS_CONNECTED) return;
                Thread.Sleep(100);
            }

            throw new TimeoutException(
                "Не удалось подключиться к принтеру за " + timeoutMs + " мс. Текущий статус: " + session.ConnectionStatus + ".");
        }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int DllGetClassObjectDelegate(ref Guid rclsid, ref Guid riid, out IntPtr ppv);

        [ComImport]
        [Guid("00000001-0000-0000-C000-000000000046")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IClassFactory
        {
            [PreserveSig]
            int CreateInstance(IntPtr pUnkOuter, ref Guid riid, out IntPtr ppvObject);

            [PreserveSig]
            int LockServer(bool fLock);
        }

        private static class NativeMethods
        {
            [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
            public static extern IntPtr LoadLibrary(string lpFileName);

            [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
            public static extern IntPtr GetProcAddress(IntPtr hModule, string lpProcName);

            [DllImport("kernel32.dll", SetLastError = true)]
            public static extern bool FreeLibrary(IntPtr hModule);
        }
    }

    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.None)]
    [Guid("1A2B3C4D-5E6F-4A7B-8C9D-0E1F2A3B4C5D")]
    public sealed class ResponseMonitor : IZBC2MasterResponseMonitor
    {
        private readonly ManualResetEvent _done = new ManualResetEvent(false);

        public string Xml { get; private set; }
        public string Error { get; private set; }
        public bool Completed { get; private set; }

        public void OnCommsError(int lMessageId)
        {
            Error = "ошибка связи, сообщение " + lMessageId;
            Complete();
        }

        public void OnProtocolError(int lMessageId, EReasonForFailure eFailureReason)
        {
            Error = "ошибка протокола " + eFailureReason + ", сообщение " + lMessageId;
            Complete();
        }

        public void OnSuccess(int lMessageId)
        {
            // Успешная отправка ещё не означает, что пришёл ответ.
        }

        public void OnMessage(int lMessageId, ref Guid riid, object pMessage)
        {
            var xmlMessage = pMessage as IZBC2XMLMessage;
            if (xmlMessage != null)
            {
                Xml = xmlMessage.XMLString;
            }
            else if (pMessage != null)
            {
                Error = "неизвестный тип ответа: " + pMessage.GetType().FullName;
            }
            Complete();
        }

        private void Complete()
        {
            Completed = true;
            _done.Set();
        }
    }
}

