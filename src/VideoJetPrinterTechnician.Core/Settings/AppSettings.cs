using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace VideoJetPrinterTechnician.Core.Settings
{
    public sealed class AppSettings
    {
        public string ArchiveFolder { get; set; } = Storage.ArchiveStore.DefaultFolder;
        public bool AutoBackupBeforeSave { get; set; } = true;
        public string LastPrinterHost { get; set; } = string.Empty;
        public int LastPrinterPort { get; set; } = 3001;
        public string ConnectionType { get; set; } = "TCP";
        public string ComPort { get; set; } = "COM1";
        public int BaudRate { get; set; } = 115200;
        public int WindowWidth { get; set; } = 1280;
        public int WindowHeight { get; set; } = 820;
        public bool LocalServiceEnabled { get; set; } = true;
        public int LocalServicePort { get; set; } = 8099;
        public string LocalServiceBind { get; set; } = "localhost";
        public string LocalServiceApiKey { get; set; } = string.Empty;
        public bool StartMinimized { get; set; }
        public List<string> RecentFiles { get; } = new List<string>();

        public static AppSettings Default => new AppSettings();
    }

    public static class SettingsStore
    {
        private static string SettingsFolder =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VideoJetPrinterTechnician");

        private static string SettingsPath => Path.Combine(SettingsFolder, "settings.xml");

        private static string LegacySettingsPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClarityConfig", "settings.xml");

        public static AppSettings Load()
        {
            var settings = new AppSettings();
            try
            {
                var path = File.Exists(SettingsPath) ? SettingsPath : (File.Exists(LegacySettingsPath) ? LegacySettingsPath : null);
                if (path == null) return settings;
                var doc = XDocument.Load(path);
                var root = doc.Root;
                if (root == null) return settings;

                settings.ArchiveFolder = Read(root, "ArchiveFolder", settings.ArchiveFolder);
                settings.AutoBackupBeforeSave = ReadBool(root, "AutoBackupBeforeSave", settings.AutoBackupBeforeSave);
                settings.LastPrinterHost = Read(root, "LastPrinterHost", settings.LastPrinterHost);
                settings.LastPrinterPort = ReadInt(root, "LastPrinterPort", settings.LastPrinterPort);
                settings.ConnectionType = Read(root, "ConnectionType", settings.ConnectionType);
                settings.ComPort = Read(root, "ComPort", settings.ComPort);
                settings.BaudRate = ReadInt(root, "BaudRate", settings.BaudRate);
                settings.WindowWidth = ReadInt(root, "WindowWidth", settings.WindowWidth);
                settings.WindowHeight = ReadInt(root, "WindowHeight", settings.WindowHeight);
                settings.LocalServiceEnabled = ReadBool(root, "LocalServiceEnabled", settings.LocalServiceEnabled);
                settings.LocalServicePort = ReadInt(root, "LocalServicePort", settings.LocalServicePort);
                settings.LocalServiceBind = Read(root, "LocalServiceBind", settings.LocalServiceBind);
                settings.LocalServiceApiKey = Read(root, "LocalServiceApiKey", settings.LocalServiceApiKey);
                settings.StartMinimized = ReadBool(root, "StartMinimized", settings.StartMinimized);

                var recent = root.Element("RecentFiles");
                if (recent != null)
                {
                    foreach (var item in recent.Elements("File"))
                    {
                        var recentPath = (string)item.Attribute("path");
                        if (!string.IsNullOrWhiteSpace(recentPath) && File.Exists(recentPath)) settings.RecentFiles.Add(recentPath);
                    }
                }
            }
            catch
            {
                // повреждённый файл настроек — используем значения по умолчанию
            }
            return settings;
        }

        public static void Save(AppSettings settings)
        {
            if (settings == null) return;
            Directory.CreateDirectory(SettingsFolder);

            var root = new XElement("Settings",
                new XElement("ArchiveFolder", settings.ArchiveFolder ?? string.Empty),
                new XElement("AutoBackupBeforeSave", settings.AutoBackupBeforeSave),
                new XElement("LastPrinterHost", settings.LastPrinterHost ?? string.Empty),
                new XElement("LastPrinterPort", settings.LastPrinterPort),
                new XElement("ConnectionType", settings.ConnectionType ?? "TCP"),
                new XElement("ComPort", settings.ComPort ?? "COM1"),
                new XElement("BaudRate", settings.BaudRate),
                new XElement("WindowWidth", settings.WindowWidth),
                new XElement("WindowHeight", settings.WindowHeight),
                new XElement("LocalServiceEnabled", settings.LocalServiceEnabled),
                new XElement("LocalServicePort", settings.LocalServicePort),
                new XElement("LocalServiceBind", settings.LocalServiceBind ?? "localhost"),
                new XElement("LocalServiceApiKey", settings.LocalServiceApiKey ?? string.Empty),
                new XElement("StartMinimized", settings.StartMinimized),
                new XElement("RecentFiles", settings.RecentFiles
                    .Where(File.Exists)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Take(15)
                    .Select(f => new XElement("File", new XAttribute("path", f)))));

            new XDocument(new XDeclaration("1.0", "utf-8", null), root).Save(SettingsPath);
        }

        private static string Read(XElement root, string name, string fallback)
        {
            var value = (string)root.Element(name);
            return string.IsNullOrWhiteSpace(value) ? fallback : value;
        }

        private static int ReadInt(XElement root, string name, int fallback)
        {
            var value = (string)root.Element(name);
            return int.TryParse(value, out var parsed) ? parsed : fallback;
        }

        private static bool ReadBool(XElement root, string name, bool fallback)
        {
            var value = (string)root.Element(name);
            return bool.TryParse(value, out var parsed) ? parsed : fallback;
        }
    }
}

